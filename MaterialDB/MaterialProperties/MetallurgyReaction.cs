using MaterialDB.Core;
using MaterialDB.State;

namespace MaterialDB.MaterialProperties
{
    public abstract class MetallurgyReaction
    {
        public string Name { get; }
        public int SourcePhaseIndex { get; }
        public int ProductPhaseIndex { get; }
        public double MinimumTemperature { get; }
        public double MaximumTemperature { get; }

        protected MetallurgyReaction(string name, int sourcePhaseIndex, int productPhaseIndex, double[] temperatures)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentOutOfRangeException.ThrowIfNegative(sourcePhaseIndex);
            ArgumentOutOfRangeException.ThrowIfNegative(productPhaseIndex);
            ArgumentNullException.ThrowIfNull(temperatures);

            if (sourcePhaseIndex == productPhaseIndex)
                throw new ArgumentException("Source and product phase indices must be different.", nameof(productPhaseIndex));

            if (temperatures.Length < 2 || !double.IsFinite(temperatures[0]) ||
                !double.IsFinite(temperatures[^1]) || temperatures[0] >= temperatures[^1])
                throw new ArgumentException("The reaction requires a finite, increasing temperature interval with at least two nodes.", nameof(temperatures));

            Name = name;
            SourcePhaseIndex = sourcePhaseIndex;
            ProductPhaseIndex = productPhaseIndex;
            MinimumTemperature = temperatures[0];
            MaximumTemperature = temperatures[^1];
        }

        /// <summary>
        /// Возвращает расчётное приращение доли образующейся фазы за шаг.
        /// Вне температурного диапазона реакции возвращает ноль.
        /// </summary>
        public double EvaluateIncrement(in PhaseMaterialState state, double timeStep)
        {
            ArgumentNullException.ThrowIfNull(state);
            if (!double.IsFinite(timeStep) || timeStep < 0.0)
                throw new ArgumentOutOfRangeException(nameof(timeStep), timeStep, "The time step must be finite and nonnegative.");

            var temperature = state.Temperature;
            if (!double.IsFinite(temperature))
                throw new ArgumentOutOfRangeException(nameof(state), temperature, "The reaction temperature must be finite.");

            if (temperature < MinimumTemperature || temperature > MaximumTemperature)
                return 0.0;

            var fractions = state.PhaseFractions.Span;
            if (SourcePhaseIndex >= fractions.Length || ProductPhaseIndex >= fractions.Length)
                throw new ArgumentException("The material state must contain both reaction phases.", nameof(state));

            var sourceFraction = fractions[SourcePhaseIndex];
            var productFraction = fractions[ProductPhaseIndex];
            if (!double.IsFinite(sourceFraction) || sourceFraction < 0.0 || sourceFraction > 1.0 ||
                !double.IsFinite(productFraction) || productFraction < 0.0 || productFraction > 1.0)
                throw new ArgumentException("Reaction phase fractions must be finite and between zero and one.", nameof(state));

            return CalculateIncrement(in state, timeStep, sourceFraction, productFraction);
        }

        /// <summary>
        /// Вычисляет приращение по модели для проверенного состояния материала.
        /// </summary>
        protected abstract double CalculateIncrement(in PhaseMaterialState state, double timeStep, double sourceFraction, double productFraction);
    }

    public sealed class KostinenReaction : MetallurgyReaction
    {
        private readonly TemperatureTable1D _targetFraction;

        public KostinenReaction(string name, int sourcePhaseIndex, int productPhaseIndex, double[] temperatures, double[] targetFractions)
            : base(name, sourcePhaseIndex, productPhaseIndex, temperatures)
        {
            _targetFraction = new TemperatureTable1D(temperatures, targetFractions);
            foreach (var fraction in targetFractions)
            {
                if (fraction < 0.0 || fraction > 1.0)
                    throw new ArgumentException("Target phase fractions must be between zero and one.", nameof(targetFractions));
            }
        }

        /// <summary>
        /// Возвращает разность целевой и текущей долей образующейся фазы.
        /// </summary>
        protected override double CalculateIncrement(in PhaseMaterialState state, double timeStep, double sourceFraction, double productFraction)
        {
            var temperature = state.Temperature;
            var targetFraction = _targetFraction.Evaluate(temperature);
            return targetFraction - productFraction;
        }
    }

    public sealed class AvramiReaction : MetallurgyReaction
    {
        private readonly TemperatureTable2D _timeToFraction;
        private readonly double _firstFractionLevel;
        private readonly double _lastFractionLevel;

        /// <summary>
        /// Принимает времена достижения уровней превращения. Строки соответствуют температурам, столбцы — уровням.
        /// </summary>
        public AvramiReaction(string name, int sourcePhaseIndex, int productPhaseIndex, double[] temperatures, double[] fractionLevels, double[,] times)
            : base(name, sourcePhaseIndex, productPhaseIndex, temperatures)
        {
            _timeToFraction = new TemperatureTable2D(temperatures, fractionLevels, times, "fraction level", nameof(fractionLevels), nameof(times));

            _firstFractionLevel = fractionLevels[0];
            _lastFractionLevel = fractionLevels[^1];
            if (_firstFractionLevel <= 0.0 || _lastFractionLevel >= 1.0)
                throw new ArgumentException("Avrami fraction levels must be strictly between zero and one.", nameof(fractionLevels));

            foreach (var time in times)
            {
                if (time <= 0.0)
                    throw new ArgumentException("Avrami times must be positive.", nameof(times));
            }
        }

        /// <summary>
        /// Вычисляет скорость образования фазы по двум опорным уровням и умножает её на шаг.
        /// </summary>
        protected override double CalculateIncrement(in PhaseMaterialState state, double timeStep, double sourceFraction, double productFraction)
        {
            if (timeStep == 0.0 || sourceFraction == 0.0)
                return 0.0;

            var temperature = state.Temperature;
            var firstTime = _timeToFraction.Evaluate(temperature, _firstFractionLevel, nameof(state));
            var lastTime = _timeToFraction.Evaluate(temperature, _lastFractionLevel, nameof(state));
            var firstLevelLog = Math.Log(1.0 - _firstFractionLevel);
            var lastLevelLog = Math.Log(1.0 - _lastFractionLevel);
            var exponent = Math.Log(firstLevelLog / lastLevelLog) / Math.Log(Math.Log(firstTime) / Math.Log(lastTime));
            if (!double.IsFinite(exponent) || exponent <= 0.0)
                return 0.0;

            var coefficient = -firstLevelLog / Math.Pow(firstTime, exponent);
            if (!double.IsFinite(coefficient) || coefficient == 0.0)
                return 0.0;

            var transformedFraction = productFraction / (sourceFraction + productFraction);
            var equivalentTimePower = -Math.Log(1.0 - transformedFraction) / coefficient;
            var rate = sourceFraction * coefficient * exponent * Math.Pow(equivalentTimePower, (exponent - 1.0) / exponent);
            var increment = rate * timeStep;
            return double.IsFinite(increment) ? increment : 0.0;
        }
    }
}

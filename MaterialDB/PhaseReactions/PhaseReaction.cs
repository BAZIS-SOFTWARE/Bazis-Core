using MaterialDB.Core;
using MaterialDB.State;

namespace MaterialDB.Models
{
    public abstract class PhaseReaction
    {
        public string Name { get; }
        public int SourcePhaseIndex { get; }
        public int ProductPhaseIndex { get; }
        public double MinimumTemperature { get; }
        public double MaximumTemperature { get; }

        protected PhaseReaction(string name, int sourcePhaseIndex, int productPhaseIndex, double[] temperatures)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentOutOfRangeException.ThrowIfNegative(sourcePhaseIndex);
            ArgumentOutOfRangeException.ThrowIfNegative(productPhaseIndex);
            ArgumentNullException.ThrowIfNull(temperatures);

            if (sourcePhaseIndex == productPhaseIndex)
                throw new ArgumentException("Source and product phase indices must be different.", nameof(productPhaseIndex));

            if (temperatures.Length < 2 || !double.IsFinite(temperatures[0]) ||
                !double.IsFinite(temperatures[^1]) || temperatures[0] >= temperatures[^1])
                throw new ArgumentException("The phase transition requires a finite, increasing temperature interval with at least two nodes.", nameof(temperatures));

            Name = name;
            SourcePhaseIndex = sourcePhaseIndex;
            ProductPhaseIndex = productPhaseIndex;
            MinimumTemperature = temperatures[0];
            MaximumTemperature = temperatures[^1];
        }

        /// <summary>
        /// Возвращает расчётное приращение доли образующейся фазы за шаг.
        /// Вне температурного диапазона перехода возвращает ноль.
        /// </summary>
        public double EvaluateIncrement(in PhaseMaterialState state, double timeStep)
        {
            ArgumentNullException.ThrowIfNull(state);
            if (!double.IsFinite(timeStep) || timeStep < 0.0)
                throw new ArgumentOutOfRangeException(nameof(timeStep), timeStep, "The time step must be finite and nonnegative.");

            var temperature = state.Temperature;
            if (!double.IsFinite(temperature))
                throw new ArgumentOutOfRangeException(nameof(state), temperature, "The phase transition temperature must be finite.");

            if (temperature < MinimumTemperature || temperature > MaximumTemperature)
                return 0.0;

            var fractions = state.PhaseFractions.Span;
            if (SourcePhaseIndex >= fractions.Length || ProductPhaseIndex >= fractions.Length)
                throw new ArgumentException("The material state must contain both phases of the transition.", nameof(state));

            var sourceFraction = fractions[SourcePhaseIndex];
            var productFraction = fractions[ProductPhaseIndex];
            if (!double.IsFinite(sourceFraction) || sourceFraction < 0.0 || sourceFraction > 1.0 ||
                !double.IsFinite(productFraction) || productFraction < 0.0 || productFraction > 1.0)
                throw new ArgumentException("Phase fractions involved in the transition must be finite and between zero and one.", nameof(state));

            return CalculateIncrement(in state, timeStep);
        }

        /// <summary>
        /// Вычисляет приращение по модели для проверенного состояния материала.
        /// </summary>
        protected abstract double CalculateIncrement(in PhaseMaterialState state, double timeStep);
    }

    public sealed class KostinenReaction : PhaseReaction
    {
        private readonly Table1D _targetFraction;

        public KostinenReaction(string name, int sourcePhaseIndex, int productPhaseIndex, double[] temperatures, double[] targetFractions)
            : base(name, sourcePhaseIndex, productPhaseIndex, temperatures)
        {
            _targetFraction = new Table1D(temperatures, targetFractions);
            foreach (var fraction in targetFractions)
            {
                if (fraction < 0.0 || fraction > 1.0)
                    throw new ArgumentException("Target phase fractions must be between zero and one.", nameof(targetFractions));
            }
        }

        /// <summary>
        /// Возвращает разность целевой и текущей долей образующейся фазы.
        /// </summary>
        protected override double CalculateIncrement(in PhaseMaterialState state, double timeStep)
        {
            var temperature = state.Temperature;
            var targetFraction = _targetFraction.Evaluate(temperature);
            var productFraction = state.PhaseFractions.Span[ProductPhaseIndex];
            return targetFraction - productFraction;
        }
    }

    public sealed class AvramiReaction : PhaseReaction
    {
        private readonly Table2D _timeToFraction;
        private readonly double _firstFractionLevel;
        private readonly double _lastFractionLevel;

        /// <summary>
        /// Принимает времена достижения уровней превращения. Строки соответствуют температурам, столбцы — уровням.
        /// </summary>
        public AvramiReaction(string name, int sourcePhaseIndex, int productPhaseIndex, double[] temperatures, double[] fractionLevels, double[,] times)
            : base(name, sourcePhaseIndex, productPhaseIndex, temperatures)
        {
            _timeToFraction = new Table2D(temperatures, fractionLevels, times, "fraction level", nameof(fractionLevels), nameof(times));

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
        /// Вычисляет приращение по двум опорным уровням и учитывает начальную долю продукта.
        /// </summary>
        protected override double CalculateIncrement(in PhaseMaterialState state, double timeStep)
        {
            var fractions = state.PhaseFractions.Span;
            var sourceFraction = fractions[SourcePhaseIndex];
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

            var productFraction = fractions[ProductPhaseIndex];
            var initialIncrement = 0.0;
            if (productFraction == 0.0)
            {
                if (sourceFraction <= _firstFractionLevel)
                    return 0.0;

                initialIncrement = _firstFractionLevel;
                productFraction = initialIncrement;
                sourceFraction -= initialIncrement;
            }

            var transformedFraction = productFraction / (sourceFraction + productFraction);
            var equivalentTimePower = -Math.Log(1.0 - transformedFraction) / coefficient;
            var rate = sourceFraction * coefficient * exponent * Math.Pow(equivalentTimePower, (exponent - 1.0) / exponent);
            var increment = rate * timeStep;
            return initialIncrement + (double.IsFinite(increment) ? increment : 0.0);
        }
    }
}

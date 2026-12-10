using MaterialDB.MaterialData;

namespace MaterialDB.Models
{
    /// <summary>
    /// Модель роста аустенитного зерна при заданном температурном цикле.
    /// </summary>
    public sealed class FilatovGrainSizeModel
    {
        private const double GasConstant = 8.314;
        private const double KelvinOffset = 273.15;

        private readonly double _logPrefactor;
        private readonly double _activationEnergyOverGasConstant;
        private readonly double _timeExponent;

        public double AustenitizationTemperature { get; }

        /// <summary>
        /// Задаёт параметры роста зерна и вычисляет порог Ac3 по составу.
        /// Энергия активации задаётся в Дж/моль, состав — в массовых процентах.
        /// </summary>
        public FilatovGrainSizeModel(double activationEnergy, double prefactor, double timeExponent, IReadOnlyDictionary<ChemElement, float> chemicalComposition)
        {
            ArgumentNullException.ThrowIfNull(chemicalComposition);
            if (!double.IsFinite(activationEnergy) || activationEnergy < 0.0)
                throw new ArgumentOutOfRangeException(nameof(activationEnergy), "Activation energy must be finite and nonnegative.");
            if (!double.IsFinite(prefactor) || prefactor <= 0.0)
                throw new ArgumentOutOfRangeException(nameof(prefactor), "The prefactor must be finite and positive.");
            if (!double.IsFinite(timeExponent) || timeExponent <= 0.0)
                throw new ArgumentOutOfRangeException(nameof(timeExponent), "The time exponent must be finite and positive.");

            foreach (var content in chemicalComposition.Values)
            {
                if (!float.IsFinite(content) || content < 0.0f)
                    throw new ArgumentException("Element contents must be finite and nonnegative.", nameof(chemicalComposition));
            }

            _logPrefactor = Math.Log(prefactor);
            _activationEnergyOverGasConstant = activationEnergy / GasConstant;
            _timeExponent = timeExponent;

            var carbon = chemicalComposition.GetValueOrDefault(ChemElement.C);
            var silicon = chemicalComposition.GetValueOrDefault(ChemElement.Si);
            var nickel = chemicalComposition.GetValueOrDefault(ChemElement.Ni);
            var molybdenum = chemicalComposition.GetValueOrDefault(ChemElement.Mo);
            var vanadium = chemicalComposition.GetValueOrDefault(ChemElement.V);
            var tungsten = chemicalComposition.GetValueOrDefault(ChemElement.W);
            var manganese = chemicalComposition.GetValueOrDefault(ChemElement.Mn);
            var chromium = chemicalComposition.GetValueOrDefault(ChemElement.Cr);
            var copper = chemicalComposition.GetValueOrDefault(ChemElement.Cu);
            var phosphorus = chemicalComposition.GetValueOrDefault(ChemElement.P);
            var aluminum = chemicalComposition.GetValueOrDefault(ChemElement.Al);
            var arsenic = chemicalComposition.GetValueOrDefault(ChemElement.As);
            var titanium = chemicalComposition.GetValueOrDefault(ChemElement.Ti);
            var carbonRoot = Math.Sqrt(carbon);

            AustenitizationTemperature = 910.0 - 203.0 * carbonRoot + 44.7 * silicon
                - 15.2 * nickel + 31.5 * molybdenum + 104.0 * vanadium + 13.1 * tungsten
                - 30.0 * manganese + 11.0 * chromium + 20.0 * copper - 700.0 * phosphorus
                - 400.0 * aluminum - 120.0 * arsenic - 400.0 * titanium;

            if (AustenitizationTemperature <= -KelvinOffset)
                throw new ArgumentException("The calculated austenitization temperature must be above absolute zero.", nameof(chemicalComposition));
        }

        /// <summary>
        /// Вычисляет размер зерна в конце интервала с линейным изменением температуры.
        /// Температуры задаются в °C, длительность — в секундах.
        /// </summary>
        public double Calc(double initialGrainSize, double startTemperature, double endTemperature, double timeStep, int stepCount)
        {
            if (!double.IsFinite(initialGrainSize) || initialGrainSize < 0.0)
                throw new ArgumentOutOfRangeException(nameof(initialGrainSize), "The initial grain size must be finite and nonnegative.");
            if (!double.IsFinite(startTemperature) || startTemperature <= -KelvinOffset)
                throw new ArgumentOutOfRangeException(nameof(startTemperature), "Temperature must be finite and above absolute zero.");
            if (!double.IsFinite(endTemperature) || endTemperature <= -KelvinOffset)
                throw new ArgumentOutOfRangeException(nameof(endTemperature), "Temperature must be finite and above absolute zero.");
            if (!double.IsFinite(timeStep) || timeStep < 0.0)
                throw new ArgumentOutOfRangeException(nameof(timeStep), "The time step must be finite and nonnegative.");
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepCount);

            var maximumTemperature = Math.Max(startTemperature, endTemperature);
            if (timeStep == 0.0 || maximumTemperature < AustenitizationTemperature)
                return initialGrainSize;

            var initialLogSize = initialGrainSize == 0.0 ? double.NegativeInfinity : Math.Log(initialGrainSize);
            var initialWeight = initialGrainSize == 0.0 ? 0.0 : 1.0;
            var largestLogTerm = initialLogSize;
            var scaledSum = initialWeight;
            var logStepDuration = Math.Log(timeStep) - Math.Log(stepCount);
            var temperatureChange = endTemperature - startTemperature;
            var previousTemperature = startTemperature;

            for (var step = 0; step < stepCount; step++)
            {
                var position = (step + 1.0) / stepCount;
                var nextTemperature = step == stepCount - 1
                    ? endTemperature
                    : startTemperature + temperatureChange * position;

                var minimum = Math.Min(previousTemperature, nextTemperature);
                var maximum = Math.Max(previousTemperature, nextTemperature);
                previousTemperature = nextTemperature;

                if (maximum < AustenitizationTemperature)
                    continue;

                var activeMinimum = Math.Max(minimum, AustenitizationTemperature);
                var activeSpan = maximum - activeMinimum;
                var temperatureSpan = maximum - minimum;
                var logDuration = logStepDuration;
                if (activeSpan < temperatureSpan)
                {
                    if (activeSpan == 0.0)
                        continue;

                    logDuration += Math.Log(activeSpan) - Math.Log(temperatureSpan);
                }

                var temperatureKelvin = activeMinimum + 0.5 * activeSpan + KelvinOffset;
                var logCoefficient = _logPrefactor - _activationEnergyOverGasConstant / temperatureKelvin;
                var logTerm = logCoefficient + _timeExponent * logDuration;
                if (double.IsNegativeInfinity(logTerm))
                    continue;
                if (!double.IsFinite(logTerm))
                    throw new OverflowException("The calculated grain size is outside the finite range.");

                // Суммируем вклады в d^(1/n), масштабируя их по наибольшему слагаемому.
                if (logTerm > largestLogTerm)
                {
                    var scale = Math.Exp((largestLogTerm - logTerm) / _timeExponent);
                    scaledSum = scaledSum * scale + 1.0;
                    largestLogTerm = logTerm;
                }
                else
                {
                    scaledSum += Math.Exp((logTerm - largestLogTerm) / _timeExponent);
                }
            }

            if (largestLogTerm == initialLogSize && scaledSum == initialWeight)
                return initialGrainSize;

            var logScaledSum = Math.Log(scaledSum);
            var logGrainSize = largestLogTerm + _timeExponent * logScaledSum;
            var grainSize = Math.Exp(logGrainSize);
            if (!double.IsFinite(grainSize))
                throw new OverflowException("The calculated grain size is outside the finite range.");

            return Math.Max(initialGrainSize, grainSize);
        }
    }
}

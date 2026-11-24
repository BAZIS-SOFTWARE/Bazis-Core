using MaterialDB.MaterialData.MetallurgicalData;

namespace MaterialDB.Core
{
    public interface IMaterialState
    {
        public double Temperature { get; init; }
    }
    public abstract class MaterialState : IMaterialState
    {
        private protected double _temperature;

        public double Temperature
        {
            get => _temperature;
            init => _temperature = value;
        }
    }

    public abstract class FluidMaterialState : MaterialState
    {
        public double Pressure { get; init; }

        /// <summary>
        /// Модуль скорости сдвига в обратных секундах, если он задан.
        /// </summary>
        public double? ShearRate { get; init; }
    }

    public abstract class MetallMaterialState : MaterialState
    {
        private readonly double[] _phaseFractions;

        public ReadOnlyMemory<double> PhaseFractions => _phaseFractions;

        /// <summary>
        /// Накопленная эквивалентная пластическая деформация.
        /// </summary>
        public double EquivalentPlasticStrain { get; init; }

        /// <summary>
        /// Задаёт начальную температуру и копирует начальные доли в порядке фаз материала.
        /// </summary>
        protected MetallMaterialState(double temperature, IReadOnlyList<PhaseDefinition> phases)
        {
            ArgumentNullException.ThrowIfNull(phases);
            if (!double.IsFinite(temperature))
                throw new ArgumentOutOfRangeException(nameof(temperature), "Temperature must be finite.");

            Temperature = temperature;
            _phaseFractions = new double[phases.Count];
            for (var i = 0; i < phases.Count; i++)
                _phaseFractions[i] = phases[i].InitialMassFraction;
        }

        /// <summary>
        /// Обновляет температуру и массовые доли, переданные в порядке фаз материала.
        /// </summary>
        public void Update(double temperature, ReadOnlySpan<double> phaseFractions)
        {
            if (phaseFractions.Length != _phaseFractions.Length)
                throw new ArgumentException("The number of fractions must match the number of material phases.", nameof(phaseFractions));

            if (!double.IsFinite(temperature))
                throw new ArgumentOutOfRangeException(nameof(temperature), "Temperature must be finite.");

            var totalFraction = 0.0;
            foreach (var fraction in phaseFractions)
            {
                if (!double.IsFinite(fraction) || fraction < 0.0 || fraction > 1.0)
                    throw new ArgumentException("Phase fractions must be finite and between zero and one.", nameof(phaseFractions));

                totalFraction += fraction;
            }

            if (Math.Abs(totalFraction - 1.0) > PhaseDefinition.FractionSumTolerance)
                throw new ArgumentException("Phase fractions must sum to one within 1e-6.", nameof(phaseFractions));

            phaseFractions.CopyTo(_phaseFractions);
            _temperature = temperature;
        }
    }
}

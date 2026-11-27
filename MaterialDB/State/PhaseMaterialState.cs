using MaterialDB.MaterialData.MetallurgicalData;

namespace MaterialDB.State
{
    public abstract class PhaseMaterialState : MaterialState
    {
        private readonly double[] _phaseFractions;

        public ReadOnlyMemory<double> PhaseFractions => _phaseFractions;

        /// <summary>
        /// Задаёт начальную температуру и копирует начальные доли в порядке фаз материала.
        /// </summary>
        protected PhaseMaterialState(double temperature, IReadOnlyList<PhaseDefinition> phases)
        {
            ArgumentNullException.ThrowIfNull(phases);
            Temperature = temperature;
            _phaseFractions = new double[phases.Count];
            for (var i = 0; i < phases.Count; i++)
                _phaseFractions[i] = phases[i].InitialMassFraction;
        }

        /// <summary>
        /// Обновляет массовые доли, переданные в порядке фаз материала.
        /// </summary>
        public void Update(ReadOnlySpan<double> phaseFractions)
        {
            if (phaseFractions.Length != _phaseFractions.Length)
                throw new ArgumentException("The number of fractions must match the number of material phases.", nameof(phaseFractions));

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
        }
    }
}

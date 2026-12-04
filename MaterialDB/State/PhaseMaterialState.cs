using MaterialDB.MaterialData.MetallurgicalData;
using MaterialDB.Materials;

namespace MaterialDB.State
{
    public abstract class PhaseMaterialState : MaterialState
    {
        private readonly double[] _phaseFractions;

        public ReadOnlyMemory<double> PhaseFractions => _phaseFractions;

        /// <summary>
        /// Создаёт состояние однофазного материала с заданной температурой.
        /// </summary>
        protected PhaseMaterialState(double temperature)
        {
            Temperature = temperature;
            _phaseFractions = [1.0];
        }

        /// <summary>
        /// Копирует начальные доли из упорядоченного списка фаз материала.
        /// </summary>
        protected PhaseMaterialState(double temperature, IReadOnlyList<MaterialPhase> phases)
        {
            ArgumentNullException.ThrowIfNull(phases);
            if (phases.Count == 0)
                throw new ArgumentException("The material state requires at least one phase.", nameof(phases));

            Temperature = temperature;
            _phaseFractions = new double[phases.Count];
            for (var i = 0; i < phases.Count; i++)
            {
                var phase = phases[i] ?? throw new ArgumentException("Material phases must be nonnull.", nameof(phases));
                _phaseFractions[i] = phase.InitialFraction;
            }

            Update(_phaseFractions);
        }

        /// <summary>
        /// Задаёт начальную температуру и копирует начальные доли в порядке фаз материала.
        /// </summary>
        protected PhaseMaterialState(double temperature, IReadOnlyList<PhaseDefinition> phases)
        {
            ArgumentNullException.ThrowIfNull(phases);
            Temperature = temperature;
            _phaseFractions = new double[phases.Count];
            for (var i = 0; i < phases.Count; i++)
                _phaseFractions[i] = phases[i].InitialFraction;
        }

        /// <summary>
        /// Обновляет доли, переданные в порядке фаз и в основании материала.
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

            if (Math.Abs(totalFraction - 1.0) > MaterialPhase.FractionSumTolerance)
                throw new ArgumentException("Phase fractions must sum to one within 1e-6.", nameof(phaseFractions));

            phaseFractions.CopyTo(_phaseFractions);
        }
    }
}

using MaterialDB.MaterialData.MetallurgicalData;
using MaterialDB.Materials;

namespace MaterialDB.State
{
    public sealed class TermalSolidMaterialState : PhaseMaterialState
    {
        /// <summary>
        /// Скорость изменения температуры в точке твёрдого материала.
        /// </summary>
        public double HeatingRate { get; set; }

        /// <summary>
        /// Задаёт начальную температуру и доли фаз в тепловом состоянии.
        /// </summary>
        public TermalSolidMaterialState(double temperature, IReadOnlyList<PhaseDefinition> phases)
            : base(temperature, phases)
        {
        }

        /// <summary>
        /// Задаёт температуру и начальные доли из списка фаз материала.
        /// </summary>
        public TermalSolidMaterialState(double temperature, IReadOnlyList<MaterialPhase> phases)
            : base(temperature, phases)
        {
        }
    }
}

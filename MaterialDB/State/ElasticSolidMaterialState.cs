using MaterialDB.Core;
using MaterialDB.MaterialData.MetallurgicalData;
using MaterialDB.Materials;

namespace MaterialDB.State
{
    public class ElasticSolidMaterialState : PhaseMaterialState
    {
        /// <summary>
        /// Тензор полных деформаций в точке материала. Сдвиги заданы в тензорной форме.
        /// </summary>
        public StrainTensor Strain { get; set; } = StrainTensor.Zero;

        /// <summary>
        /// Тензор напряжений в точке материала.
        /// </summary>
        public StressTensor Stress { get; set; } = StressTensor.Zero;

        /// <summary>
        /// Тензор тепловых деформаций в точке материала. Сдвиги заданы в тензорной форме.
        /// </summary>
        public StrainTensor ThermalStrain { get; set; } = StrainTensor.Zero;

        /// <summary>
        /// Задаёт температуру и начальные доли фаз в упругом состоянии.
        /// </summary>
        public ElasticSolidMaterialState(double temperature, IReadOnlyList<PhaseDefinition> phases)
            : base(temperature, phases)
        {
        }

        /// <summary>
        /// Задаёт температуру и начальные доли из списка фаз материала.
        /// </summary>
        public ElasticSolidMaterialState(double temperature, IReadOnlyList<MaterialPhase> phases)
            : base(temperature, phases)
        {
        }
    }
}

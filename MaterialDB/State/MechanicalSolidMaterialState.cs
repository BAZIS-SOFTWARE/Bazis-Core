using MaterialDB.Core;
using MaterialDB.MaterialData.MetallurgicalData;
using MaterialDB.Materials;

namespace MaterialDB.State
{
    /// <summary>
    /// Хранит состояние точки твёрдого материала при механическом расчёте.
    /// </summary>
    public sealed class MechanicalSolidMaterialState : PhaseMaterialState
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
        /// Тензор упругих деформаций в точке материала. Сдвиги заданы в тензорной форме.
        /// </summary>
        public StrainTensor ElasticStrain { get; set; } = StrainTensor.Zero;

        /// <summary>
        /// Тензор пластической коррекции приращения деформации в точке материала. Сдвиги заданы в тензорной форме.
        /// </summary>
        public StrainTensor PlasticCorrection { get; set; } = StrainTensor.Zero;

        /// <summary>
        /// Накопленная эквивалентная пластическая деформация.
        /// </summary>
        public double CumulativePlasticStrain { get; set; }

        /// <summary>
        /// Задаёт начальные температуру и доли фаз в механическом состоянии.
        /// </summary>
        public MechanicalSolidMaterialState(double temperature, IReadOnlyList<PhaseDefinition> phases)
            : base(temperature, phases)
        {
        }

        /// <summary>
        /// Задаёт температуру и начальные доли из списка фаз материала.
        /// </summary>
        public MechanicalSolidMaterialState(double temperature, IReadOnlyList<MaterialPhase> phases)
            : base(temperature, phases)
        {
        }
    }
}

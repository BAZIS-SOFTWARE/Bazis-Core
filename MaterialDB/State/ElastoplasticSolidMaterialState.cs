using MaterialDB.Core;
using MaterialDB.MaterialData.MetallurgicalData;
using MaterialDB.Materials;

namespace MaterialDB.State
{
    public sealed class ElastoplasticSolidMaterialState : ElasticSolidMaterialState
    {
        /// <summary>
        /// Тензор упругих деформаций в точке материала. Сдвиги заданы в тензорной форме.
        /// </summary>
        public StrainTensor ElasticStrain { get; set; } = StrainTensor.Zero;

        /// <summary>
        /// Тензор пластической коррекции приращения деформации в точке материала.
        /// </summary>
        public StrainTensor PlasticCorrection { get; set; } = StrainTensor.Zero;

        /// <summary>
        /// Накопленная эквивалентная пластическая деформация.
        /// </summary>
        public double CumulativePlasticStrain { get; set; }

        /// <summary>
        /// Задаёт температуру и начальные доли фаз в упругопластическом состоянии.
        /// </summary>
        public ElastoplasticSolidMaterialState(double temperature, IReadOnlyList<PhaseDefinition> phases)
            : base(temperature, phases)
        {
        }

        /// <summary>
        /// Задаёт температуру и начальные доли из списка фаз материала.
        /// </summary>
        public ElastoplasticSolidMaterialState(double temperature, IReadOnlyList<MaterialPhase> phases)
            : base(temperature, phases)
        {
        }
    }
}

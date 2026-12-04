using MaterialDB.Materials;

namespace MaterialDB.State
{
    public abstract class FluidMaterialState : PhaseMaterialState
    {
        /// <summary>
        /// Создаёт однофазное состояние флюида с начальной нулевой температурой.
        /// </summary>
        protected FluidMaterialState() : base(0.0)
        {
        }

        /// <summary>
        /// Задаёт температуру и копирует начальные доли фаз флюида.
        /// </summary>
        protected FluidMaterialState(double temperature, IReadOnlyList<MaterialPhase> phases) : base(temperature, phases)
        {
        }

        public double Pressure { get; init; }

        /// <summary>
        /// Модуль скорости сдвига в обратных секундах, если он задан.
        /// </summary>
        public double? ShearRate { get; init; }
    }
}

namespace MaterialDB.State
{
    public abstract class FluidMaterialState : MaterialState
    {
        public double Pressure { get; init; }

        /// <summary>
        /// Модуль скорости сдвига в обратных секундах, если он задан.
        /// </summary>
        public double? ShearRate { get; init; }
    }
}

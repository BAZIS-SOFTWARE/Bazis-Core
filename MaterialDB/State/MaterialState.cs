namespace MaterialDB.State
{
    public abstract class MaterialState : IMaterialState
    {
        private double _temperature;

        /// <summary>
        /// Текущая температура в точке материала. Значение должно быть конечным.
        /// </summary>
        public double Temperature
        {
            get => _temperature;
            set
            {
                if (!double.IsFinite(value))
                    throw new ArgumentOutOfRangeException(nameof(value), "Temperature must be finite.");

                _temperature = value;
            }
        }
    }
}

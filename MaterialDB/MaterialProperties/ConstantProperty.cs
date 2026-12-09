using MaterialDB.State;

namespace MaterialDB.MaterialProperties
{
    public sealed class ConstantProperty<TState> : IMaterialProperty<TState> where TState : IMaterialState
    {
        private double _value;

        /// <summary>
        /// Текущее значение константы.
        /// </summary>
        public double Value => Volatile.Read(ref _value);

        public ConstantProperty(double value)
        {
            SetConstantPropertyValue(value);
        }

        /// <summary>
        /// Задаёт новое значение константы после проверки его конечности.
        /// </summary>
        public void SetConstantPropertyValue(double value)
        {
            if (!double.IsFinite(value))
                throw new ArgumentException("The constant property value must be finite.", nameof(value));

            Volatile.Write(ref _value, value);
        }

        public double Evaluate(in TState state) => Value;
    }
}

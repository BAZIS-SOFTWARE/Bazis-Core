using MaterialDB.State;

namespace MaterialDB.MaterialProperties
{
    public sealed class ConstantProperty<TState> : IMaterialProperty<TState> where TState : IMaterialState
    {
        internal double Value { get; }

        public ConstantProperty(double value)
        {
            if (!double.IsFinite(value))
                throw new ArgumentException("The constant property value must be finite.", nameof(value));

            Value = value;
        }

        public double Evaluate(in TState state) => Value;
    }
}

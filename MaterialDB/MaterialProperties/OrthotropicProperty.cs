using MaterialDB.State;

namespace MaterialDB.MaterialProperties
{
    public sealed class OrthotropicProperty<TState> where TState : IMaterialState
    {
        public IMaterialProperty<TState> X { get; }
        public IMaterialProperty<TState> Y { get; }
        public IMaterialProperty<TState> Z { get; }

        /// <summary>
        /// Задаёт свойства вдоль трёх главных осей материала.
        /// </summary>
        public OrthotropicProperty(IMaterialProperty<TState> x, IMaterialProperty<TState> y, IMaterialProperty<TState> z)
        {
            X = x ?? throw new ArgumentNullException(nameof(x));
            Y = y ?? throw new ArgumentNullException(nameof(y));
            Z = z ?? throw new ArgumentNullException(nameof(z));
        }
    }
}

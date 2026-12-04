namespace MaterialDB.Materials
{
    /// <summary>
    /// Описывает фазу материала и её начальную долю.
    /// </summary>
    public abstract class MaterialPhase
    {
        internal const double FractionSumTolerance = 1e-6;

        public string Name { get; }
        public double InitialFraction { get; }

        /// <summary>
        /// Задаёт имя фазы и проверяет её начальную долю.
        /// </summary>
        protected MaterialPhase(string name, double initialFraction)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            if (!double.IsFinite(initialFraction) || initialFraction < 0.0 || initialFraction > 1.0)
                throw new ArgumentOutOfRangeException(nameof(initialFraction), "The initial fraction must be finite and between zero and one.");

            Name = name;
            InitialFraction = initialFraction;
        }
    }
}

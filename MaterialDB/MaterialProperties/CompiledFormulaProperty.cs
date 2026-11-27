using MaterialDB.State;

namespace MaterialDB.MaterialProperties
{
    /// <summary>
    /// Вычисляет скалярное свойство по формуле, скомпилированной при создании.
    /// </summary>
    public sealed class CompiledFormulaProperty<TState> : IMaterialProperty<TState> where TState : IMaterialState
    {
        private readonly Func<TState, double> _evaluate;

        public string ExpressionText { get; }

        /// <summary>
        /// Сохраняет исходный текст выражения и его скомпилированный делегат.
        /// </summary>
        internal CompiledFormulaProperty(string expressionText, Func<TState, double> evaluate)
        {
            ExpressionText = expressionText;
            _evaluate = evaluate;
        }

        /// <summary>
        /// Вычисляет свойство по текущему состоянию точки и проверяет конечность результата.
        /// </summary>
        public double Evaluate(in TState state)
        {
            ArgumentNullException.ThrowIfNull(state);

            var value = _evaluate(state);
            if (!double.IsFinite(value))
                throw new ArithmeticException($"Formula '{ExpressionText}' returned a non-finite value.");

            return value;
        }
    }
}

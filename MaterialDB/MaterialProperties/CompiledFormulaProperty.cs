using MaterialDB.State;

namespace MaterialDB.MaterialProperties
{
    /// <summary>
    /// Вычисляет скалярное свойство по скомпилированной формуле.
    /// </summary>
    public sealed class CompiledFormulaProperty<TState> : IMaterialProperty<TState> where TState : IMaterialState
    {
        private sealed record Formula(string Text, Func<TState, double> Evaluate);

        private readonly Func<string, Func<TState, double>> _compile;
        private Formula _formula;

        public string ExpressionText => Volatile.Read(ref _formula).Text;

        /// <summary>
        /// Компилирует начальное выражение и сохраняет правила компиляции для следующих правок.
        /// </summary>
        internal CompiledFormulaProperty(string expressionText, Func<string, Func<TState, double>> compile)
        {
            _compile = compile;
            var evaluate = _compile(expressionText);
            _formula = new Formula(expressionText, evaluate);
        }

        /// <summary>
        /// Проверяет и компилирует новое выражение перед заменой текущей формулы.
        /// </summary>
        public void SetPropertyFormula(string expression)
        {
            var evaluate = _compile(expression);
            var replacement = new Formula(expression, evaluate);
            Volatile.Write(ref _formula, replacement);
        }

        /// <summary>
        /// Вычисляет свойство по текущему состоянию точки и проверяет конечность результата.
        /// </summary>
        public double Evaluate(in TState state)
        {
            ArgumentNullException.ThrowIfNull(state);

            var formula = Volatile.Read(ref _formula);
            var value = formula.Evaluate(state);
            if (!double.IsFinite(value))
                throw new ArithmeticException($"Formula '{formula.Text}' returned a non-finite value.");

            return value;
        }
    }
}

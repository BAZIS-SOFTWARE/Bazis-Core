using System.Linq.Expressions;
using DynamicExpresso;
using DynamicExpresso.Exceptions;
using MaterialDB.State;

namespace MaterialDB.MaterialProperties
{
    /// <summary>
    /// Компилирует формулы свойств с числовыми аргументами в единицах MaterialDB.
    /// </summary>
    public sealed class FormulaPropertyFactory
    {
        /// <summary>
        /// Создаёт свойство флюида с T в градусах Цельсия и P в МПа.
        /// Для вязкости жидкости можно разрешить аргумент ShearRate в обратных секундах.
        /// </summary>
        public CompiledFormulaProperty<FluidMaterialState> CreateFluidProperty(string expression, bool allowShearRate = false)
        {
            var arguments = new Dictionary<string, Expression<Func<FluidMaterialState, double?>>>
            {
                ["T"] = state => state.Temperature,
                ["P"] = state => state.Pressure
            };

            if (allowShearRate)
                arguments.Add("ShearRate", state => state.ShearRate);

            return Compile(expression, arguments);
        }

        /// <summary>
        /// Проверяет формулу и связывает использованные параметры с состоянием точки.
        /// </summary>
        private CompiledFormulaProperty<TState> Compile<TState>(string expression, Dictionary<string, Expression<Func<TState, double?>>> arguments) where TState : IMaterialState
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(expression);

            var parameters = arguments.Keys.Select(name => new Parameter(name, typeof(double))).ToArray();
            var interpreter = new Interpreter(InterpreterOptions.None);
            interpreter.Reference(typeof(Math));
            interpreter.EnableAssignment(AssignmentOperators.None);
            interpreter.SetDefaultNumberType(DefaultNumberType.Double);

            Lambda parsed;
            try
            {
                parsed = interpreter.Parse(expression, typeof(double), parameters);
            }
            catch (ParseException exception)
            {
                throw new ArgumentException($"Invalid material property formula: {exception.Message}", nameof(expression), exception);
            }

            var validator = new FormulaExpressionValidator();
            validator.Visit(parsed.Expression);

            var state = Expression.Parameter(typeof(TState), "state");
            var variables = new List<ParameterExpression>();
            var body = new List<Expression>();
            foreach (var parameter in parsed.UsedParameters)
            {
                var name = parameter.Name;
                var isShearRate = name == "ShearRate";
                var validateValue = (double? value) =>
                {
                    if (value is not double scalar || !double.IsFinite(scalar))
                        throw new ArgumentException($"Formula argument '{name}' must be present and finite.", nameof(state));
                    if (isShearRate && scalar < 0.0)
                        throw new ArgumentException("Formula argument 'ShearRate' must be non-negative.", nameof(state));

                    return scalar;
                };

                var readValue = Expression.Invoke(arguments[name], state);
                var validation = Expression.Constant(validateValue);
                var checkedValue = Expression.Invoke(validation, readValue);
                var assignment = Expression.Assign(parameter.Expression, checkedValue);
                variables.Add(parameter.Expression);
                body.Add(assignment);
            }

            body.Add(parsed.Expression);
            var block = Expression.Block(variables, body);
            var evaluate = Expression.Lambda<Func<TState, double>>(block, state);
            var compiled = evaluate.Compile();
            return new CompiledFormulaProperty<TState>(expression, compiled);
        }

        private sealed class FormulaExpressionValidator : ExpressionVisitor
        {
            /// <summary>
            /// Проверяет, что дерево содержит только операции над числами и разрешённые функции.
            /// </summary>
            public override Expression? Visit(Expression? node)
            {
                if (node is null)
                    return null;

                var allowed = node switch
                {
                    ConstantExpression { Value: double value } => double.IsFinite(value),
                    ParameterExpression => true,
                    UnaryExpression { Method: null, NodeType: ExpressionType.Negate or ExpressionType.UnaryPlus } => true,
                    BinaryExpression { Method: null, NodeType: ExpressionType.Add or ExpressionType.Subtract or ExpressionType.Multiply or ExpressionType.Divide or ExpressionType.Modulo } => true,
                    MemberExpression member => member.Member.DeclaringType == typeof(Math) && member.Member.Name is nameof(Math.PI) or nameof(Math.E),
                    MethodCallExpression call => call.Method.DeclaringType == typeof(Math) && call.Method.Name is
                        nameof(Math.Abs) or nameof(Math.Acos) or nameof(Math.Asin) or nameof(Math.Atan) or nameof(Math.Atan2) or
                        nameof(Math.Ceiling) or nameof(Math.Cos) or nameof(Math.Cosh) or nameof(Math.Exp) or nameof(Math.Floor) or
                        nameof(Math.Log) or nameof(Math.Log10) or nameof(Math.Max) or nameof(Math.Min) or nameof(Math.Pow) or
                        nameof(Math.Round) or nameof(Math.Sin) or nameof(Math.Sinh) or nameof(Math.Sqrt) or nameof(Math.Tan) or nameof(Math.Tanh),
                    _ => false
                };

                if (!allowed || node.Type != typeof(double))
                    throw new ArgumentException($"Formula contains an unsupported expression: {node}.", "expression");

                return base.Visit(node);
            }
        }
    }
}

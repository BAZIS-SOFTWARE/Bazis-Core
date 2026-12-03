namespace MaterialDB.Utilities
{
    internal static class LinearInterpolation
    {
        /// <summary>
        /// Копирует ось и проверяет число узлов, конечность и порядок координат.
        /// </summary>
        public static double[] CopyValidatedAxis(double[] axis, string axisName, string parameterName)
        {
            if (axis.Length < 2)
                throw new ArgumentException($"The {axisName} axis requires at least two points.", parameterName);

            var nodes = axis.ToArray();
            for (var i = 0; i < nodes.Length; i++)
            {
                if (!double.IsFinite(nodes[i]) || (i > 0 && nodes[i] <= nodes[i - 1]))
                    throw new ArgumentException($"The {axisName} nodes must be finite and strictly increasing.", parameterName);
            }

            return nodes;
        }

        /// <summary>
        /// Проверяет диапазон, находит узлы и вычисляет коэффициент интерполяции.
        /// </summary>
        public static InterpolationInterval FindInterval(double[] axis, double coordinate, string axisName, string parameterName)
        {
            if (!double.IsFinite(coordinate) || coordinate < axis[0] || coordinate > axis[^1])
                throw new ArgumentOutOfRangeException(parameterName, coordinate, $"The coordinate on the {axisName} axis must be in [{axis[0]}, {axis[^1]}].");

            var index = Array.BinarySearch(axis, coordinate);
            if (index >= 0)
                return new InterpolationInterval(index, index, 0.0);

            var upper = ~index;
            var lower = upper - 1;
            var lowerCoordinate = axis[lower];
            var upperCoordinate = axis[upper];
            var width = upperCoordinate - lowerCoordinate;
            var fraction = double.IsPositiveInfinity(width)
                ? (0.5 * coordinate - 0.5 * lowerCoordinate) / (0.5 * upperCoordinate - 0.5 * lowerCoordinate)
                : (coordinate - lowerCoordinate) / width;

            return new InterpolationInterval(lower, upper, fraction);
        }
    }
}

namespace MaterialDB.Utilities
{
    internal readonly struct InterpolationInterval
    {
        private readonly double _fraction;

        public int LowerIndex { get; }
        public int UpperIndex { get; }

        public InterpolationInterval(int lowerIndex, int upperIndex, double fraction)
        {
            LowerIndex = lowerIndex;
            UpperIndex = upperIndex;
            _fraction = fraction;
        }

        /// <summary>
        /// Интерполирует значения в найденных узлах по сохранённому коэффициенту.
        /// </summary>
        public double Interpolate(double lowerValue, double upperValue)
        {
            if (LowerIndex == UpperIndex)
                return lowerValue;

            return (1.0 - _fraction) * lowerValue + _fraction * upperValue;
        }
    }
}

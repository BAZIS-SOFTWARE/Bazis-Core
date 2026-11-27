namespace MaterialDB.Core
{
    /// <summary>
    /// Симметричный тензор напряжений.
    /// </summary>
    public sealed record class StressTensor(double XX, double YY, double ZZ, double XY, double XZ, double YZ)
        : Tensor(XX, YY, ZZ, XY, XZ, YZ)
    {
        internal static readonly StressTensor Zero = new(0.0, 0.0, 0.0, 0.0, 0.0, 0.0);

        /// <summary>
        /// Вычисляет эквивалентное напряжение по Мизесу.
        /// </summary>
        public override double CalculateIntensity() => Math.Sqrt(1.5 * DeviatoricSquaredNorm);
    }
}

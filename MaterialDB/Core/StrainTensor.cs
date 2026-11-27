namespace MaterialDB.Core
{
    /// <summary>
    /// Симметричный тензор деформаций. Сдвиговые компоненты заданы в тензорной форме.
    /// </summary>
    public sealed record class StrainTensor(double XX, double YY, double ZZ, double XY, double XZ, double YZ)
        : Tensor(XX, YY, ZZ, XY, XZ, YZ)
    {
        internal static readonly StrainTensor Zero = new(0.0, 0.0, 0.0, 0.0, 0.0, 0.0);

        /// <summary>
        /// Вычисляет эквивалентную деформацию по девиатору тензора деформаций.
        /// </summary>
        public override double CalculateIntensity() => Math.Sqrt(2.0 / 3.0 * DeviatoricSquaredNorm);
    }
}

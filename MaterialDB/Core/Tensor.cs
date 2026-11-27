namespace MaterialDB.Core
{
    /// <summary>
    /// Компоненты симметричного тензора в трёхмерном пространстве.
    /// </summary>
    public abstract record class Tensor(double XX, double YY, double ZZ, double XY, double XZ, double YZ)
    {
        /// <summary>
        /// Вычисляет среднее главных значений тензора как треть его следа.
        /// </summary>
        public double CalculateMean() => (XX + YY + ZZ) / 3.0;

        /// <summary>
        /// Вычисляет интенсивность тензора с нормировкой для его физической величины.
        /// </summary>
        public abstract double CalculateIntensity();

        /// <summary>
        /// Квадрат нормы Фробениуса девиатора. Каждая сдвиговая компонента входит дважды.
        /// </summary>
        protected double DeviatoricSquaredNorm
        {
            get
            {
                var xxMinusYy = XX - YY;
                var yyMinusZz = YY - ZZ;
                var zzMinusXx = ZZ - XX;
                var normalSquares = xxMinusYy * xxMinusYy + yyMinusZz * yyMinusZz + zzMinusXx * zzMinusXx;
                var shearSquares = XY * XY + XZ * XZ + YZ * YZ;
                return normalSquares / 3.0 + 2.0 * shearSquares;
            }
        }
    }
}

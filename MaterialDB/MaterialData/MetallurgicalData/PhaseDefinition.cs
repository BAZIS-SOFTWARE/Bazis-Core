namespace MaterialDB.MaterialData.MetallurgicalData
{
    /// <summary>
    /// Имя фазы и её начальная объёмная доля в материале.
    /// </summary>
    public sealed record PhaseDefinition(string Name, double InitialFraction)
    {
        internal const double FractionSumTolerance = 1e-6;
    }
}

namespace MaterialDB.MaterialData.MetallurgicalData
{
    /// <summary>
    /// Имя фазы и её начальная массовая доля в материале.
    /// </summary>
    public sealed record PhaseDefinition(string Name, double InitialMassFraction)
    {
        internal const double FractionSumTolerance = 1e-6;
    }
}

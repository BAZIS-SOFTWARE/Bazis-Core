namespace MaterialDB.MaterialData
{
    /// <summary>
    /// Редактируемые индексы фаз «Структуры» для модели твердости Куркина.
    /// В старых записях −1 обозначает отсутствующую фазу.
    /// </summary>
    public sealed class HardnessPhaseIndices
    {
        /// <summary>
        /// Создаёт набор индексов фаз.
        /// </summary>
        public HardnessPhaseIndices(int ferriteIndex, int perliteIndex, int beiniteIndex, int martensiteIndex, int austeniteIndex)
        {
            FerriteIndex = ferriteIndex;
            PerliteIndex = perliteIndex;
            BeiniteIndex = beiniteIndex;
            MartensiteIndex = martensiteIndex;
            AusteniteIndex = austeniteIndex;
        }

        public int FerriteIndex { get; set; }
        public int PerliteIndex { get; set; }
        public int BeiniteIndex { get; set; }
        public int MartensiteIndex { get; set; }
        public int AusteniteIndex { get; set; }
    }
}

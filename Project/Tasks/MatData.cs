using Model.Interfaces;
using Project.Interfaces.Tasks;
using MaterialDB.Materials;
using System;

namespace Project.Tasks
{
    /// <summary>
    /// ObjKind. Экспериментальное перечесление
    /// </summary>
    public enum ObjKind
    {
        Стержни,
        Пластины,
        Объемы
    }

    public class MatData : CondData
    {     
        public MatData(Material material, IGroup group, float start, float stop) : base(group, start, stop)
        {
            Kind = DataKind.Материал;
            Material = material ?? throw new ArgumentNullException(nameof(material));
        }
        /// <summary>
        /// MatName
        /// </summary>
        public Material Material { get; set; }
        /// <inheritdoc/>

        public override string ToString() => FormatAssignment(Material.Name);

        /// <summary>
        /// Формирует строку назначения с ключом материала из каталога проекта.
        /// </summary>
        internal virtual string FormatAssignment(string materialKey) => base.ToString() + $" {materialKey}";
    }
}
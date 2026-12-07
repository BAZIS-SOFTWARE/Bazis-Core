using Model.Interfaces;
using MaterialDB.Materials;
using System;
using System.Collections.Generic;
using System.Text;

namespace Project.Tasks.Materials
{
    public class PlateMatData : MatData
    {
        /// <summary>
        /// Thickness
        /// </summary>
        public double Thickness { get; set; } = 1;
        public PlateMatData(Material material, IGroup group, float start, float stop) :
            base(material, group, start, stop)
        {
        }
/// <inheritdoc/>

        internal override string FormatAssignment(string materialKey)
        {
            return base.FormatAssignment(materialKey) + $" пластины {Thickness}";
        }
    }
}

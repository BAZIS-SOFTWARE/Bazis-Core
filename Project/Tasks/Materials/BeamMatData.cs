using Model.Interfaces;
using MaterialDB.Materials;
using System;
using System.Collections.Generic;
using System.Text;

namespace Project.Tasks.Materials
{
    public class BeamMatData : MatData
    {
        /// <summary>
        /// Diameter
        /// </summary>
        public double Diameter { get; set; } = 1;
        public BeamMatData(float diam, Material material, IGroup group, float start, float stop) :
            base(material, group, start, stop)
        {
            Diameter = diam;
        }
/// <inheritdoc/>

        internal override string FormatAssignment(string materialKey)
        {
            return base.FormatAssignment(materialKey) + $" стержни {Diameter}";
        }
    }
}

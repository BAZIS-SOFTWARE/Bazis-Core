using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MaterialDB.Core
{
    internal class SolidMaterial : Material<MetallMaterialState>
    {
        public SolidMaterial(string name, IMaterialProperty<MetallMaterialState> density, IMaterialProperty<MetallMaterialState> specificHeat, IMaterialProperty<MetallMaterialState> thermalConductivity)
            : base(name, density, specificHeat, thermalConductivity)
        {
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MaterialDB.Core
{
    public abstract class Material<TState> where TState : IMaterialState
    {
        public string Name { get; }
        public IMaterialProperty<TState> Density { get; }
        public IMaterialProperty<TState> SpecificHeat { get; }
        public IMaterialProperty<TState> ThermalConductivity { get; }

        protected Material(string name, IMaterialProperty<TState> density, IMaterialProperty<TState> specificHeat, IMaterialProperty<TState> thermalConductivity)
        {
            Name = name;
            Density = density;
            SpecificHeat = specificHeat;
            ThermalConductivity = thermalConductivity;
        }
    }
}

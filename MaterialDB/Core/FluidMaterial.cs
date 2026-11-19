using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MaterialDB.Core
{
    // 2. Базовый класс для газов и жидкостей (гидродинамика)
    public abstract class FluidMaterial : Material<FluidMaterialState>
    {
        public IMaterialProperty<FluidMaterialState> DynamicViscosity { get; }

        protected FluidMaterial(string name, IMaterialProperty<FluidMaterialState> density, IMaterialProperty<FluidMaterialState> specificHeat, IMaterialProperty<FluidMaterialState> thermalConductivity, IMaterialProperty<FluidMaterialState> dynamicViscosity)
            : base(name, density, specificHeat, thermalConductivity)
        {
            DynamicViscosity = dynamicViscosity;
        }

        // Вспомогательный метод: кинематическая вязкость вычисляется автоматически
        public double GetKinematicViscosity(in FluidMaterialState state)
        {
            return DynamicViscosity.Evaluate(state) / Density.Evaluate(state);
        }
    }

    // 3. Газ
    public class GasMaterial : FluidMaterial
    {
        public double MolarMass { get; }

        public GasMaterial(string name, double molarMass, IMaterialProperty<FluidMaterialState> density, IMaterialProperty<FluidMaterialState> specificHeat, IMaterialProperty<FluidMaterialState> thermalConductivity, IMaterialProperty<FluidMaterialState> dynamicViscosity)
            : base(name, density, specificHeat, thermalConductivity, dynamicViscosity)
        {
            MolarMass = molarMass;
        }
    }

    // 4. Жидкость (ньютоновская и неньютоновская)
    public class LiquidMaterial : FluidMaterial
    {
        public bool IsNewtonian { get; }

        public LiquidMaterial(string name, bool isNewtonian, IMaterialProperty<FluidMaterialState> density, IMaterialProperty<FluidMaterialState> specificHeat, IMaterialProperty<FluidMaterialState> thermalConductivity, IMaterialProperty<FluidMaterialState> dynamicViscosity)
            : base(name, density, specificHeat, thermalConductivity, dynamicViscosity)
        {
            IsNewtonian = isNewtonian;
        }
    }
}

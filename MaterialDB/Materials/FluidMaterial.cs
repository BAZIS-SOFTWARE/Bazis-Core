using MaterialDB.MaterialData;
using MaterialDB.MaterialProperties;
using MaterialDB.State;

namespace MaterialDB.Materials
{
    // 2. Базовый класс для газов и жидкостей (гидродинамика)
    public abstract class FluidMaterial : Material<FluidMaterialState>
    {
        public IMaterialProperty<FluidMaterialState> DynamicViscosity { get; }
        public IMaterialProperty<FluidMaterialState> ThermalConductivity { get; }

        protected FluidMaterial(string name, IMaterialProperty<FluidMaterialState> density, IMaterialProperty<FluidMaterialState> specificHeat, IMaterialProperty<FluidMaterialState> thermalConductivity, IMaterialProperty<FluidMaterialState> dynamicViscosity)
            : this(name, density, specificHeat, thermalConductivity, dynamicViscosity, null)
        {
        }

        /// <summary>
        /// Задаёт свойства и химический состав газа или жидкости.
        /// </summary>
        protected FluidMaterial(string name, IMaterialProperty<FluidMaterialState> density, IMaterialProperty<FluidMaterialState> specificHeat, IMaterialProperty<FluidMaterialState> thermalConductivity, IMaterialProperty<FluidMaterialState> dynamicViscosity, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition)
            : base(name, density, specificHeat, chemicalComposition)
        {
            DynamicViscosity = dynamicViscosity;
            ThermalConductivity = thermalConductivity;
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
            : this(name, molarMass, density, specificHeat, thermalConductivity, dynamicViscosity, null)
        {
        }

        /// <summary>
        /// Задаёт свойства и химический состав газа.
        /// </summary>
        public GasMaterial(string name, double molarMass, IMaterialProperty<FluidMaterialState> density, IMaterialProperty<FluidMaterialState> specificHeat, IMaterialProperty<FluidMaterialState> thermalConductivity, IMaterialProperty<FluidMaterialState> dynamicViscosity, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition)
            : base(name, density, specificHeat, thermalConductivity, dynamicViscosity, chemicalComposition)
        {
            MolarMass = molarMass;
        }
    }

    // 4. Жидкость (ньютоновская и неньютоновская)
    public class LiquidMaterial : FluidMaterial
    {
        public bool IsNewtonian { get; }

        public LiquidMaterial(string name, bool isNewtonian, IMaterialProperty<FluidMaterialState> density, IMaterialProperty<FluidMaterialState> specificHeat, IMaterialProperty<FluidMaterialState> thermalConductivity, IMaterialProperty<FluidMaterialState> dynamicViscosity)
            : this(name, isNewtonian, density, specificHeat, thermalConductivity, dynamicViscosity, null)
        {
        }

        /// <summary>
        /// Задаёт свойства и химический состав жидкости.
        /// </summary>
        public LiquidMaterial(string name, bool isNewtonian, IMaterialProperty<FluidMaterialState> density, IMaterialProperty<FluidMaterialState> specificHeat, IMaterialProperty<FluidMaterialState> thermalConductivity, IMaterialProperty<FluidMaterialState> dynamicViscosity, IEnumerable<KeyValuePair<ChemElement, float>>? chemicalComposition)
            : base(name, density, specificHeat, thermalConductivity, dynamicViscosity, chemicalComposition)
        {
            IsNewtonian = isNewtonian;
        }
    }
}

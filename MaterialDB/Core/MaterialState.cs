using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MaterialDB.Core
{
    public interface IMaterialState
    {
        public double Temperature { get; init; }
    }
    public abstract class MaterialState : IMaterialState
    {
        public double Temperature { get; init; }
    }

    public abstract class FluidMaterialState : MaterialState
    {
        public double Pressure { get; init; }

        /// <summary>
        /// Модуль скорости сдвига в обратных секундах, если он задан.
        /// </summary>
        public double? ShearRate { get; init; }
    }

    public abstract class MetallMaterialState : MaterialState
    { 

        public ReadOnlyMemory<double> PhaseFractions;
    }
}

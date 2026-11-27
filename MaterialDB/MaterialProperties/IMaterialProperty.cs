using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MaterialDB.State;

namespace MaterialDB.MaterialProperties
{
    public interface IMaterialProperty<TState> where TState : IMaterialState
    {
        double Evaluate(in TState state);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MaterialDB.Core
{
    public interface IMaterialProperty<TState> where TState : IMaterialState
    {
        double Evaluate(in TState state);
    }
}

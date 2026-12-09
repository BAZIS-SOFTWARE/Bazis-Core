using MaterialDB.State;

namespace MaterialDB.Models
{
    public sealed class MetallurgicalModel
    {
        /// <summary>
        /// Интегрирует реакции на равных шагах при линейном изменении температуры
        /// и возвращает новое фазовое состояние с температурой конца интервала.
        /// </summary>
        public PhaseMaterialState Calc(in PhaseMaterialState initialState, double startTemperature, double endTemperature, double timeStep, int stepCount, IReadOnlyList<PhaseReaction> reactions)
        {
            ArgumentNullException.ThrowIfNull(initialState);
            ArgumentNullException.ThrowIfNull(reactions);
            if (!double.IsFinite(startTemperature))
                throw new ArgumentOutOfRangeException(nameof(startTemperature), startTemperature, "The initial temperature must be finite.");
            if (!double.IsFinite(endTemperature))
                throw new ArgumentOutOfRangeException(nameof(endTemperature), endTemperature, "The final temperature must be finite.");
            if (!double.IsFinite(timeStep) || timeStep < 0.0)
                throw new ArgumentOutOfRangeException(nameof(timeStep), timeStep, "The time step must be finite and nonnegative.");
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepCount);

            var result = new PhaseMaterialState(endTemperature, initialState.PhaseFractions.Span);
            var phaseCount = result.PhaseFractions.Length;
            foreach (var reaction in reactions)
            {
                if (reaction is null || reaction.SourcePhaseIndex >= phaseCount || reaction.ProductPhaseIndex >= phaseCount)
                    throw new ArgumentException("Every reaction must reference two phases in the initial state.", nameof(reactions));
            }

            if (timeStep == 0.0 || reactions.Count == 0)
                return result;

            var fractions = result.PhaseFractions.ToArray();
            var substepDuration = timeStep / stepCount;
            var previousTemperature = startTemperature;
            var temperatureChange = endTemperature - startTemperature;
            for (var step = 0; step < stepCount; step++)
            {
                var stepEnd = (step + 1.0) / stepCount;
                var nextTemperature = double.IsFinite(temperatureChange)
                    ? startTemperature + temperatureChange * stepEnd
                    : startTemperature * (1.0 - stepEnd) + endTemperature * stepEnd;
                if (step == stepCount - 1)
                    nextTemperature = endTemperature;

                var minimum = Math.Min(previousTemperature, nextTemperature);
                var maximum = Math.Max(previousTemperature, nextTemperature);
                var temperatureSpan = maximum - minimum;
                foreach (var reaction in reactions)
                {
                    var lower = Math.Max(minimum, reaction.MinimumTemperature);
                    var upper = Math.Min(maximum, reaction.MaximumTemperature);
                    if (lower > upper)
                        continue;

                    var reactionDuration = substepDuration;
                    if (temperatureSpan > 0.0)
                    {
                        var overlap = double.IsFinite(temperatureSpan)
                            ? (upper - lower) / temperatureSpan
                            : (upper * 0.5 - lower * 0.5) / (maximum * 0.5 - minimum * 0.5);
                        reactionDuration *= overlap;
                    }

                    result.Temperature = nextTemperature >= previousTemperature ? upper : lower;
                    var increment = reaction.EvaluateIncrement(result, reactionDuration);
                    if (!double.IsFinite(increment) || increment <= 0.0)
                        continue;

                    var source = reaction.SourcePhaseIndex;
                    var product = reaction.ProductPhaseIndex;
                    var availableFraction = Math.Min(fractions[source], 1.0 - fractions[product]);
                    var transferredFraction = Math.Min(increment, availableFraction);
                    if (transferredFraction == 0.0)
                        continue;

                    fractions[source] -= transferredFraction;
                    fractions[product] += transferredFraction;
                    result.Update(fractions);
                }

                previousTemperature = nextTemperature;
            }

            result.Temperature = endTemperature;
            return result;
        }
    }
}

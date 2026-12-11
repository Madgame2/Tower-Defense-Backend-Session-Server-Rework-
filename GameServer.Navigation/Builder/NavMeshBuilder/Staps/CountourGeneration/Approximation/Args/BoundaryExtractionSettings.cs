using System;
using System.Collections.Generic;
using System.Text;

namespace GameServer.Navigation.Builder.NavMeshBuilder.Staps.CountourGeneration.Approximation.Args
{
    internal readonly struct BoundaryExtractionSettings
    {
        public readonly float MinEpsilonInCells;
        public readonly float MaxEpsilonInCells;
        public readonly float DeviationScaleInCells;

        public BoundaryExtractionSettings(
            float minEpsilonInCells,
            float maxEpsilonInCells,
            float deviationScaleInCells)
        {
            if (minEpsilonInCells < 0f)
                throw new ArgumentOutOfRangeException(nameof(minEpsilonInCells));

            if (maxEpsilonInCells < minEpsilonInCells)
                throw new ArgumentOutOfRangeException(nameof(maxEpsilonInCells));

            if (deviationScaleInCells <= 0f)
                throw new ArgumentOutOfRangeException(nameof(deviationScaleInCells));

            MinEpsilonInCells = minEpsilonInCells;
            MaxEpsilonInCells = maxEpsilonInCells;
            DeviationScaleInCells = deviationScaleInCells;
        }

        public static BoundaryExtractionSettings Default =>
            new(
                minEpsilonInCells: 0.05f,
                maxEpsilonInCells: 0.5f,
                deviationScaleInCells: 1.0f);

        public float CalculateEpsilon(
            float meanDeviation,
            float cellSize)
        {
            float t = Math.Clamp(
                meanDeviation / (cellSize * DeviationScaleInCells),
                0f,
                1f);

            float min = MinEpsilonInCells * cellSize;
            float max = MaxEpsilonInCells * cellSize;

            return max + (min - max) * t;
        }
    }
}

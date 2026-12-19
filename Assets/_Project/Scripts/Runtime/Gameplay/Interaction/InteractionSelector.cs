using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Gameplay.Interaction
{
    /// <summary>
    /// Vybere nejlepší cíl interakce: musí být v dosahu a v kuželu pohledu; preferuje cíl nejblíž středu pohledu,
    /// při podobném úhlu ten bližší. Čistá logika – testovaná EditMode testy.
    /// </summary>
    public static class InteractionSelector
    {
        public static int SelectBest(IReadOnlyList<Vector3> points, Vector3 origin, Vector3 forward,
                                     float maxDistance, float maxAngleDegrees)
        {
            int best = -1;
            float bestScore = float.MaxValue;
            forward = forward.normalized;
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 to = points[i] - origin;
                float dist = to.magnitude;
                if (dist > maxDistance) continue;
                float angle = dist < 0.01f ? 0f : Vector3.Angle(forward, to);
                if (angle > maxAngleDegrees) continue;
                // Úhel váží víc než vzdálenost: hráč čeká, že vybere to, na co se dívá.
                float score = angle / maxAngleDegrees * 2f + dist / maxDistance;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            return best;
        }
    }
}

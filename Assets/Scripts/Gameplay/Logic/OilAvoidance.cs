using System.Collections.Generic;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Pure steering math: bends a walking direction around oil puddles that lie ahead.</summary>
    public static class OilAvoidance
    {
        /// <param name="position">Chef position.</param>
        /// <param name="direction">Desired walking direction (any length).</param>
        /// <param name="oils">Centers of active oil puddles.</param>
        /// <param name="avoidRadius">Keep at least this far from an oil center (oil radius + chef radius + margin).</param>
        /// <param name="lookAhead">Only oils within this distance ahead are considered.</param>
        /// <param name="maxDistance">Distance to the destination; oils beyond it are ignored.</param>
        /// <returns>Normalized direction; unchanged (normalized) when nothing blocks the way.</returns>
        public static Vector2 Steer(Vector2 position, Vector2 direction, IReadOnlyList<Vector2> oils,
            float avoidRadius, float lookAhead, float maxDistance = float.PositiveInfinity)
        {
            if (direction.sqrMagnitude < 1e-8f) return Vector2.zero;
            Vector2 forward = direction.normalized;
            if (oils == null || oils.Count == 0) return forward;

            Vector2 left = new Vector2(-forward.y, forward.x);
            float reach = Mathf.Min(lookAhead + avoidRadius, maxDistance);
            bool found = false;
            float closestAhead = float.MaxValue;
            float blockerSide = 0f;
            float blockerOffset = 0f;

            foreach (Vector2 oil in oils)
            {
                Vector2 toOil = oil - position;
                float ahead = Vector2.Dot(toOil, forward);
                if (ahead <= 0f || ahead > reach) continue;

                float side = Vector2.Dot(toOil, left);
                if (Mathf.Abs(side) >= avoidRadius) continue;

                if (ahead < closestAhead)
                {
                    found = true;
                    closestAhead = ahead;
                    blockerSide = side;
                    blockerOffset = Mathf.Abs(side);
                }
            }

            if (!found) return forward;

            // Turn away from the oil's side; an oil dead ahead is passed on the right.
            Vector2 away = blockerSide > 0f ? -left : blockerSide < 0f ? left : -left;
            float urgency = 1f - blockerOffset / avoidRadius;
            return (forward * (1f - urgency) + away * (0.5f + urgency)).normalized;
        }
    }
}

// Wickwood - routes across the village that stay on the garden paths.
// The baked walkable area (Wickwood > Guide > Bake Paths) marks the painted dirt / stone paths as the "Path" area;
// walking on grass costs more, so a route follows the paths unless a shortcut across the grass is much shorter.
// Used by the guide trail (WWGuide) and the walk out of the Mender's home (WWHomeIntro).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Wickwood
{
    public static class WWNav
    {
        /// NavMesh area index of the painted paths (named "Path" in Project Settings > Navigation).
        public const int PathArea = 3;
        /// How much more a metre of grass costs than a metre of path.
        public static float GrassCost = 3.5f;

        static NavMeshPath path;

        /// Fills `points` with the route from `from` to `to` (both ends included). False when there is no baked route.
        public static bool FindPath(Vector3 from, Vector3 to, List<Vector3> points)
        {
            points.Clear();
            if (path == null) path = new NavMeshPath();
            if (!NavMesh.SamplePosition(from, out var a, 4f, NavMesh.AllAreas) || !NavMesh.SamplePosition(to, out var b, 4f, NavMesh.AllAreas)) return false;
            var filter = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
            filter.SetAreaCost(0, GrassCost); filter.SetAreaCost(PathArea, 1f);
            if (!NavMesh.CalculatePath(a.position, b.position, filter, path) || path.status == NavMeshPathStatus.PathInvalid || path.corners.Length < 2) return false;
            points.Add(from); points.AddRange(path.corners); points.Add(to);
            return true;
        }

        /// True when a spot is on (or right next to) the walkable area: used for safe checkpoints.
        public static bool OnPaths(Vector3 p, float within = 0.6f) => NavMesh.SamplePosition(p, out _, within, NavMesh.AllAreas);
    }
}

using UnityEngine;

namespace NeonDrift.World
{
    /// <summary>
    /// Grid description of a generated city: roads run along every grid line, blocks sit between them.
    /// Provides the road-network queries used by spawning and police navigation.
    /// </summary>
    public class CityLayout
    {
        public const float Cell = 40f;
        public const float RoadWidth = 14f;
        public const float SidewalkWidth = 3f;

        public readonly int Blocks;
        public readonly bool[] Plazas;
        public Vector3 StartPosition;
        public float StartYaw;

        public CityLayout(int blocks)
        {
            Blocks = blocks;
            Plazas = new bool[blocks * blocks];
        }

        public int Nodes { get { return Blocks + 1; } }
        public float Size { get { return Blocks * Cell; } }
        public Vector3 Center { get { return new Vector3(Size * 0.5f, 0f, Size * 0.5f); } }

        public Vector3 NodePosition(Vector2Int n)
        {
            return new Vector3(n.x * Cell, 0f, n.y * Cell);
        }

        public Vector2Int NearestNode(Vector3 p)
        {
            return new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(p.x / Cell), 0, Blocks), Mathf.Clamp(Mathf.RoundToInt(p.z / Cell), 0, Blocks));
        }

        public Vector3 BlockCenter(int bx, int bz)
        {
            return new Vector3((bx + 0.5f) * Cell, 0f, (bz + 0.5f) * Cell);
        }

        public bool IsPlaza(int bx, int bz)
        {
            return Plazas[bz * Blocks + bx];
        }

        public bool IsInside(Vector3 p, float margin)
        {
            float half = RoadWidth * 0.5f - margin;
            return p.x > -half && p.z > -half && p.x < Size + half && p.z < Size + half;
        }

        /// <summary>
        /// Next point to drive towards to reach <paramref name="target"/> along the road grid.
        /// <paramref name="xFirst"/> flips the preferred axis so several pursuers approach from different sides.
        /// </summary>
        public Vector3 NextWaypoint(Vector3 from, Vector3 target, bool xFirst)
        {
            Vector2Int goal = NearestNode(target);
            float gx = from.x / Cell, gz = from.z / Cell;
            int rx = Mathf.Clamp(Mathf.RoundToInt(gx), 0, Blocks), rz = Mathf.Clamp(Mathf.RoundToInt(gz), 0, Blocks);
            float offX = Mathf.Abs(from.x - rx * Cell), offZ = Mathf.Abs(from.z - rz * Cell);
            float lane = RoadWidth * 0.6f;

            if (offX < lane && offZ < lane)
            {
                Vector2Int here = new Vector2Int(rx, rz);
                if (here == goal) return target;
                return NodePosition(Step(here, goal, xFirst));
            }
            if (offZ < lane) // on an east-west road
                return NodePosition(Closer(new Vector2Int(Mathf.Clamp(Mathf.FloorToInt(gx), 0, Blocks), rz),
                                           new Vector2Int(Mathf.Clamp(Mathf.CeilToInt(gx), 0, Blocks), rz), from, goal));
            if (offX < lane) // on a north-south road
                return NodePosition(Closer(new Vector2Int(rx, Mathf.Clamp(Mathf.FloorToInt(gz), 0, Blocks)),
                                           new Vector2Int(rx, Mathf.Clamp(Mathf.CeilToInt(gz), 0, Blocks)), from, goal));
            return NodePosition(new Vector2Int(rx, rz));
        }

        Vector2Int Closer(Vector2Int a, Vector2Int b, Vector3 from, Vector2Int goal)
        {
            float ca = Vector3.Distance(from, NodePosition(a)) + Manhattan(a, goal) * Cell;
            float cb = Vector3.Distance(from, NodePosition(b)) + Manhattan(b, goal) * Cell;
            return ca <= cb ? a : b;
        }

        static int Manhattan(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }

        static Vector2Int Step(Vector2Int from, Vector2Int to, bool xFirst)
        {
            int dx = to.x - from.x, dz = to.y - from.y;
            bool moveX = dx != 0 && (dz == 0 || (xFirst ? Mathf.Abs(dx) * 2 >= Mathf.Abs(dz) : Mathf.Abs(dx) > Mathf.Abs(dz) * 2));
            if (moveX) return new Vector2Int(from.x + (dx > 0 ? 1 : -1), from.y);
            return new Vector2Int(from.x, from.y + (dz > 0 ? 1 : -1));
        }

        /// <summary>Random point on a road segment (not inside an intersection) with the road direction.</summary>
        public Vector3 RandomRoadPoint(System.Random rng, out Vector3 direction)
        {
            bool alongX = rng.Next(2) == 0;
            int line = rng.Next(Nodes);
            int segment = rng.Next(Blocks);
            float t = 0.3f + 0.4f * (float)rng.NextDouble();
            direction = alongX ? Vector3.right : Vector3.forward;
            return alongX ? new Vector3((segment + t) * Cell, 0f, line * Cell) : new Vector3(line * Cell, 0f, (segment + t) * Cell);
        }
    }
}

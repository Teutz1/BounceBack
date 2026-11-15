using System.Collections.Generic;
using UnityEngine;

namespace BounceRooms
{
    // A deliberately small, fixed map. No NavMesh package or runtime baking.
    public sealed class BRWorld
    {
        public const int Width = 18, Height = 15;
        public const float Cell = 2.5f;
        readonly bool[,] walk = new bool[Width, Height];
        static readonly Vector2Int[] Directions = {
            Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left
        };
        public Vector3 Reception { get { return Position(3, 2); } }
        public Vector3[] StampLocations { get { return new[] { Position(2, 11), Position(14, 11) }; } }
        public Vector3[] EnemyLocations { get { return new[] { Position(5, 10), Position(14, 3), Position(15, 7) }; } }

        public BRWorld()
        {
            Room(1, 1, 6, 5);       // Reception.
            Room(3, 6, 15, 7);      // Central corridor.
            Room(1, 9, 6, 12);      // First stamp.
            Room(3, 8, 4, 8);       // Two-cell door.
            Room(10, 9, 15, 12);    // Second stamp.
            Room(12, 8, 13, 8);
            Room(10, 1, 15, 4);     // Side office.
            Room(12, 5, 13, 5);
        }

        void Room(int left, int bottom, int right, int top)
        {
            for (int x = left; x <= right; x++)
                for (int y = bottom; y <= top; y++) walk[x, y] = true;
        }
        bool Open(int x, int y) { return x >= 0 && y >= 0 && x < Width && y < Height && walk[x, y]; }
        public Vector3 Position(int x, int z) { return new Vector3(x * Cell, 0, z * Cell); }
        Vector2Int Grid(Vector3 p)
        {
            return new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(p.x / Cell), 0, Width - 1),
                Mathf.Clamp(Mathf.RoundToInt(p.z / Cell), 0, Height - 1));
        }

        public List<Vector3> Path(Vector3 from, Vector3 to)
        {
            Vector2Int start = Grid(from), end = Grid(to);
            var result = new List<Vector3>();
            if (!Open(start.x, start.y) || !Open(end.x, end.y)) return result;
            var queue = new Queue<Vector2Int>();
            var previous = new Dictionary<Vector2Int, Vector2Int>();
            queue.Enqueue(start); previous[start] = start;
            while (queue.Count > 0)
            {
                Vector2Int here = queue.Dequeue();
                if (here == end) break;
                foreach (Vector2Int direction in Directions)
                {
                    Vector2Int next = here + direction;
                    if (!Open(next.x, next.y) || previous.ContainsKey(next)) continue;
                    previous[next] = here; queue.Enqueue(next);
                }
            }
            if (!previous.ContainsKey(end)) return result;
            Vector2Int cursor = end;
            while (cursor != start)
            {
                result.Add(Position(cursor.x, cursor.y)); cursor = previous[cursor];
            }
            result.Reverse();
            if (result.Count == 0) result.Add(new Vector3(to.x, 0, to.z));
            return result;
        }

        public void Build(BRGame game)
        {
            Material wall = game.MakeMaterial(new Color(0.57f, 0.53f, 0.25f));
            Material floor = game.MakeMaterial(new Color(0.22f, 0.20f, 0.12f));
            Material ceiling = game.MakeMaterial(new Color(0.31f, 0.30f, 0.20f));
            Material fluorescent = game.MakeMaterial(new Color(0.85f, 0.9f, 0.64f), true);
            for (int x = 0; x < Width; x++)
            {
                for (int z = 0; z < Height; z++)
                {
                    Vector3 p = Position(x, z);
                    if (!walk[x, z])
                    {
                        // Only create solid cells bordering a playable cell.
                        bool edge = false;
                        foreach (Vector2Int d in Directions) edge |= Open(x + d.x, z + d.y);
                        if (edge) game.Box("Wall", p + Vector3.up * 2.3f, new Vector3(Cell, 4.6f, Cell), wall, 8);
                        continue;
                    }
                    game.Box("Carpet", p - Vector3.up * 0.12f, new Vector3(Cell, 0.24f, Cell), floor, 8);
                    game.Box("Ceiling", p + Vector3.up * 4.7f, new Vector3(Cell, 0.2f, Cell), ceiling, 8);
                    if (x % 3 == 0 && z % 3 == 1)
                        game.Box("Neon", p + Vector3.up * 4.55f, new Vector3(0.3f, 0.06f, 1.7f), fluorescent);
                }
            }
            game.Sign("GHISEUL 404\nREVENITI MAINE", Position(3, 1) + Vector3.up * 2.8f, 0.1f);
            game.Sign("BIROU PIZZA\nDOSARE CU EXTRA SOS", Position(2, 9) + Vector3.up * 2.9f, 0.065f);
            game.Sign("NU SARITI PESTE PROCEDURA", Position(12, 9) + Vector3.up * 2.9f, 0.055f);
            game.Sign("IESIREA SE ACTIVEAZA\nCU DOUA STAMPILE", Position(4, 4) + Vector3.up * 2.6f, 0.065f);
            Material desk = game.MakeMaterial(new Color(0.22f, 0.1f, 0.04f));
            game.Box("Reception desk", Position(3, 2) + Vector3.up * 0.5f, new Vector3(3.8f, 1, 0.7f), desk, 8);
            var clerk = GameObject.CreatePrimitive(PrimitiveType.Quad);
            clerk.name = "XSlayder - placeholder until photo is supplied";
            Object.Destroy(clerk.GetComponent<Collider>());
            clerk.transform.position = Position(3, 1) + Vector3.up * 1.3f;
            clerk.transform.rotation = Quaternion.Euler(0, 180, 0);
            clerk.transform.localScale = new Vector3(1.2f, 1.9f, 1);
            clerk.GetComponent<Renderer>().sharedMaterial = game.PictureMaterial(
                Resources.Load<Texture2D>("BounceRooms/Textures/XSlayder"), new Color(0.25f, 0.65f, 0.75f));
            game.Sign("XSlayder\n[imagine de adaugat]", Position(3, 1) + Vector3.up * 2.5f, 0.055f);
        }
    }
}

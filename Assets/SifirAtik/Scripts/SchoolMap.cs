using System;
using System.Collections.Generic;
using UnityEngine;

namespace SifirAtik
{
    [Serializable] public class Seat { public Vector3 pos, via1, via2; public float yaw; }

    [Serializable]
    public class Zone
    {
        public string name; public ZoneKind kind; public int floor; // -1 = açık hava
        public float x0, x1, z0, z1;
        public List<Seat> seats = new();
        public float Y => Mathf.Max(0, floor) * SchoolMap.FloorH;
        public bool Outdoor => floor < 0;
        public Vector3 Center => new((x0 + x1) / 2, Y, (z0 + z1) / 2);
        public bool Contains(Vector3 p, float m = 0) => p.x > x0 + m && p.x < x1 - m && p.z > z0 + m && p.z < z1 - m;
        public Vector3 Clamp(Vector3 p, float m = .5f) => new(Mathf.Clamp(p.x, x0 + m, x1 - m), Y, Mathf.Clamp(p.z, z0 + m, z1 - m));
        public Vector3 RandomPoint(float m = 1f) => new(UnityEngine.Random.Range(x0 + m, x1 - m), Y, UnityEngine.Random.Range(z0 + m, z1 - m));
    }

    [Serializable]
    public class Portal
    {
        public int a, b; public Vector3 p, q; public bool stairs; public Vector3[] way;
        public Vector3 Mid => (p + q) * .5f;
    }

    public struct PathPoint { public Vector3 p; public int zone; }

    /// <summary>Okulun bölgeleri ve aralarındaki geçişler. Yol bulma bölge grafı üzerinde çalışır (NavMesh gerekmez).</summary>
    public class SchoolMap : MonoBehaviour
    {
        public const float FloorH = 3.6f;
        public List<Zone> zones = new();
        public List<Portal> portals = new();
        public GameObject[] interior = new GameObject[3], facade = new GameObject[3], slab = new GameObject[3];
        public Vector3 dropSpot, stageSpot;
        public Vector3[] sortSpots, chargeSpots, stockSpots, truckPath;

        public int View { get; private set; } = 0; // -1 dış görünüm, 0..2 kat kesiti
        public event Action ViewChanged;

        readonly Dictionary<int, List<int>> cache = new();
        List<int>[] byZone;

        void Awake() => Index();
        void Index()
        {
            byZone = new List<int>[zones.Count];
            for (int i = 0; i < zones.Count; i++) byZone[i] = new List<int>();
            for (int i = 0; i < portals.Count; i++) { byZone[portals[i].a].Add(i); byZone[portals[i].b].Add(i); }
        }

        public void SetView(int v)
        {
            View = v;
            for (int f = 0; f < 3; f++)
            {
                interior[f].SetActive(v == f);
                facade[f].SetActive(v == -1 || f < v);
                slab[f].SetActive(v == -1 || f <= v);
            }
            ViewChanged?.Invoke();
        }
        public bool Visible(int zone) => zones[zone].Outdoor || zones[zone].floor == View;

        public int Find(ZoneKind k) => zones.FindIndex(z => z.kind == k);
        public List<int> All(ZoneKind k)
        {
            var l = new List<int>();
            for (int i = 0; i < zones.Count; i++) if (zones[i].kind == k) l.Add(i);
            return l;
        }
        public int ZoneAt(Vector3 p, int floor, float margin = 0)
        {
            for (int i = 0; i < zones.Count; i++) if (zones[i].floor == floor && zones[i].Contains(p, margin)) return i;
            if (floor <= 0) for (int i = 0; i < zones.Count; i++) if (zones[i].Outdoor && zones[i].Contains(p, margin)) return i;
            return -1;
        }

        List<int> Route(int from, int to)
        {
            int key = from * 1000 + to;
            if (cache.TryGetValue(key, out var r)) return r;
            if (byZone == null) Index();
            int N = portals.Count;
            var dist = new float[N]; var prev = new int[N]; var side = new int[N]; var done = new bool[N];
            for (int i = 0; i < N; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
            foreach (int p in byZone[from]) { dist[p] = Vector3.Distance(zones[from].Center, portals[p].Mid); side[p] = portals[p].a == from ? portals[p].b : portals[p].a; }
            int last = -1;
            while (true)
            {
                int best = -1;
                for (int i = 0; i < N; i++) if (!done[i] && dist[i] < float.MaxValue && (best < 0 || dist[i] < dist[best])) best = i;
                if (best < 0) break;
                done[best] = true;
                if (side[best] == to) { last = best; break; }
                foreach (int p in byZone[side[best]])
                {
                    if (done[p]) continue;
                    float d = dist[best] + Vector3.Distance(portals[best].Mid, portals[p].Mid) + (portals[p].stairs ? 14 : 0);
                    if (d < dist[p]) { dist[p] = d; prev[p] = best; side[p] = portals[p].a == side[best] ? portals[p].b : portals[p].a; }
                }
            }
            r = new List<int>();
            for (int p = last; p >= 0; p = prev[p]) r.Insert(0, p);
            if (last < 0 && from != to) Debug.LogWarning($"Yol yok: {zones[from].name} -> {zones[to].name}");
            return cache[key] = r;
        }

        public void BuildPath(Vector3 start, int from, Vector3 dest, int to, List<PathPoint> path)
        {
            if (from == to) { path.Add(new PathPoint { p = dest, zone = to }); return; }
            var r = Route(from, to); var cur = start; int z = from;
            for (int i = 0; i < r.Count; i++)
            {
                var o = portals[r[i]]; int nz = o.a == z ? o.b : o.a;
                if (o.stairs)
                {
                    float j = UnityEngine.Random.Range(-.45f, .45f);
                    for (int k = 0; k < o.way.Length; k++)
                    {
                        var w = o.way[o.a == z ? k : o.way.Length - 1 - k]; w.x += j;
                        path.Add(new PathPoint { p = w, zone = k * 2 < o.way.Length ? z : nz }); cur = w;
                    }
                }
                else
                {
                    var next = i + 1 < r.Count ? portals[r[i + 1]].Mid : dest;
                    var d = o.q - o.p; bool alongX = Mathf.Abs(d.x) > Mathf.Abs(d.z);
                    // geçiş çizgisini düz hat üzerinde kes, sonra kapı aralığına sıkıştır
                    float len = d.magnitude, t;
                    float c0 = alongX ? cur.z : cur.x, c1 = alongX ? next.z : next.x, line = alongX ? o.p.z : o.p.x;
                    float s = Mathf.Abs(c1 - c0) < .01f ? .5f : Mathf.Clamp01((line - c0) / (c1 - c0));
                    var hit = Vector3.Lerp(cur, next, s);
                    t = alongX ? (hit.x - o.p.x) / d.x : (hit.z - o.p.z) / d.z;
                    float pad = Mathf.Min(.4f, .3f / len);
                    var w = o.p + d * Mathf.Clamp(t + UnityEngine.Random.Range(-.6f, .6f) / len, pad, 1 - pad);
                    path.Add(new PathPoint { p = w, zone = z }); cur = w;
                }
                z = nz;
            }
            path.Add(new PathPoint { p = dest, zone = to });
        }
    }
}

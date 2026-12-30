using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SifirAtik
{
    public enum MapMode { Normal, Atik, Koku, Kapsama, Kulup, Robot }

    /// <summary>Zeminin üstüne yarı saydam renk serer: atık, koku, istasyon kapsaması, moral ve robot rotaları.</summary>
    public class MapOverlay : MonoBehaviour
    {
        public static MapOverlay I; public static readonly string[] Name = { "Normal", "Atık yoğunluğu", "Koku", "İstasyon kapsaması", "Kulüp ve moral", "Robot ve rota" };
        /// <summary>Göstergenin iki ucu ve renkleri.</summary>
        public static readonly (string a, string b)[] Ends = { ("", ""), ("temiz", "çok çöp"), ("temiz", "ağır koku"), ("uzak", "kapsanıyor"), ("sakin", "hareketli"), ("robotlar", "görevliler") };
        public static readonly (Color a, Color b)[] Tone = { (Color.clear, Color.clear), (Hex("F2D15C", .10f), Hex("D9452F", .85f)), (Hex("B8D48A", .10f), Hex("7A3E9D", .80f)), (Hex("C9503C", .42f), Hex("3BA55D", .55f)), (Hex("9FB4C4", .15f), Hex("2F78C4", .70f)), (Hex("19A7A0", .9f), Hex("F08A24", .9f)) };
        static Color Hex(string h, float a) { var c = Data.Hex(h); c.a = a; return c; }
        const float Cell = 3; const int GX = 64, GZ = 54; struct Quad { public Vector3 a, b, c, d; public int zone; }
        public MapMode Mode { get; private set; } readonly List<Quad> cells = new(); readonly float[] field = new float[GX * GZ]; readonly List<Vector3> v = new(); readonly List<Color> col = new(); readonly List<int> tri = new(); Mesh mesh; GameObject go; float wait; int view = -9;

        void Awake() => I = this;
        void Start()
        {
            var sh = Resources.Load<Shader>("Katman"); if (!sh) { enabled = false; return; }
            mesh = new Mesh { name = "Harita katmanı", indexFormat = IndexFormat.UInt32 }; mesh.MarkDynamic(); go = new GameObject("Harita katmanı"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = new Material(sh); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; go.SetActive(false);
        }
        void OnDestroy() { if (mesh) Destroy(mesh); }
        public void Set(MapMode m) { Mode = m; wait = 0; view = -9; if (go) go.SetActive(m != MapMode.Normal); }
        void LateUpdate()
        {
            if (Mode == MapMode.Normal || !go) return; if (view != Game.I.map.View) { Cells(); wait = 0; } if ((wait -= Time.unscaledDeltaTime) > 0) return; wait = Mode == MapMode.Robot ? .1f : .6f; Build();
        }
        void Cells()
        {
            var map = Game.I.map; view = map.View; cells.Clear();
            for (int i = 0; i < map.zones.Count; i++)
            {
                var z = map.zones[i]; if (!z.Outdoor && z.floor != view) continue; float y = z.Y + (z.Outdoor ? .09f : .13f); int nx = Mathf.Max(1, Mathf.CeilToInt((z.x1 - z.x0) / Cell)), nz = Mathf.Max(1, Mathf.CeilToInt((z.z1 - z.z0) / Cell)); float dx = (z.x1 - z.x0) / nx, dz = (z.z1 - z.z0) / nz;
                for (int a = 0; a < nx; a++) for (int b = 0; b < nz; b++) { float x0 = z.x0 + a * dx, z0 = z.z0 + b * dz; cells.Add(new Quad { zone = i, a = new Vector3(x0, y, z0), b = new Vector3(x0, y, z0 + dz), c = new Vector3(x0 + dx, y, z0 + dz), d = new Vector3(x0 + dx, y, z0) }); }
            }
        }
        static int At(Vector3 p, out float fx, out float fz) { float x = Mathf.Clamp((p.x + 96) / Cell, 0, GX - 2), z = Mathf.Clamp((p.z + 78) / Cell, 0, GZ - 2); int ix = (int)x, iz = (int)z; fx = x - ix; fz = z - iz; return iz * GX + ix; }
        void Density()
        {
            Array.Clear(field, 0, field.Length); var g = Game.I; foreach (var l in g.litter) if (g.map.Visible(l.zone)) Splat(l.pos, .55f); foreach (var b in g.bins) if (g.map.Visible(b.zone) && b.Fill > .5f) Splat(b.transform.position, b.Fill * .9f);
        }
        void Splat(Vector3 p, float k) { int i = At(p, out float fx, out float fz); field[i] += k * (1 - fx) * (1 - fz); field[i + 1] += k * fx * (1 - fz); field[i + GX] += k * (1 - fx) * fz; field[i + GX + 1] += k * fx * fz; }
        float Sample(Vector3 p) { int i = At(p, out float fx, out float fz); return Mathf.Lerp(Mathf.Lerp(field[i], field[i + 1], fx), Mathf.Lerp(field[i + GX], field[i + GX + 1], fx), fz); }
        float Cover(Vector3 p, int zone)
        {
            var g = Game.I; float best = 1e9f, reach = 24 * (g.Has(Tech.Istasyon) ? 1.5f : 1); int f = Mathf.Max(0, g.map.zones[zone].floor); foreach (var b in g.bins) if (b.kind == BinKind.GeriDonusum && Mathf.Max(0, g.map.zones[b.zone].floor) == f) best = Mathf.Min(best, (b.transform.position - p).sqrMagnitude); return 1 - Mathf.Clamp01((Mathf.Sqrt(best) - reach * .5f) / (reach * .5f));
        }
        void Build()
        {
            var g = Game.I; v.Clear(); col.Clear(); tri.Clear(); if (Mode == MapMode.Atik) Density(); var tone = Tone[(int)Mode]; float calm = Mathf.Clamp01(g.moral / 100);
            if (Mode != MapMode.Robot) foreach (var q in cells)
                {
                    int i = v.Count; v.Add(q.a); v.Add(q.b); v.Add(q.c); v.Add(q.d); tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
                    for (int k = 0; k < 4; k++) { var p = v[i + k]; float t = Mode switch { MapMode.Atik => Sample(p), MapMode.Koku => g.odor.Get(q.zone) / 70, MapMode.Kapsama => Cover(p, q.zone), _ => ClubHeat(q.zone, calm) }; col.Add(Color.Lerp(tone.a, tone.b, Mathf.Clamp01(t))); }
                }
            else foreach (var c in g.collectors) if (c.gameObject.activeSelf) Route(c, c.robot ? c.state == Collector.S.Arizali ? new Color(.85f, .2f, .15f, .95f) : tone.a : tone.b);
            mesh.Clear(); mesh.SetVertices(v); mesh.SetColors(col); mesh.SetTriangles(tri, 0); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 400);
        }
        static float ClubHeat(int zone, float calm)
        {
            float t = calm * .35f; foreach (var c in Game.I.clubs.clubs) { var d = ClubSystem.Def(c); if (!c.passive && Game.I.map.zones[zone].name == d.zoneName) t = Mathf.Max(t, .3f + c.active / 140); } return t;
        }
        void Route(Collector c, Color k)
        {
            var map = Game.I.map; var from = c.transform.position; int z = c.zone; if (map.Visible(z)) Dot(from, 1.1f, k);
            for (int i = 0; i < c.PathLeft; i++) { var p = c.PathAt(i); if (map.Visible(z) && map.Visible(p.zone)) Line(from, p.p, .16f, k); from = p.p; z = p.zone; } if (c.PathLeft > 0 && map.Visible(z)) Dot(from, .55f, k);
        }
        void Line(Vector3 a, Vector3 b, float w, Color k)
        {
            var d = b - a; if (d.sqrMagnitude < .01f) return; var n = Vector3.Cross(Vector3.up, d.normalized) * w; var up = Vector3.up * .22f; int i = v.Count; v.Add(a - n + up); v.Add(b - n + up); v.Add(b + n + up); v.Add(a + n + up); for (int j = 0; j < 4; j++) col.Add(k); tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
        }
        void Dot(Vector3 p, float r, Color k)
        {
            int i = v.Count; p.y += .24f; v.Add(p); col.Add(k); for (int j = 0; j <= 14; j++) { float a = j * Mathf.PI / 7; v.Add(p + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); var o = k; o.a *= .35f; col.Add(o); if (j > 0) { tri.Add(i); tri.Add(i + j + 1); tri.Add(i + j); } }
        }
    }
}

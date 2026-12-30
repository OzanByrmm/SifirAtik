using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace SifirAtik
{
    /// <summary>Arayüz için kenarı yumuşatılmış vektör çizim: her ölçekte net, dosya gerektirmez.</summary>
    public static class Vec
    {
        static void Add(VertexHelper vh, Vector2 p, Color c) => vh.AddVert(p, c, Vector2.zero);
        static Color Clear(Color c) { c.a = 0; return c; }
        static Vector2 Dir(float deg) => new(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

        /// <summary>Kalınlığı ve rengi boyunca değişebilen şerit. half(t) yarı kalınlıktır.</summary>
        public static void Strip(VertexHelper vh, IList<Vector2> p, Func<float, float> half, Color a, Color b, float soft = 1.2f)
        {
            int n = p.Count, s = vh.currentVertCount; if (n < 2) return;
            for (int i = 0; i < n; i++)
            {
                var d = (p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)]).normalized; var nn = new Vector2(-d.y, d.x); float t = (float)i / (n - 1), h = half(t); var c = Color.Lerp(a, b, t);
                Add(vh, p[i] + nn * (h + soft), Clear(c)); Add(vh, p[i] + nn * h, c); Add(vh, p[i] - nn * h, c); Add(vh, p[i] - nn * (h + soft), Clear(c));
                if (i == 0) continue; int k = s + i * 4;
                for (int j = 0; j < 3; j++) { vh.AddTriangle(k - 4 + j, k + j, k + j + 1); vh.AddTriangle(k - 4 + j, k + j + 1, k - 3 + j); }
            }
        }
        public static void Disc(VertexHelper vh, Vector2 c, float r, Color col, float soft = 1.2f, int seg = 0)
        {
            if (seg == 0) seg = Mathf.Clamp((int)(r * 1.6f), 12, 64); int s = vh.currentVertCount; Add(vh, c, col);
            for (int i = 0; i <= seg; i++) { var d = Dir(i * 360f / seg); Add(vh, c + d * r, col); Add(vh, c + d * (r + soft), Clear(col)); }
            for (int i = 0; i < seg; i++) { int k = s + 1 + i * 2; vh.AddTriangle(s, k, k + 2); vh.AddTriangle(k, k + 1, k + 3); vh.AddTriangle(k, k + 3, k + 2); }
        }
        public static void Arc(VertexHelper vh, Vector2 c, float r, float width, float a0, float a1, Color col)
        {
            int n = Mathf.Clamp((int)(Mathf.Abs(a1 - a0) / 8) + 2, 3, 64); var p = new Vector2[n]; for (int i = 0; i < n; i++) p[i] = c + Dir(Mathf.Lerp(a0, a1, i / (n - 1f))) * r;
            Strip(vh, p, _ => width / 2, col, col);
        }
        public static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color c) => Strip(vh, new[] { a, b }, _ => width / 2, c, c);
        static void Poly(VertexHelper vh, List<Vector2> p, Color c)
        {
            int s = vh.currentVertCount; foreach (var x in p) Add(vh, x, c); for (int i = 1; i + 1 < p.Count; i++) vh.AddTriangle(s, s + i, s + i + 1);
            for (int i = 0; i < p.Count; i++) Line(vh, p[i], p[(i + 1) % p.Count], .6f, c);
        }
        public static List<Vector2> Curve(Vector2 a, Vector2 c1, Vector2 c2, Vector2 b, int n = 26)
        {
            var l = new List<Vector2>(n); for (int i = 0; i < n; i++) { float t = i / (n - 1f), u = 1 - t; l.Add(u * u * u * a + 3 * u * u * t * c1 + 3 * u * t * t * c2 + t * t * t * b); } return l;
        }
        /// <summary>Research.cs içindeki küçük çizim dilini okur (24 birimlik alan).</summary>
        public static void Icon(VertexHelper vh, string s, Vector2 o, float k, Color c)
        {
            foreach (var cmd in s.Split(';'))
            {
                var w = cmd.Split(' '); var f = new float[w.Length - 1]; for (int i = 0; i < f.Length; i++) f[i] = float.Parse(w[i + 1], CultureInfo.InvariantCulture);
                Vector2 P(int i) => o + new Vector2(f[i], f[i + 1]) * k;
                switch (w[0])
                {
                    case "c": Disc(vh, P(0), f[2] * k, c, .9f, 18); break;
                    case "o": Arc(vh, P(0), f[2] * k, 1.7f * k, 0, 360, c); break;
                    case "a": Arc(vh, P(0), f[2] * k, 1.7f * k, f[3], f[4], c); break;
                    case "l": for (int i = 0; i + 3 < f.Length; i += 2) { Line(vh, P(i), P(i + 2), 1.7f * k, c); Disc(vh, P(i), .85f * k, c, .8f, 10); } Disc(vh, P(f.Length - 2), .85f * k, c, .8f, 10); break;
                    case "p": var l = new List<Vector2>(); for (int i = 0; i < f.Length; i += 2) l.Add(P(i)); Poly(vh, l, c); break;
                }
            }
        }
    }

    /// <summary>Soldan sağa teknoloji haritası: dal şeritleri, bağlantı çizgileri ve birbirini kapatan seçimler.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class TreeGraphic : MaskableGraphic
    {
        public static readonly Vector2 Size = new(1724, 1032), Root = new(64, 516); public const float RootR = 44, NodeR = 34;
        /// <summary>Çizginin düğümden çıktığı yer: yazının sağ kenarı.</summary>
        public readonly float[] outX = new float[Tech.All.Length];
        public static float LaneY(int branch) => 946 - branch * 172;
        /// <summary>Düğüm konumu: alttaki "Okulun Odağı" şeridi için bütün ağaç bir şerit yukarı kayar.</summary>
        public static Vector2 At(int t) => Tech.All[t].pos + new Vector2(0, 172);
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (!Game.I) return; var g = Game.I;
            for (int b = 0; b < 6; b++) { var c = Color.Lerp(Tech.BranchColor[b], Data.Hex("F4EFE1"), .945f); Vec.Strip(vh, new[] { new Vector2(160, LaneY(b)), new Vector2(1718, LaneY(b)) }, _ => 80, c, c); }
            // Önce kilitli, sonra açık çizgiler: renkli yol hep üstte kalır
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Tech.All.Length; i++)
                {
                    var n = Tech.All[i]; if (n.all.Length + n.any.Length == 0) { Link(vh, Root + new Vector2(RootR, 0), i, true, pass); continue; }
                    foreach (int p in n.all) Link(vh, new Vector2(outX[p], At(p).y), i, g.Has(p), pass); foreach (int p in n.any) Link(vh, new Vector2(outX[p], At(p).y), i, g.Has(p), pass);
                }
            for (int i = 0; i < Tech.All.Length; i++) if (Tech.All[i].excl > i)
                {
                    var a = At(i); var b = At(Tech.All[i].excl); float top = Mathf.Max(a.y, b.y) - NodeR - 3, bot = Mathf.Min(a.y, b.y) + NodeR + 3; var c = Data.Hex("CC4437");
                    if (g.State(i) == TechState.Kapandi || g.State(Tech.All[i].excl) == TechState.Kapandi) c = Color.Lerp(c, Data.Hex("F4EFE1"), .6f);
                    for (float y = top; y > bot; y -= 8) Vec.Line(vh, new Vector2(a.x, y), new Vector2(a.x, Mathf.Max(bot, y - 4.5f)), 3.5f, c);
                }
        }
        static void Link(VertexHelper vh, Vector2 a, int to, bool srcDone, int pass)
        {
            var st = Game.I.State(to); bool done = st == TechState.Tamam && srcDone, open = srcDone && st is TechState.Acik or TechState.Suruyor or TechState.Sirada; if ((done || open ? 1 : 0) != pass) return;
            var b = At(to) - new Vector2(NodeR, 0); float h = Mathf.Max(14, (b.x - a.x) * .5f); var col = Tech.BranchColor[Tech.All[to].branch]; var c = done ? col : open ? Color.Lerp(col, Color.white, .45f) : Data.Hex("C9C2B2");
            float w = done ? 3 : 2; Vec.Strip(vh, Vec.Curve(a, a + new Vector2(h, 0), b - new Vector2(h, 0), b, 30), _ => w, c, c);
        }
    }

    /// <summary>Tek bir araştırma düğmesi: durumunu renk, halka ve ikonla birlikte anlatır.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class NodeGraphic : MaskableGraphic
    {
        public int id; public bool sel, small, hint; public float progress; TechState st; public TechState State { get => st; set { if (st != value) { st = value; SetVerticesDirty(); } } }
        public void Set(bool selected, float p, bool tip) { p = Mathf.Round(p * 100) / 100; if (sel == selected && progress == p && hint == tip) return; sel = selected; progress = p; hint = tip; SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var n = Tech.All[id]; var c = Tech.BranchColor[n.branch]; float R = small ? 30 : 33; var grey = Data.Hex("8C8778"); var paper = Data.Hex("FFFDF6"); var o = rectTransform.rect.center;
            if (sel) Vec.Disc(vh, o, R + 7, Data.Hex("1C2B25")); Vec.Disc(vh, o + new Vector2(0, -3), R + 1, new Color(.1f, .08f, .03f, .28f), 4);
            switch (st)
            {
                case TechState.Tamam: Vec.Disc(vh, o, R + 2, Color.white); Vec.Disc(vh, o, R - 1, c); Vec.Icon(vh, n.icon, o, 1.62f, Color.white); break;
                case TechState.Acik: Vec.Disc(vh, o, R + 2, c); Vec.Disc(vh, o, R - 3, paper); Vec.Icon(vh, n.icon, o, 1.55f, c); break;
                case TechState.Suruyor: Vec.Disc(vh, o, R + 2, Color.Lerp(c, Color.white, .65f)); if (progress > .01f) Vec.Arc(vh, o, R - .5f, 5.5f, 90, 90 - 360 * progress, c); Vec.Disc(vh, o, R - 4, paper); Vec.Icon(vh, n.icon, o, 1.5f, c); break;
                case TechState.Sirada: Vec.Disc(vh, o, R + 2, Color.Lerp(c, Color.white, .35f)); Vec.Disc(vh, o, R - 1, Color.Lerp(c, Color.white, .82f)); Vec.Icon(vh, n.icon, o, 1.5f, c); break;
                default: Vec.Disc(vh, o, R, Data.Hex("DAD3C3")); Vec.Disc(vh, o, R - 2, Data.Hex("ECE7DA")); Vec.Icon(vh, n.icon, o, 1.5f, grey); if (st == TechState.Kapandi) Vec.Line(vh, o + new Vector2(-23, -23), o + new Vector2(23, 23), 4.5f, Data.Hex("CC4437")); break;
            }
            if (hint && st is not (TechState.Tamam or TechState.Kapandi)) { Vec.Disc(vh, o + new Vector2(25, 25), 10, Color.white); Vec.Disc(vh, o + new Vector2(25, 25), 8, Data.Hex("F2B632")); } // ipucu bulundu
        }
        public override bool Raycast(Vector2 sp, Camera cam) => base.Raycast(sp, cam) && RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, sp, cam, out var l) && (l - rectTransform.rect.center).sqrMagnitude < 40 * 40;
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public class RootGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh) { vh.Clear(); var o = rectTransform.rect.center; Vec.Disc(vh, o, TreeGraphic.RootR, Data.Hex("123528")); Vec.Arc(vh, o, TreeGraphic.RootR - 6, 2, 0, 360, Data.Hex("A6E04B")); }
    }

    public class Hover : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public Action<bool> On; bool on; void OnDisable() { on = false; transform.localScale = Vector3.one; }
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) { on = true; On?.Invoke(true); }
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { on = false; On?.Invoke(false); }
        void Update() => transform.localScale = Vector3.one * Mathf.MoveTowards(transform.localScale.x, on ? 1.1f : 1, Time.unscaledDeltaTime * 1.2f);
    }
}

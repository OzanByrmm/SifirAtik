using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SifirAtik
{
    /// <summary>Açılır liste: görevlinin bölgesi ve işi. Fare bir yerin üstündeyken o yer haritada çerçeveyle gösterilir.</summary>
    public partial class UI
    {
        class Choice { public string text, note; public bool on, can = true; public Action pick; public Action<bool> hover; }
        RectTransform drop; GameObject outline; int dropView = -9;

        RectTransform Picker(RectTransform p, Func<string> f, Action<RectTransform> openList)
        {
            RectTransform r = null; r = (RectTransform)Btn(p, "", Data.Hex("DCE9D3"), Ink, () => openList(r), 16).transform; var t = r.GetComponentInChildren<Text>(); t.alignment = TextAnchor.MiddleLeft; Fill(t.rectTransform, 12, 0, 28); Bind(() => t.text = f());
            var a = New("Ok", r); At(a, new Vector2(1, .5f), new Vector2(-10, 0), new Vector2(14, 10)); a.gameObject.AddComponent<ArrowGraphic>().raycastTarget = false; a.GetComponent<ArrowGraphic>().color = Soft; return r;
        }
        void Drop(RectTransform from, float w, string title, List<Choice> list)
        {
            CloseDrop(); drop = Fill(Box(root, new Color(0, 0, 0, .004f), "Liste perdesi"), -30, -30, -30, -30); drop.gameObject.AddComponent<Button>().onClick.AddListener(CloseDrop); dropView = Game.I.map.View;
            const float rowH = 37; float h = 46 + list.Count * rowH; var c = new Vector3[4]; from.GetWorldCorners(c); Vector2 lo = root.InverseTransformPoint(c[0]); var rr = root.rect;
            var box = Box(drop, Dark, "Liste"); box.anchorMin = box.anchorMax = Vector2.one * .5f; box.pivot = new Vector2(0, 1); box.sizeDelta = new Vector2(w, h);
            box.anchoredPosition = new Vector2(Mathf.Clamp(lo.x, rr.xMin + 12, rr.xMax - w - 12), Mathf.Clamp(lo.y - 5, rr.yMin + h + 12, rr.yMax - 12)); var tt = Txt(box, title, 16, new Color(1, 1, 1, .65f), TextAnchor.UpperLeft); Fill(tt.rectTransform, 18, 0, 10, 10);
            for (int i = 0; i < list.Count; i++)
            {
                var o = list[i]; var b = Btn(box, o.text, o.on ? Lime : Mid, o.on ? Dark : Color.white, () => { CloseDrop(); o.pick(); refresh = 0; }, 18); b.interactable = o.can; var r = At((RectTransform)b.transform, new Vector2(.5f, 1), new Vector2(0, -38 - i * rowH), new Vector2(w - 16, rowH - 3));
                var t = r.GetComponentInChildren<Text>(); t.alignment = TextAnchor.MiddleLeft; Fill(t.rectTransform, 12); Fill(Txt(r, o.note, 15, o.on ? Dark : new Color(1, 1, 1, .72f), TextAnchor.MiddleRight).rectTransform, 0, 0, 12); if (o.hover != null) r.gameObject.AddComponent<RowHover>().On = o.hover;
            }
        }
        void CloseDrop() { Outline(null); if (drop) { Destroy(drop.gameObject); if (Game.I.map.View != dropView) Game.I.map.SetView(dropView); } drop = null; }

        void AreaDrop(RectTransform from, Collector c)
        {
            var g = Game.I; var l = new List<Choice>();
            foreach (var a in Data.AreaOrder)
            {
                int cop = 0, dolu = 0, kisi = 0; foreach (var x in g.litter) if (Data.InArea(a, g.map.zones[x.zone])) cop++; foreach (var b in g.bins) if (b.Fill >= .6f && Data.InArea(a, g.map.zones[b.zone])) dolu++; foreach (var w in g.collectors) if (w != c && !w.away && w.area == a) kisi++;
                string note = !c.CanWork(a) ? "Merdiven Paleti gerekli" : (cop > 0 ? cop + " çöp" : dolu > 0 ? "" : "temiz") + (dolu > 0 ? (cop > 0 ? ", " : "") + dolu + " dolu kutu" : "") + (kisi > 0 ? $"  |  {kisi} görevli" : "");
                l.Add(new Choice { text = Data.AreaName[(int)a], note = note, on = c.area == a, can = c.CanWork(a), pick = () => { c.Assign(a, c.duty); }, hover = on => Outline(on ? a : null) });
            }
            Drop(from, 400, $"{c.title} nerede çalışsın?", l);
        }
        void DutyDrop(RectTransform from, Collector c)
        {
            string[] note = { "çöp toplar, kutu boşaltır", "yalnızca yerdeki çöpler", "yalnızca kutular" }; var l = new List<Choice>(); bool arm = !c.robot || Game.I.Has(Tech.RobotKol);
            for (int i = 0; i < 3; i++) { var d = (Duty)i; bool can = arm || d != Duty.KutuBosaltma; l.Add(new Choice { text = Data.DutyName[i], note = can ? note[i] : "Robot Kol araştırması gerekli", on = c.duty == d, can = can, pick = () => c.Assign(c.area, d) }); }
            Drop(from, 400, $"{c.title} ne yapsın?", l);
        }
        /// <summary>Bölgenin kenarlarını yerde çizer. Bölge başka kattaysa liste kapanana kadar o kat gösterilir.</summary>
        void Outline(Area? area)
        {
            if (outline) Destroy(outline); outline = null; if (area == null) return; var a = area.Value; var m = Game.I.map; var z = m.zones.FindAll(x => Data.InArea(a, x));
            if (!z.Exists(x => x.Outdoor || x.floor == dropView)) m.SetView(Mathf.Max(0, z[0].floor)); else if (m.View != dropView) m.SetView(dropView);
            int v = m.View; outline = Art.Make($"cerceve{a}{v}", null, k =>
            {
                foreach (var o in z)
                {
                    if (!o.Outdoor && o.floor != v || o.kind == ZoneKind.Kaldirim) continue; float y = o.Y + (o.Outdoor ? .2f : 1.42f), t = .7f, cx = (o.x0 + o.x1) / 2, cz = (o.z0 + o.z1) / 2, w = o.x1 - o.x0, d = o.z1 - o.z0;
                    k.Box(cx, y, o.z0 + t / 2, w, .25f, t, Lime); k.Box(cx, y, o.z1 - t / 2, w, .25f, t, Lime); k.Box(o.x0 + t / 2, y, cz, t, .25f, d, Lime); k.Box(o.x1 - t / 2, y, cz, t, .25f, d, Lime);
                }
            });
        }
    }
    public class RowHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler { public Action<bool> On; public void OnPointerEnter(PointerEventData e) => On(true); public void OnPointerExit(PointerEventData e) => On(false); }
    [RequireComponent(typeof(CanvasRenderer))]
    public class ArrowGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh) { vh.Clear(); var r = rectTransform.rect; vh.AddVert(new Vector2(r.xMin, r.yMax), color, Vector2.zero); vh.AddVert(new Vector2(r.xMax, r.yMax), color, Vector2.zero); vh.AddVert(new Vector2(r.center.x, r.yMin), color, Vector2.zero); vh.AddTriangle(0, 1, 2); }
    }
}

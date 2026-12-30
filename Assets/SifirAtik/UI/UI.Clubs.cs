using System;
using SifirAtik.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace SifirAtik
{
    /// <summary>Okul panelindeki kulüpler bölümü: üstte bekleyen bütçe istekleri, altta kulüpler.</summary>
    public partial class UI
    {
        int schoolTab;
        void School()
        {
            int n = Game.I.clubs.Open; Tabs2(new[] { "Eğitim", n > 0 ? $"Kulüpler ({n})" : "Kulüpler" }, schoolTab, k => schoolTab = k); if (schoolTab == 0) Teaching(); else Clubs();
        }
        /// <summary>Panelin üstündeki bölüm düğmeleri.</summary>
        void Tabs2(string[] n, int now, Action<int> pick)
        {
            var top = Row(44, new Color(0, 0, 0, .06f)); float w = 444f / n.Length; for (int i = 0; i < n.Length; i++) { int k = i; bool on = now == i; var b = Btn(top, n[i], on ? Dark : Clear, on ? Color.white : Soft, () => { pick(k); content.anchoredPosition = Vector2.zero; Game.I.version++; }, 17); At((RectTransform)b.transform, new Vector2(0, .5f), new Vector2(4 + i * w, 0), new Vector2(w, 36)); }
        }
        void Clubs()
        {
            var g = Game.I; var cs = g.clubs; bool any = false;
            foreach (var x in cs.asks) if (x.state == Ask.Acik) { if (!any) { any = true; Head("Bütçe istekleri"); } Request(x); }
            Head("Kulüpler", "Halka canlılığı gösterir");
            foreach (var x in cs.clubs)
            {
                var c = x; var d = ClubSystem.Def(c); var wait = cs.asks.Find(r => r.club == c.id && r.Waiting); var r = Row(76); var dot = At(New("Simge", r), new Vector2(0, .5f), new Vector2(14, 0), new Vector2(48, 48)); var ring = dot.gameObject.AddComponent<ClubGraphic>(); ring.icon = d.icon; ring.tone = c.passive ? Soft : d.color; ring.raycastTarget = false; Bind(() => ring.Set(c.passive ? 0 : c.active / 100));
                Fill(Txt(r, d.title.Replace(" Kulübü", ""), 18, c.passive ? Soft : Ink, TextAnchor.UpperLeft).rectTransform, 74, 0, 100, 13); Fill(Txt(r, c.passive ? "Dağıldı" : wait != null ? $"{ClubSystem.Def(wait).title}: sonuç {Days(wait.result - g.day)}" : d.perkText, 15, wait != null ? Good : Soft, TextAnchor.LowerLeft).rectTransform, 74, 13, c.passive ? BtnW + 20 : 14);
                if (c.passive) { var b = Btn(r, Data.TL(ClubSystem.WakeCost), Good, Color.white, () => cs.Wake(c), 17); At((RectTransform)b.transform, new Vector2(1, .5f), new Vector2(-12, 0), new Vector2(BtnW, 42)); Bind(() => b.interactable = g.money >= ClubSystem.WakeCost); }
                else Fill(Txt(r, ClubSystem.RankName[cs.Rank(c)], 15, Soft, TextAnchor.UpperRight).rectTransform, 0, 0, 16, 15);
            }
        }
        static string Days(int n) => n <= 0 ? "bugün" : n == 1 ? "yarın" : n + " gün sonra";
        void Request(ClubSystem.Request q)
        {
            var g = Game.I; var cs = g.clubs; var o = ClubSystem.Def(q); var d = Catalog.Club(q.club); int left = q.due - g.day; var r = Row(150); var ic = Icon(r, d.icon, 28, d.color); At(ic.rectTransform, new Vector2(0, 1), new Vector2(18, -14), Vector2.one * 28);
            Fill(Txt(r, o.title, 18, Ink, TextAnchor.UpperLeft).rectTransform, 58, 0, 110, 10); Fill(Txt(r, d.title, 15, Soft, TextAnchor.UpperLeft).rectTransform, 58, 0, 14, 35); Fill(Txt(r, left <= 0 ? "Son gün" : $"{left} gün kaldı", 15, left <= 1 ? Red : Soft, TextAnchor.UpperRight).rectTransform, 0, 0, 16, 13);
            Fill(Txt(r, o.description, 15, Ink, TextAnchor.UpperLeft).rectTransform, 18, 0, 16, 62);
            void B(int i, float w, Func<string> s, Color c, Action a, Func<bool> can) { var b = Btn(r, "", c, i == 2 ? Red : Color.white, a, 16); At((RectTransform)b.transform, Vector2.zero, new Vector2(i == 0 ? 14 : i == 1 ? 186 : 346, 12), new Vector2(w, 42)); var t = b.GetComponentInChildren<Label>(); Bind(() => { t.text = s(); b.interactable = can(); }); }
            B(0, 166, () => $"{Data.TL(cs.Price(q, true))}  %{cs.Chance(q, true) * 100:0}", Good, () => cs.Support(q, true), () => g.money >= cs.Price(q, true)); B(1, 154, () => $"{Data.TL(cs.Price(q, false))}  %{cs.Chance(q, false) * 100:0}", Mid, () => cs.Support(q, false), () => g.money >= cs.Price(q, false)); B(2, 92, () => "Reddet", Clear, () => cs.Reject(q), () => true);
        }
    }

    /// <summary>Kulüp simgesi ve çevresinde canlılık halkası.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class ClubGraphic : MaskableGraphic
    {
        public string icon; public Color tone; float v = -1; public void Set(float x) { x = Mathf.Round(x * 50) / 50; if (x == v) return; v = x; SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var o = rectTransform.rect.center; Vec.Arc(vh, o, 21.5f, 3, 0, 360, new Color(0, 0, 0, .1f)); if (v > .02f) Vec.Arc(vh, o, 21.5f, 3, 90, 90 - 359.9f * Mathf.Clamp01(v), v < .3f ? Data.Hex("CC4437") : tone); if (!string.IsNullOrEmpty(icon)) Vec.Icon(vh, icon, o, 1, tone);
        }
    }
}

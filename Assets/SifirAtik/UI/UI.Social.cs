using UnityEngine;
using UnityEngine.UI;

namespace SifirAtik
{
    /// <summary>Sol altta harita katmanı ve paylaşım düğmeleri; paylaşıma tıklayınca kamera oraya gider.</summary>
    public partial class UI
    {
        RectTransform feedCard, legend; int feedSeen = -1; public bool FeedOpen => feedCard && feedCard.gameObject.activeSelf; Image mapBtn, feedBtn; IconGraphic mapIcon, feedIcon;
        const string IconLayer = "l 0 8 9 3 0 -2 -9 3 0 8;l -9 -2 0 -7 9 -2", IconTalk = "l -9 7 9 7 9 -4 -1 -4 -6 -9 -6 -4 -9 -4 -9 7;l -4.5 3.5 4.5 3.5;l -4.5 0 1.5 0";
        void BuildLeftTools()
        {
            var g = Game.I; var c = At(Box(root, Dark, "Araclar"), Vector2.zero, new Vector2(14, 218), new Vector2(62, 104)); Lift(c); RectTransform from = null;
            var a = Btn(c, "", Clear, Color.white, () => MapDrop(from)); mapBtn = a.GetComponent<Image>(); from = At((RectTransform)a.transform, new Vector2(.5f, 1), new Vector2(0, -8), new Vector2(46, 42)); mapIcon = Icon(a.transform, IconLayer, 24, Dim);
            var b = Btn(c, "", Clear, Color.white, ToggleFeed); feedBtn = b.GetComponent<Image>(); At((RectTransform)b.transform, new Vector2(.5f, 1), new Vector2(0, -54), new Vector2(46, 42)); feedIcon = Icon(b.transform, IconTalk, 23, Dim);
            var dot = At(Box(b.transform, Amber, "Yeni", false), Vector2.one, new Vector2(-3, -3), new Vector2(20, 18)); var dt = Txt(dot, "", 13, Dark, TextAnchor.MiddleCenter); Bind(() => { int n = g.social.Unread; dot.gameObject.SetActive(n > 0 && !FeedOpen); dt.text = n > 9 ? "9+" : n.ToString(); });
            legend = At(Box(root, Dark, "Gosterge", false), new Vector2(.5f, 0), new Vector2(0, 98), new Vector2(470, 44)); Lift(legend); legend.gameObject.SetActive(false);
            feedCard = At(Box(root, Cream, "Paylasimlar"), Vector2.zero, new Vector2(88, 14), new Vector2(360, 380)); Lift(feedCard); feedCard.gameObject.SetActive(false); Bind(() => { if (FeedOpen && feedSeen != g.social.Version) BuildFeed(); });
        }
        void MapDrop(RectTransform from)
        {
            if (drop) { CloseDrop(); return; } var l = new System.Collections.Generic.List<Choice>(); for (int i = 0; i < MapOverlay.Name.Length; i++) { var m = (MapMode)i; l.Add(new Choice { text = MapOverlay.Name[i], note = "", on = MapOverlay.I.Mode == m, pick = () => SetMap(m) }); } Drop(from, 250, "Harita (V)", l);
        }
        public void StepMap() => SetMap((MapMode)(((int)MapOverlay.I.Mode + 1) % MapOverlay.Name.Length));
        public void SetMap(MapMode m)
        {
            MapOverlay.I.Set(m); bool on = m != MapMode.Normal; mapBtn.color = on ? Lime : Clear; mapIcon.color = on ? Dark : Dim; legend.gameObject.SetActive(on); foreach (Transform t in legend) Destroy(t.gameObject); if (!on) return; int i = (int)m; var e = MapOverlay.Ends[i]; var tone = MapOverlay.Tone[i];
            Fill(Txt(legend, MapOverlay.Name[i], 17, Color.white).rectTransform, 18); Fill(Txt(legend, e.a, 14, Dim, TextAnchor.MiddleRight).rectTransform, 0, 0, 190); Fill(Txt(legend, e.b, 14, Dim).rectTransform, 384);
            var bar = At(New("Olcek", legend), new Vector2(1, .5f), new Vector2(-94, 0), new Vector2(88, 10)); var gg = bar.gameObject.AddComponent<BlendGraphic>(); gg.a = Full(tone.a); gg.b = Full(tone.b); gg.hard = m == MapMode.Robot; gg.raycastTarget = false; static Color Full(Color c) { c.a = 1; return c; }
        }
        void ToggleFeed() { bool on = !FeedOpen; if (on && drop) CloseDrop(); feedCard.gameObject.SetActive(on); feedBtn.color = on ? Lime : Clear; feedIcon.color = on ? Dark : Dim; if (on) BuildFeed(); PlaceInfo(); refresh = 0; }
        void PlaceInfo() => info.anchoredPosition = new Vector2(FeedOpen ? 460 : 88, 14);
        void BuildFeed()
        {
            var g = Game.I; feedSeen = g.social.Version; g.social.Unread = 0; for (int i = feedCard.childCount - 1; i >= 0; i--) { var o = feedCard.GetChild(i).gameObject; o.SetActive(false); Destroy(o); }
            Fill(Txt(feedCard, "Okulda konuşulanlar", 19, Ink, TextAnchor.UpperLeft).rectTransform, 20, 0, 50, 13); CloseX(feedCard, ToggleFeed); At((RectTransform)feedCard.GetChild(feedCard.childCount - 1), Vector2.one, new Vector2(-6, -5), new Vector2(40, 38)); float y = 48; var feed = g.social.feed;
            if (feed.Count == 0) { Fill(Txt(feedCard, "Henüz paylaşım yok.", 16, Soft, TextAnchor.UpperLeft).rectTransform, 20, 0, 20, 52); y = 86; }
            for (int i = 0; i < Mathf.Min(4, feed.Count); i++)
            {
                var p = feed[i]; var b = Btn(feedCard, "", Card, Ink, () => { if (p.zone >= 0) Camera.main.GetComponent<CameraRig>().LookAt(p.zone); }); var r = (RectTransform)b.transform; b.interactable = p.zone >= 0; var cb = b.colors; cb.disabledColor = Color.white; b.colors = cb;
                var t = Txt(r, p.text, 16, Ink, TextAnchor.UpperLeft); float h = t.Tall(308) + 40; Fill(t.rectTransform, 14, 0, 14, 29); Fill(Txt(r, p.who, 14, p.official ? Data.Hex("2F78C4") : Good, TextAnchor.UpperLeft).rectTransform, 14, 0, 110, 8); int ago = g.day - p.day; Fill(Txt(r, (ago == 0 ? Data.Clock(p.minute) : ago == 1 ? "dün" : ago + " gün önce") + (p.zone >= 0 ? "  >" : ""), 13, Soft, TextAnchor.UpperRight).rectTransform, 0, 0, 14, 9);
                At(r, new Vector2(.5f, 1), new Vector2(0, -y), new Vector2(336, h)); y += h + 7;
            }
            feedCard.sizeDelta = new Vector2(360, y + 6);
        }
    }
    /// <summary>Göstergedeki renk geçişi.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class BlendGraphic : MaskableGraphic
    {
        public Color a, b; public bool hard;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var r = rectTransform.rect; float m = r.center.x; void Q(float x0, float x1, Color c0, Color c1) { int i = vh.currentVertCount; vh.AddVert(new Vector2(x0, r.yMin), c0, Vector2.zero); vh.AddVert(new Vector2(x0, r.yMax), c0, Vector2.zero); vh.AddVert(new Vector2(x1, r.yMax), c1, Vector2.zero); vh.AddVert(new Vector2(x1, r.yMin), c1, Vector2.zero); vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3); }
            if (hard) { Q(r.xMin, m - 2, a, a); Q(m + 2, r.xMax, b, b); } else Q(r.xMin, r.xMax, a, b);
        }
    }
}

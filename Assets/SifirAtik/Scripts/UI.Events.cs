using UnityEngine;
using UnityEngine.UI;

namespace SifirAtik
{
    /// <summary>Olay penceresi ve sol üstte süren etkiler kartı.</summary>
    public partial class UI
    {
        void Portrait(RectTransform b, int look) { var r = new GameObject("Portre", typeof(RectTransform)).GetComponent<RectTransform>(); Parent(r, b); At(r, new Vector2(0, 1), new Vector2(36, -32), Vector2.one * 124); var f = r.gameObject.AddComponent<FaceGraphic>(); f.look = look; f.raycastTarget = false; }
        RectTransform EventWindow(SchoolEvent e, float h, string text)
        {
            var b = Modal(960, h, ""); Portrait(b, e.look);
            Fill(Txt(b, e.title, 34, Ink, TextAnchor.UpperLeft).rectTransform, 186, 0, 36, 28); Fill(Txt(b, $"{e.who}, {e.role}", 18, Data.Hex("2E7D4F"), TextAnchor.UpperLeft).rectTransform, 186, 0, 36, 76); Fill(Txt(b, text, 21, Ink, TextAnchor.UpperLeft).rectTransform, 186, 0, 40, 112); return b;
        }
        void ShowEvent(SchoolEvent e)
        {
            Interaction.I.Cancel(); int n = e.options.Count; float h = 292 + n * 92; var b = EventWindow(e, h, e.story); var g = Game.I;
            for (int i = 0; i < n; i++)
            {
                var o = e.options[i]; bool poor = o.cost > g.money; var x = Btn(b, "", Color.white, Ink, () => { var s = g.Choose(o); if (s != null) EventResult(e, o, s); }); x.interactable = o.can && !poor;
                var r = At((RectTransform)x.transform, new Vector2(.5f, 0), new Vector2(0, 30 + (n - 1 - i) * 92), new Vector2(888, 82)); float a = x.interactable ? 1 : .5f; Color Fade(Color c) { c.a = a; return c; }
                Fill(Txt(r, o.text, 22, Fade(Ink), TextAnchor.UpperLeft).rectTransform, 22, 0, 190, 12); Fill(Txt(r, o.effect, 17, Fade(Soft), TextAnchor.LowerLeft).rectTransform, 22, 14, 170);
                Fill(Txt(r, o.cost > 0 ? Data.TL(o.cost) + (poor ? "\nPara yetmiyor" : "") : "Ücretsiz", o.cost > 0 && !poor ? 22 : 18, poor ? Red : o.cost > 0 ? Ink : Data.Hex("2E7D4F"), TextAnchor.MiddleRight).rectTransform, 0, 0, 24);
            }
        }
        void EventResult(SchoolEvent e, EventOption o, string text)
        {
            var b = EventWindow(e, 350, text); Fill(Txt(b, "Kararın: " + o.text, 17, Soft, TextAnchor.LowerLeft).rectTransform, 40, 48, 300);
            At((RectTransform)Btn(b, "Devam", Data.Hex("2E7D4F"), Color.white, () => { CloseModal(); Game.I.blocked = false; }, 23).transform, new Vector2(1, 0), new Vector2(-36, 30), new Vector2(200, 58));
        }
        static string EffectText(Effect f)
        {
            string s = f.name + ":"; void P(float v, string n) { if (v != 1) s += $" {n} {(v > 1 ? "+" : "-")}%{Mathf.Abs(v - 1) * 100:0}"; } P(f.waste, "çöp"); P(f.price, "fiyat"); P(f.work, "araştırma");
            int d = f.last - Game.I.day + 1; return s + (d > 1 ? $" ({d} gün)" : " (bugün)");
        }
        void BuildEffects()
        {
            var card = At(Box(root, Cream, "Etkiler"), new Vector2(0, 1), new Vector2(14, -160), new Vector2(392, 40)); var t = Txt(card, "", 16, Soft); Fill(t.rectTransform, 20, 0, 12);
            Bind(() => { var g = Game.I; string s = g.Inside ? (g.Wet ? "Hava " + Game.HavaName[(int)g.hava] : "Kar") + ": teneffüsler içeride" : ""; int n = s == "" ? 0 : 1; foreach (var f in g.effects) { s += (n++ > 0 ? "\n" : "") + EffectText(f); } card.gameObject.SetActive(n > 0); t.text = s; card.sizeDelta = new Vector2(392, 18 + n * 23); card.anchoredPosition = new Vector2(14, effectTop); });
        }
    }

    /// <summary>Olaydaki kişinin basit portresi.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class FaceGraphic : MaskableGraphic
    {
        public int look;
        // zemin, kıyafet, saç, ten; biçim: 0 kısa saç, 1 uzun saç, 2 şapka, 3 toplu saç
        static readonly (string bg, string cloth, string hair, string skin, int form, bool glasses, bool beard)[] L =
        {
            ("F2C879", "FFFFFF", "F7F7F2", "E3AE86", 2, false, true), ("BFD7EA", "39577A", "5A3825", "F0C6A2", 1, true, false), ("C9E2B8", "2E7D4F", "33271F", "DDA67E", 2, false, false), ("D5D9DE", "2B3440", "77736C", "E8BA95", 0, true, false), ("F6D3DC", "C2457E", "3B2417", "F2CBA8", 3, false, false),
            ("FFE0A8", "D9572B", "2A1C14", "DBA47C", 0, false, false), ("DCCBB5", "6E5238", "3F3A35", "CF9670", 2, false, true), ("CFE6DF", "2C8C83", "A8552B", "F3CDAE", 1, false, false), ("E3D6EE", "6A4B8C", "24201E", "EDBF99", 1, true, false), ("CADBF5", "1D3F75", "1F1A17", "E6B48D", 0, false, true),
            ("D8E6C4", "F07D1A", "1F7A4D", "E3B089", 2, false, true), ("D8E6C4", "F07D1A", "1F7A4D", "DDA67E", 2, false, false) // Ali dayı, Hüseyin
        };
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var c = L[look]; var o = rectTransform.rect.center; Color skin = Data.Hex(c.skin), hair = Data.Hex(c.hair), dark = Data.Hex("2A2320"); Vector2 P(float x, float y) => o + new Vector2(x, y);
            Vec.Disc(vh, o, 62, Data.Hex(c.bg)); if (c.form == 1) { Vec.Disc(vh, P(-15, -2), 14, hair); Vec.Disc(vh, P(15, -2), 14, hair); Vec.Disc(vh, P(-15, -14), 11, hair); Vec.Disc(vh, P(15, -14), 11, hair); }
            Vec.Disc(vh, P(0, -30), 31.5f, Data.Hex(c.cloth)); Vec.Disc(vh, P(0, -8), 9, Color.Lerp(skin, dark, .15f)); if (c.form == 3) Vec.Disc(vh, P(0, 40), 10, hair);
            Vec.Disc(vh, P(0, 14), 25.5f, hair); if (c.beard) Vec.Disc(vh, P(0, 5), 19.5f, Data.Hex(look == 10 ? "D9D6CF" : "5B5048")); Vec.Disc(vh, P(0, c.beard ? 12 : 9), c.beard ? 18 : 20.5f, skin);
            if (c.form == 2) { Vec.Line(vh, P(-24, 24), P(24, 24), 9, hair); Vec.Disc(vh, P(0, 32), 17, hair); }
            foreach (int s in new[] { -1, 1 }) { Vec.Disc(vh, P(s * 7.5f, 11), 2.4f, dark); if (c.glasses) Vec.Arc(vh, P(s * 7.5f, 11), 6, 1.8f, 0, 360, dark); }
            if (c.glasses) Vec.Line(vh, P(-1.5f, 11), P(1.5f, 11), 1.8f, dark); Vec.Arc(vh, P(0, 6), 6.5f, 2.2f, 215, 325, Data.Hex("9A4B3C"));
        }
    }
}

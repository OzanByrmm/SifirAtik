using System;
using UnityEngine;
using UnityEngine.UI;

namespace SifirAtik
{
    /// <summary>Oyun sırasında hep görünen parçalar: üstte üç küçük ada, solda katlar, altta simgeli sekmeler.</summary>
    public partial class UI
    {
        // Research.cs içindeki çizim diliyle sekme simgeleri
        static readonly string[] TabIcon =
        {
            "l -10 8 -7 8 -4 -4 7 -4 9 4 -5.6 4;c -2 -8 1.8;c 5 -8 1.8", "c 0 5 4;a 0 -9 8 0 180;l -8 -9 8 -9", "l -7 6 7 6;l -3 9 3 9;l -6 6 -4.6 -9 4.6 -9 6 6;l 0 2 0 -5",
            "l 0 -6 0 6;l 0 6 -9 8 -9 -5 0 -7 9 -5 9 8 0 6", "l -7 -8 7 -8 7 3 -7 3 -7 -8;c -3 -2 1.6;c 3 -2 1.6;l 0 3 0 7;c 0 8.4 1.7", "c -8 0 3;l -5 0 0 0 5 6;l 0 0 5 -6;c 7 7 2.8;c 7 -7 2.8", "l -6 -10 -6 9;p -6 9 8 5.5 -6 1"
        };
        void TabLook(int i, bool on) { tabImg[i].color = on ? Lime : Clear; tabImg[i].GetComponentInChildren<Label>().color = on ? Dark : Color.white; tabImg[i].GetComponentInChildren<IconGraphic>().color = on ? Dark : Lime; }
        const string Bulut = "c -5 0 4.4;c 1 3 6;c 6.5 .5 4;l -5 -2.8 6.5 -2.8";
        static readonly string[] HavaIcon = { "", Bulut, "l -9 6 5 6;l -5 2 9 2;l -9 -2 5 -2;l -5 -6 9 -6", Bulut + ";l -4 -6 -5.5 -10;l 1 -6 -.5 -10;l 6 -6 4.5 -10", Bulut + ";l 2 -4 -1 -7.5 2.5 -7.5 -.5 -11", Bulut + ";c -4 -8 1.3;c 1 -10 1.3;c 6 -8 1.3", "l -9 5 4 5 7 7.5;l -9 0 8 0;l -9 -5 2 -5 5 -8;c 8 5 1.2;c 7 -4 1.2",
            Bulut + ";l -3 -6 -3.6 -8;l 3 -6 2.4 -8", "l -10 4 3 4;a 3 7 3 -90 150;l -10 0 7 0;a 7 -3 3 -150 90;l -10 -4 0 -4;a 0 -7 3 -150 90", Sun, Flake, Flake + ";c 0 0 2.6", Bulut + ";l -9 -7 -5 -6 -1 -7 3 -6 7 -7;l -9 -10.5 -5 -9.5 -1 -10.5 3 -9.5 7 -10.5" };
        const string Flake = "l 0 -10 0 10;l -8.7 -5 8.7 5;l -8.7 5 8.7 -5;l -2.5 8.5 0 6 2.5 8.5;l -2.5 -8.5 0 -6 2.5 -8.5";
        static readonly Color Clear = new(1, 1, 1, 0), Dim = new(1, 1, 1, .6f);
        /// <summary>Tıklanabilen ama zemini görünmeyen düğme.</summary>
        void Toggle(Image im, bool on) { im.color = on ? Lime : Clear; im.GetComponentInChildren<Label>().color = on ? Dark : Color.white; }

        void BuildHud()
        {
            target = hud; var g = Game.I;
            var left = At(Box(root, Dark, "Butce"), new Vector2(0, 1), new Vector2(14, -14), new Vector2(392, 58));
            var mo = Txt(left, "", 23, Lime, TextAnchor.UpperLeft); Fill(mo.rectTransform, 20, 0, 0, 5); Bind(() => { mo.text = Data.TL(g.money); mo.color = g.money < 0 ? Data.Hex("FF8F80") : Lime; });
            // Para değişince fark iki saniye görünür, sonra günün toplamına döner
            var de = Txt(left, "", 15, Dim, TextAnchor.LowerLeft); Fill(de.rectTransform, 20, 8); float last = g.money, diff = 0, until = 0; int loads = g.loads;
            Bind(() =>
            {
                float now = Time.unscaledTime, ch = g.money - last; last = g.money; if (loads != g.loads) { loads = g.loads; ch = until = 0; } if (Mathf.Abs(ch) >= .5f) { diff = (now < until ? diff : 0) + ch; until = now + 2; }
                float net = 0; foreach (var v in g.ledger.Values) net += v; bool hot = now < until; float x = hot ? diff : net; de.text = (hot ? "" : "Bugün ") + (x > .5f ? "+" : "") + Data.TL(x); de.color = !hot ? Dim : x < 0 ? Data.Hex("FF9C8C") : Color.white;
            });
            var sky = Icon(left, "", 20, Amber); At(sky.rectTransform, new Vector2(1, 1), new Vector2(-164, -9), Vector2.one * 20); Bind(() => { bool dark = DayNight.Dark(g.minute % 1440) > .5f; string ic = g.hava == Hava.Acik ? dark ? Moon : Sun : HavaIcon[(int)g.hava]; if (sky.icon == ic) return; sky.icon = ic; sky.color = g.hava != Hava.Acik ? Data.Hex("CFE0EA") : dark ? Data.Hex("C9D8FF") : Amber; sky.SetVerticesDirty(); });
            var cl = Txt(left, "", 20, Color.white, TextAnchor.UpperRight); Fill(cl.rectTransform, 0, 0, 20, 7); Bind(() => { cl.text = $"{Game.DateText(g.day)}  {Data.Clock(g.minute)}"; sky.rectTransform.anchoredPosition = new Vector2(-32 - cl.preferredWidth, -9); });
            var ph = Txt(left, "", 15, Dim, TextAnchor.LowerRight); Fill(ph.rectTransform, 0, 8, 20); Bind(() => ph.text = $"{Game.SeasonName[g.Season]}, {(g.night ? "gece" : g.Special ? g.Special.title : g.CurrentPhase.name)}");

            var toCal = Btn(left, "", Clear, Color.white, ToggleCalendar); At((RectTransform)toCal.transform, Vector2.one, new Vector2(-4, -4), new Vector2(196, 50)); toCal.transform.SetAsFirstSibling();

            var mid = At(Box(root, Dark, "Durum"), new Vector2(.5f, 1), new Vector2(0, -14), new Vector2(850, 58));
            void Stat(int i, string cap, Func<string> v, Func<float> bar, Func<Color> bc)
            {
                var s = New("Bolum", mid); At(s, new Vector2(0, .5f), new Vector2(20 + i * 166, 0), new Vector2(146, 58)); var c = Txt(s, cap, 16, Dim, TextAnchor.UpperLeft); Fill(c.rectTransform, 0, 0, 0, 10);
                var t = Txt(s, "", 18, Color.white, TextAnchor.UpperRight); Fill(t.rectTransform, 0, 0, 0, 8); Bind(() => t.text = v());
                var b = Bar(s, Lime, bar); b.anchorMin = Vector2.zero; b.anchorMax = new Vector2(1, 0); b.pivot = Vector2.zero; b.sizeDelta = new Vector2(0, 6); b.anchoredPosition = new Vector2(0, 11); b.GetComponent<Image>().color = new Color(1, 1, 1, .16f); var fl = b.GetChild(0).GetComponent<Image>(); Bind(() => fl.color = bc());
            }
            Color bad = Data.Hex("FF7A68"); Stat(0, "Bilinç", () => $"%{g.Awareness * 100:0}", () => g.Awareness, () => Lime); Stat(1, "Temizlik", () => $"%{g.Clean:0}", () => g.Clean / 100, () => g.Clean < 60 ? bad : Data.Hex("5CC8E8"));
            Stat(2, "Depo", () => $"{g.StorageUsed} / {g.storageCap}", () => (float)g.StorageUsed / g.storageCap, () => g.StorageLeft < 40 ? bad : Amber); Stat(3, "Moral", () => $"{g.moral:0}", () => g.moral / 100, () => g.moral < 40 ? bad : Data.Hex("F29BB2")); Stat(4, "İtibar", () => $"{g.itibar:0}", () => g.itibar / 100, () => g.itibar < 25 ? bad : Data.Hex("B9A1F0"));

            var right = At(Box(root, Dark, "Hiz"), Vector2.one, new Vector2(-14, -14), new Vector2(318, 58)); string[] sl = { "II", "1x", "2x", "4x", "8x" }; var sv = SimClock.Speeds;
            for (int i = 0; i < 5; i++) { int k = i; var b = Btn(right, sl[i], Clear, Color.white, () => g.SetSpeed(sv[k]), 19); speedImg[i] = b.GetComponent<Image>(); At((RectTransform)b.transform, new Vector2(0, .5f), new Vector2(8 + i * 50, 0), new Vector2(46, 42)); }
            Bind(() => { for (int i = 0; i < 5; i++) Toggle(speedImg[i], Mathf.Approximately(g.clock.Chosen == 0 ? 0 : g.Speed == 0 ? g.clock.Chosen : g.Speed, sv[i])); });
            var me = Btn(right, "", Clear, Color.white, Menu); At((RectTransform)me.transform, new Vector2(1, .5f), new Vector2(-8, 0), new Vector2(46, 42)); Icon(me.transform, "l -8 6 8 6;l -8 0 8 0;l -8 -6 8 -6", 22, Dim);

            const float tw = 104; var bot = At(Box(root, Dark, "Alt"), new Vector2(.5f, 0), new Vector2(0, 14), new Vector2(7 * tw + 12, 72));
            for (int i = 0; i < 7; i++)
            {
                int k = i; var b = Btn(bot, Tabs[i], Clear, Color.white, () => Open(open == k ? -1 : k), 15); tabImg[i] = b.GetComponent<Image>(); At((RectTransform)b.transform, new Vector2(0, .5f), new Vector2(6 + i * tw, 0), new Vector2(tw, 60));
                var t = b.GetComponentInChildren<Label>(); t.Anchor = TextAnchor.LowerCenter; Fill(t.rectTransform, 0, 5); Icon(b.transform, TabIcon[i], 26, Lime).rectTransform.anchoredPosition = new Vector2(0, 11);
                if (i == 3) { var ask = At(Box(b.transform, Amber, "Istek", false), Vector2.one, new Vector2(-24, -4), new Vector2(20, 18)); var at = Txt(ask, "", 13, Dark, TextAnchor.MiddleCenter); Bind(() => { int n = g.clubs.Open; ask.gameObject.SetActive(n > 0); at.text = n.ToString(); }); }
            }
            var fl0 = At(Box(root, Dark, "Katlar"), new Vector2(0, 0), new Vector2(14, 14), new Vector2(62, 196)); string[] fn = { "Dış", "2", "1", "Z" }; int[] fv = { -1, 2, 1, 0 };
            for (int i = 0; i < 4; i++) { int k = i; var b = Btn(fl0, fn[i], Clear, Color.white, () => Camera.main.GetComponent<CameraRig>().UserView(fv[k]), 18); floorImg[i] = b.GetComponent<Image>(); At((RectTransform)b.transform, new Vector2(.5f, 1), new Vector2(0, -8 - i * 46), new Vector2(46, 42)); }
            Bind(() => { for (int i = 0; i < 4; i++) Toggle(floorImg[i], g.map.View == fv[i]); });

            // Sıradaki görev, altında süren etkiler
            var quest = At(Box(root, Cream, "Gorev"), new Vector2(0, 1), new Vector2(14, -80), new Vector2(392, 76)); var q2 = Txt(quest, "", 18, Ink); Fill(q2.rectTransform, 20, 4, 16, 4); Bind(() => { q2.text = Quest(); quest.sizeDelta = new Vector2(392, q2.Tall(356) + 26); effectTop = -88 - quest.sizeDelta.y; }); BuildEffects();

            toasts = New("Bildirimler", root); At(toasts, new Vector2(.5f, 1), new Vector2(0, -86), new Vector2(620, 300));
            var skip = Btn(root, "Sabaha geç", Dark, Color.white, () => { if (g.night) g.NextDay(); else g.FinishDay(); }, 18); At((RectTransform)skip.transform, new Vector2(.5f, 0), new Vector2(0, 98), new Vector2(170, 44)); var skt = skip.GetComponentInChildren<Label>(); Bind(() => { bool on = g.night || g.Holiday && !g.dayOver; if (skip.gameObject.activeSelf != on) skip.gameObject.SetActive(on); skt.text = g.night ? "Sabaha geç" : "Günü bitir"; ((RectTransform)skip.transform).anchoredPosition = new Vector2(0, legend && legend.gameObject.activeSelf ? 150 : 98); });
            var tl = toasts.gameObject.AddComponent<VerticalLayoutGroup>(); tl.spacing = 8; tl.childAlignment = TextAnchor.UpperCenter; tl.childForceExpandHeight = false; tl.childControlHeight = true; tl.childControlWidth = true;

            side = Box(root, Cream, "Panel"); side.anchorMin = new Vector2(1, 0); side.anchorMax = Vector2.one; side.pivot = new Vector2(1, .5f); side.offsetMin = new Vector2(-494, 14); side.offsetMax = new Vector2(-14, -80);
            sideTitle = Txt(side, "", 25, Ink, TextAnchor.UpperLeft); Fill(sideTitle.rectTransform, 24, 0, 80, 16);
            At((RectTransform)Btn(side, "X", Clear, Soft, () => Open(-1)).transform, Vector2.one, new Vector2(-12, -10), new Vector2(44, 44));
            var view = Fill(Box(side, new Color(1, 1, 1, .004f), "Gorunum"), 14, 14, 14, 60); view.gameObject.AddComponent<RectMask2D>();
            content = New("Icerik", view); content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f, 1); content.sizeDelta = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>(); vl.spacing = 8; vl.childForceExpandHeight = false; vl.childControlHeight = true; vl.childControlWidth = true; content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = side.gameObject.AddComponent<ScrollRect>(); sr.content = content; sr.viewport = view; sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40;
            side.gameObject.SetActive(false);
            info = At(Box(root, Cream, "Secim"), new Vector2(0, 0), new Vector2(88, 14), new Vector2(210, 262)); info.gameObject.SetActive(false);
            BuildLeftTools(); info.SetAsLastSibling(); side.SetAsLastSibling(); toasts.SetAsLastSibling();
            foreach (var r in new[] { left, mid, right, bot, fl0, quest, side, info }) Lift(r);
        }
        const string Sun = "c 0 0 5;l 0 8.5 0 10.5;l 0 -8.5 0 -10.5;l 8.5 0 10.5 0;l -8.5 0 -10.5 0;l 6 6 7.5 7.5;l -6 6 -7.5 7.5;l 6 -6 7.5 -7.5;l -6 -6 -7.5 -7.5", Moon = "a 0 0 9 55 305;a 7 0 7.6 104 256";
        float effectTop = -160;
        IconGraphic Icon(Transform p, string s, float size, Color c) { var r = New("Simge", p); At(r, Vector2.one * .5f, Vector2.zero, Vector2.one * size); var g = r.gameObject.AddComponent<IconGraphic>(); g.icon = s; g.color = c; g.raycastTarget = false; return g; }
    }

    /// <summary>Kodla çizilen küçük simge.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class IconGraphic : MaskableGraphic
    {
        public string icon; protected override void OnPopulateMesh(VertexHelper vh) { vh.Clear(); if (!string.IsNullOrEmpty(icon)) Vec.Icon(vh, icon, rectTransform.rect.center, rectTransform.rect.width / 24, color); }
    }
}

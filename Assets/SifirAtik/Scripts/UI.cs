using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SifirAtik
{
    /// <summary>Tüm arayüz kodla kurulur; veriye bağlı yazılar Bind ile tazelenir.</summary>
    public partial class UI : MonoBehaviour
    {
        public static UI I;
        public static bool PointerOver => EventSystem.current && EventSystem.current.IsPointerOverGameObject();
        static readonly Color Dark = Data.Hex("123528"), Mid = Data.Hex("1D4D3A"), Lime = Data.Hex("A6E04B"), Cream = Data.Hex("F6F3E9"), Card = Color.white, Ink = Data.Hex("1C2B25"), Soft = Data.Hex("6B7A72"), Red = Data.Hex("CC4437"), Amber = Data.Hex("F2B632");
        Sprite round; RectTransform root, side, content, info, toasts, modal; Label sideTitle; int open = -1, seen = -1; object seenSel;
        readonly List<Action> hud = new(), panel = new(), infoB = new(); List<Action> target; float refresh; readonly Image[] tabImg = new Image[7], floorImg = new Image[4], speedImg = new Image[5]; CanvasScaler scaler;
        static readonly string[] Tabs = { "Satın Al", "Personel", "Gelir", "Okul", "Robotik", "Araştırma", "Hedefler" };

        void Awake()
        {
            I = this; round = Rounded();
            var c = gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 10; c.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
            var s = gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = .5f; scaler = s;
            gameObject.AddComponent<GraphicRaycaster>(); root = (RectTransform)transform;
            if (!EventSystem.current) { var e = new GameObject("EventSystem", typeof(EventSystem)); e.AddComponent<InputSystemUIInputModule>().AssignDefaultActions(); }
        }
        void Start()
        {
            Game.I.OnToast += Toast; Game.I.OnDayEnd += DayReport; Game.I.OnDemoDone += () => demoPending = true; Game.I.OnEvent += ShowEvent; BuildHud(); ApplySettings(); Welcome();
        }

        // ---------- Yardımcılar ----------
        static Sprite Rounded()
        {
            const int n = 48; const float r = 14; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Max(r - x - .5f, x + .5f - (n - r), 0), dy = Mathf.Max(r - y - .5f, y + .5f - (n - r), 0);
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + .5f)));
                }
            t.Apply(); return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * 16);
        }
        RectTransform Box(Transform p, Color c, string n = "Kutu", bool ray = true)
        {
            var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(p, false); var im = g.AddComponent<Image>(); im.color = c; im.sprite = round; im.type = Image.Type.Sliced; im.raycastTarget = ray; return (RectTransform)g.transform;
        }
        static RectTransform At(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size) { r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size; return r; }
        static RectTransform Fill(RectTransform r, float l = 0, float b = 0, float rr = 0, float t = 0) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t); return r; }
        Label Txt(Transform p, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft)
        {
            var g = new GameObject("Yazi", typeof(RectTransform)); g.transform.SetParent(p, false); var t = g.AddComponent<Label>(); t.font = Label.Face; t.fontSize = size; t.color = c; t.Anchor = a; t.raycastTarget = false; t.richText = true; t.Wrap = true; t.text = s; Fill((RectTransform)g.transform); return t;
        }
        Button Btn(Transform p, string s, Color c, Color tc, Action a, int size = 20)
        {
            var r = Box(p, c, "Dugme"); var b = r.gameObject.AddComponent<Button>(); var cb = b.colors; cb.highlightedColor = new Color(.88f, .88f, .88f); cb.pressedColor = new Color(.7f, .7f, .7f); cb.disabledColor = new Color(.75f, .75f, .75f, .45f); cb.selectedColor = Color.white; b.colors = cb;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            Txt(r, s, size, tc, TextAnchor.MiddleCenter); b.onClick.AddListener(() => { Sfx.Play(false); a(); }); return b;
        }
        void Bind(Action a) { a(); target.Add(a); }
        RectTransform Bar(Transform p, Color c, Func<float> f)
        {
            var bg = Box(p, new Color(0, 0, 0, .16f), "Cubuk", false); var fill = Box(bg, c, "Dolgu", false); fill.anchorMin = Vector2.zero; fill.offsetMin = fill.offsetMax = Vector2.zero;
            Bind(() => { float v = f(); v = float.IsNaN(v) ? 0 : Mathf.Clamp01(v); fill.anchorMax = new Vector2(v, 1); fill.offsetMin = fill.offsetMax = Vector2.zero; fill.gameObject.SetActive(v > .02f); }); return bg;
        }

        static bool Parent(RectTransform r, Transform p) { r.SetParent(p, false); return true; }

        /// <summary>Oyuncunun yapacağı sıradaki şey, tek cümle.</summary>
        string Quest()
        {
            var g = Game.I;
            if (g.bags <= 5 && !g.autoBags) return g.bags == 0 ? "<color=#B23A2E>Çöp poşeti bitti, Satın Al panelinden al</color>" : $"<color=#B23A2E>Çöp poşeti bitiyor ({g.bags} kaldı)</color>"; if (g.StorageLeft < 40) return "<color=#B23A2E>Depo dolmak üzere: satış yap ya da genişlet</color>";
            if (g.binsPlaced == 0) return "Kantine bir geri dönüşüm ünitesi koy";
            if (!g.collectors.Exists(c => c.area != Area.Tumu || c.duty != Duty.Hepsi || c.orders.Count > 0) && g.totalSales == 0) return "Personel panelinden bir görevliye bölge ver";
            if (g.totalSales == 0) return "Gelir panelinden ayrıştırılan atıkları sat";
            if (g.trainingsDone == 0) return "Okul panelinden okula bir eğitimci çağır";
            if (!Array.Exists(g.tech, x => x) && !Array.Exists(g.teams, x => x.Busy)) return "Araştırmayı aç (T) ve bir takıma ilk işini ver";
            if (g.Has(Tech.Robot) && g.robotsBuilt == 0) return "Robotik panelinden ilk robotunu tasarla";
            if (g.clubs.Open > 0 && g.day < 40 && !g.clubs.asks.Exists(x => x.Waiting || x.state > Ask.Red)) return "Okul panelinde bir kulüp bütçe bekliyor"; if (g.cert >= Data.Certs.Length) return "Platin belge alındı. Okulun artık örnek bir okul!";
            var c = Data.Certs[g.cert]; return $"{c.name}: {g.recycledKg:0}/{c.kg} kg, bilinç %{g.Awareness * 100:0}/{c.aware * 100:0}" + (g.demoDone ? "" : $"\nKârlı gün {Mathf.Min(g.profitDays, Data.DemoProfitDays)}/{Data.DemoProfitDays}");
        }
        public int TabOpen => open;

        // ---------- Bildirim ve pencereler ----------
        RectTransform Modal(float w, float h, string title)
        {
            CloseDrop(); if (modal) Destroy(modal.gameObject); modal = Fill(Box(root, new Color(.03f, .1f, .07f, .72f), "Perde"), -30, -30, -30, -30); var b = At(Box(modal, Cream, "Pencere"), Vector2.one * .5f, Vector2.zero, new Vector2(w, h)); modal.gameObject.AddComponent<Fade>(); Fill(Txt(b, title, 36, Ink, TextAnchor.UpperLeft).rectTransform, 40, 0, 40, 30); return b;
        }
        void CloseModal() { if (modal) Destroy(modal.gameObject); modal = null; calendar = null; menuOpen = false; }
        /// <summary>Açık pencereyi ve listeyi kapatır.</summary>
        public void CloseAll() { CloseDrop(); if (TreeOpen) ToggleTree(false); CloseModal(); }
        void Welcome()
        {
            var g = Game.I; g.SetSpeed(0); var b = Modal(720, 430, "Sıfır Atık"); Fill(Txt(b, "Çöpü topla, ayır, sat. Kazandığınla okulu değiştir.", 21, Ink, TextAnchor.UpperLeft).rectTransform, 40, 0, 40, 88);
            string[] k = { "Tekerlek", "WASD, sağ tuş", "Z / X", "Boşluk, T, C, ESC" }, v = { "kat değiştir", "gezin ve döndür", "yakınlaş, uzaklaş (Ctrl + tekerlek de olur)", "duraklat, araştırma, takvim, menü" };
            for (int i = 0; i < 4; i++) { Fill(Txt(b, k[i], 18, Good, TextAnchor.UpperLeft).rectTransform, 40, 0, 40, 146 + i * 34); Fill(Txt(b, v[i], 18, Soft, TextAnchor.UpperLeft).rectTransform, 230, 0, 40, 146 + i * 34); }
            At((RectTransform)Btn(b, Game.HasSave ? "Yeni oyun" : "Başla", Game.HasSave ? Mid : Good, Color.white, () => { CloseModal(); g.SetSpeed(1); }, 22).transform, new Vector2(1, 0), new Vector2(Game.HasSave ? -256 : -40, 34), new Vector2(200, 56));
            if (Game.HasSave) At((RectTransform)Btn(b, "Devam et", Good, Color.white, () => { CloseModal(); g.Load(); g.SetSpeed(1); }, 22).transform, new Vector2(1, 0), new Vector2(-40, 34), new Vector2(200, 56));
        }
        public void StartGame() { CloseModal(); Game.I.SetSpeed(1); }
        void DayReport()
        {
            var g = Game.I; float net = 0; string l = "", r = ""; int n = 0; foreach (var e in g.lastLedger) { if (Mathf.Abs(e.Value) < .5f) continue; n++; l += e.Key + "\n"; r += (e.Value > 0 ? "+" : "") + Data.TL(e.Value) + "\n"; net += e.Value; }
            float h = 268 + n * 27; var b = Modal(600, h, g.gameOver ? "Bütçe tükendi" : $"{Game.DateText(g.day)} bitti"); Fill(Txt(b, (net >= 0 ? "+" : "") + Data.TL(net), 34, net >= 0 ? Good : Red, TextAnchor.UpperRight).rectTransform, 0, 0, 40, 32);
            Fill(Txt(b, l, 19, Ink, TextAnchor.UpperLeft).rectTransform, 40, 0, 40, 98); Fill(Txt(b, r, 19, Ink, TextAnchor.UpperRight).rectTransform, 40, 0, 40, 98);
            int tot = g.rightToday + g.wrongToday + g.litterToday; Fill(Txt(b, $"Temizlik %{g.lastClean:0}\nDoğru kutu %{(tot > 0 ? 100f * g.rightToday / tot : 0):0}", 18, Soft, TextAnchor.LowerLeft).rectTransform, 40, 34, 380);
            if (g.redDays > 0 && !g.gameOver) Fill(Txt(b, $"{g.redDays} gündür eksidesin, 3 günde oyun biter", 17, Red, TextAnchor.LowerLeft).rectTransform, 40, 92, 40);
            At((RectTransform)Btn(b, g.gameOver ? "Yeniden başla" : g.yearDone ? "Yıl karnesi" : "Geceye geç", Good, Color.white, () => { if (g.gameOver) g.Restart(); else Next(g.StartNight); }, 21).transform, new Vector2(1, 0), new Vector2(-40, 30), new Vector2(170, 56));
            if (!g.gameOver && !g.yearDone) At((RectTransform)Btn(b, "Sonraki gün", Mid, Color.white, () => Next(g.NextDay), 21).transform, new Vector2(1, 0), new Vector2(-220, 30), new Vector2(160, 56));
            void Next(Action go) { CloseModal(); if (demoPending) { demoPending = false; DemoEnd(); } else if (g.yearDone) YearReport(); else go(); }
        }
        public void NextDay() { CloseModal(); Game.I.NextDay(); }

        void Update()
        {
            var g = Game.I; refresh -= Time.unscaledDeltaTime; var sel = Interaction.I.selected;
            bool ver = seen != g.version; if (ver && open >= 0) Build();
            if (ver || seenSel != sel) BuildInfo(); seen = g.version; seenSel = sel; if (TreeOpen) UpdateTree();
            if (refresh > 0) return; refresh = .2f;
            foreach (var a in hud) a(); if (open >= 0) foreach (var a in panel) a(); if (info.gameObject.activeSelf) { if (Interaction.I.SelT) foreach (var a in infoB) a(); else info.gameObject.SetActive(false); }
        }
    }
}

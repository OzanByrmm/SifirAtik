using System;
using UnityEngine;
using UnityEngine.UI;

namespace SifirAtik
{
    /// <summary>Duraklatma menüsü, ayarlar ve demo sonu.</summary>
    public partial class UI
    {
        bool menuOpen; bool demoPending;
        /// <summary>Açık pencere varken harita ve kamera tuşları çalışmaz.</summary>
        public bool Blocking => modal || TreeOpen;
        /// <summary>ESC: önce en üstteki pencereyi kapatır, kapatacak bir şey yoksa menüyü açar.</summary>
        public void Escape()
        {
            if (AdminOpen) { ToggleAdmin(); return; } if (drop) { CloseDrop(); return; } if (calendar) { ToggleCalendar(); return; } if (TreeOpen) { ToggleTree(false); return; } if (menuOpen) { CloseMenu(); return; } if (modal) return; if (FeedOpen) { ToggleFeed(); return; }
            if (Interaction.I.Placing || Interaction.I.selected != null || open >= 0) { Interaction.I.Cancel(); Interaction.I.Select(null); Open(-1); return; }
            Menu();
        }
        void CloseMenu() { menuOpen = false; Game.I.blocked = false; CloseModal(); }
        void MenuBtn(RectTransform b, int i, string s, Color c, Action a, bool can = true, bool ask = false)
        {
            Button x = null; bool sure = !ask; x = Btn(b, s, c, Color.white, () => { if (!sure) { sure = true; x.GetComponentInChildren<Label>().text = "Emin misin? Kaydedilmeyen kaybolur"; return; } a(); }, 21); x.interactable = can; At((RectTransform)x.transform, new Vector2(.5f, 1), new Vector2(0, -104 - i * 68), new Vector2(400, 56));
        }
        void Menu()
        {
            menuOpen = true; Game.I.blocked = true; var g = Game.I; var gr = Data.Hex("2E7D4F"); var b = Modal(480, 616, Game.Slot == null ? "Duraklatıldı" : Game.Sandbox ? "Deneme oyunu" : "Senaryo");
            MenuBtn(b, 0, "Devam et", gr, CloseMenu); MenuBtn(b, 1, "Kaydet", Mid, () => { g.Save(); CloseMenu(); g.Toast("Oyun kaydedildi."); }); MenuBtn(b, 2, "Kaydı yükle", Mid, () => { CloseMenu(); g.Load(); }, Game.HasSave, true);
            MenuBtn(b, 3, "Ayarlar", Mid, Settings); if (Game.Slot == null) MenuBtn(b, 4, "Senaryolar", Mid, Scenarios, Catalog.Scenarios.Length > 0); else MenuBtn(b, 4, "Asıl oyuna dön", Mid, LeaveSlot, true, true); if (Game.Slot != null && !Game.Sandbox) MenuBtn(b, 5, "Senaryolar", Mid, Scenarios); else MenuBtn(b, 5, "Yeni oyun", Mid, () => { CloseMenu(); g.Restart(); }, true, true); MenuBtn(b, 6, "Masaüstüne çık", Red, Application.Quit, true, true);
        }

        static readonly string[] ShadowName = { "Kapalı", "Sert", "Yumuşak" };
        static readonly string[] ScaleName = { "Küçük", "Normal", "Büyük", "Çok büyük" }; static readonly float[] ScaleOf = { 1.12f, 1, .9f, .82f };
        public static void ApplySettings()
        {
            if (I && I.scaler) I.scaler.referenceResolution = new Vector2(1920, 1080) * ScaleOf[PlayerPrefs.GetInt("boyut", 1)];
            AudioListener.volume = PlayerPrefs.GetInt("ses", 8) / 10f; int sh = PlayerPrefs.GetInt("golge", 2);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) l.shadows = (LightShadows)sh; // None=0, Hard=1, Soft=2
            if (!Application.isEditor) QualitySettings.vSyncCount = PlayerPrefs.GetInt("vsync", 1); // editörde proje dosyasını değiştirmemek için atlanır
        }
        void Settings()
        {
            var b = Modal(640, 668, "Ayarlar");
            void Row(int i, string n, Func<string> v, Action<int> ch)
            {
                float y = -112 - i * 66; At(Txt(b, n, 21, Ink).rectTransform, new Vector2(0, 1), new Vector2(40, y), new Vector2(240, 50)); var t = Txt(b, v(), 21, Ink, TextAnchor.MiddleCenter); At(t.rectTransform, Vector2.one, new Vector2(-100, y), new Vector2(180, 50));
                void Arrow(string s, float x, int d) => At((RectTransform)Btn(b, s, Mid, Color.white, () => { ch(d); PlayerPrefs.Save(); ApplySettings(); t.text = v(); }, 24).transform, Vector2.one, new Vector2(x, y), new Vector2(50, 50)); Arrow("<", -286, -1); Arrow(">", -40, 1);
            }
            void Cycle(string k, int def, int n, int d) => PlayerPrefs.SetInt(k, (PlayerPrefs.GetInt(k, def) + d + n) % n);
            Row(0, "Ses", () => "%" + PlayerPrefs.GetInt("ses", 8) * 10, d => PlayerPrefs.SetInt("ses", Mathf.Clamp(PlayerPrefs.GetInt("ses", 8) + d, 0, 10))); Row(1, "Gölgeler", () => ShadowName[PlayerPrefs.GetInt("golge", 2)], d => Cycle("golge", 2, 3, d));
            Row(2, "Dikey eşitleme", () => PlayerPrefs.GetInt("vsync", 1) == 1 ? "Açık" : "Kapalı", d => Cycle("vsync", 1, 2, d)); bool full = Screen.fullScreen; Row(3, "Tam ekran", () => full ? "Açık" : "Kapalı", _ => { full = !full; Screen.fullScreen = full; });
            Row(4, "Fare tekerleği", () => CameraRig.WheelZooms ? "Yakınlaştırır" : "Kat değiştirir", d => Cycle("teker", 0, 2, d));
            Row(5, "Arayüz boyutu", () => ScaleName[PlayerPrefs.GetInt("boyut", 1)], d => Cycle("boyut", 1, 4, d)); Row(6, "Ekran sarsıntısı", () => Quake.ShakeOn ? "Açık" : "Kapalı", d => Cycle("sarsinti", 1, 2, d));
            At((RectTransform)Btn(b, "Geri", Data.Hex("2E7D4F"), Color.white, Menu, 22).transform, new Vector2(1, 0), new Vector2(-40, 30), new Vector2(200, 56));
        }
        void DemoEnd()
        {
            var g = Game.I; int done = 0; foreach (bool t in g.tech) if (t) done++; var b = Modal(860, 560, "Okulun örnek okul seçildi!");
            Fill(Txt(b, $"{Data.Certs[Data.DemoCert - 1].name} Sıfır Atık Belgesi ve {Data.DemoProfitDays} kârlı gün tamam. Belediye, başarını okulun çevresindeki mahallede de görmek istiyor.\n\nGeri kazanılan atık: {g.recycledKg:0} kg\nÖğrenci bilgisi %{g.Know * 100:0}, alışkanlığı %{g.Habit * 100:0}\nAraştırılan teknoloji: {done} / {Tech.Reach}\nÜretilen robot: {g.robotsBuilt}\n\nSıradaki bölüm mahalle: 400 hane, 30 esnaf ve ilk çöp kamyonun. Demo burada bitiyor, okulunu yönetmeye devam edebilirsin.", 21, Ink, TextAnchor.UpperLeft).rectTransform, 40, 0, 40, 100);
            At((RectTransform)Btn(b, "Okula devam et", Data.Hex("2E7D4F"), Color.white, () => { CloseModal(); g.NextDay(); }, 23).transform, new Vector2(1, 0), new Vector2(-40, 34), new Vector2(260, 60));
        }
    }
}

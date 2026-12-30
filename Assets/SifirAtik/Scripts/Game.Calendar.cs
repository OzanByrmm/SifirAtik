using System;
using SifirAtik.Contracts;
using UnityEngine;

namespace SifirAtik
{
    /// <summary>100 okul günlük yıl: Eylül'den Haziran'a on ay, iki dönem, dört mevsim. Günler Resources/Tanimlar/Takvim içinde.</summary>
    public partial class Game
    {
        public const int YearLen = 100, MonthLen = 10; public static readonly string[] SeasonName = { "Sonbahar", "Kış", "İlkbahar", "Yaz" }, MonthName = { "Eylül", "Ekim", "Kasım", "Aralık", "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran" };
        public static int YearDayOf(int d) => (d - 1) % YearLen + 1; public static int MonthOf(int d) => (d - 1) % YearLen / MonthLen;
        static int SeasonOf(int d) => MonthOf(d) switch { < 3 => 0, < 6 => 1, < 9 => 2, _ => 3 };
        public int YearDay => YearDayOf(day); public int Year => (day - 1) / YearLen + 1; public int Month => MonthOf(day); public int Season => SeasonOf(day); public int Term => YearDay <= 50 ? 1 : 2;
        /// <summary>"12 Ekim" gibi gerçek takvim günü: her ay on okul günüyle temsil edilir.</summary>
        public static string DateText(int d) => $"{DayOfMonth(d)} {MonthName[MonthOf(d)]}";
        public static int DayOfMonth(int d) { var s = On(YearDayOf(d)); return s && s.monthDay > 0 ? s.monthDay : (d - 1) % MonthLen * 3 + 1; }
        public static CalendarEventSO On(int yearDay) { foreach (var x in Catalog.Days) if (x.Covers(yearDay)) return x; return null; }
        CalendarEventSO special; int specialDay = -1; public CalendarEventSO Special { get { if (specialDay != day) { specialDay = day; special = On(YearDay); } return special; } }
        public bool Holiday => Special && Special.holiday; bool Is(string id) => Special && Special.id == id;
        /// <summary>Bugünden sonraki ilk özel gün ve kaç gün kaldığı.</summary>
        public (CalendarEventSO d, int left) NextSpecial(int skip = 0)
        {
            CalendarEventSO prev = Special; for (int i = 1; i <= YearLen * 2; i++) { var s = On(YearDayOf(day + i)); if (!s || s == prev) { prev = s; continue; } prev = s; if (skip-- == 0) return (s, i); } return (null, 0);
        }
        void LockCalendar() { if (Special && Special.locks != ActionKind.None) gate.Lock(ActionGate.Takvim, Special.locks, Special.title + " nedeniyle bugün yapılamaz"); else gate.Unlock(ActionGate.Takvim); }
        void ShowStudents(bool on) { foreach (var s in students) { if (s.gameObject.activeSelf == on) continue; if (!on) { Deselect(s); s.StopAllCoroutines(); s.attending = false; } s.gameObject.SetActive(on); } }
        void CalendarMorning()
        {
            LockCalendar(); float r = UnityEngine.Random.value; wasteMul = priceMul = 1; var s = Special; eventText = s ? s.description : Plain; if (s) wasteMul = s.waste;
            else if (r < .10f) { priceMul = 1.3f; eventText = "Geri dönüşüm fabrikası alımda: fiyatlar yüksek!"; }
            else if (r < .17f) { priceMul = .8f; eventText = "Hurda piyasası düştü. İstersen satışı beklet."; }
            else if (YearDay % 30 == 1 && YearDay < 92 || YearDay == 91) eventText = Season switch { 0 => "Yeni öğretim yılı başladı. Yapraklar sararıyor.", 1 => "Kış geldi: öğrenciler içeride kalıyor, sıcak içecek bardakları artıyor.", 2 => "İlkbahar geldi, bahçe yeniden canlandı.", _ => "Yaz geldi: su şişeleri artacak." };
            foreach (var x in Catalog.Days) if (x.noticeDays > 0 && x.day - YearDay == x.noticeDays) Toast($"{x.noticeDays} gün sonra: {x.title}");
            if (YearDay == 1 && day > 1) Graduate();
        }
        public int TrainingCost(int i) => Is("cevre_gunu") ? Data.Trainings[i].cost / 2 : Data.Trainings[i].cost;
        /// <summary>Mevsimin öne çıkan atığı; -1 ise normal dağılım.</summary>
        public int SeasonWaste() { float r = UnityEngine.Random.value; if (Is("yerli_mali")) return r < .5f ? (int)Waste.Organik : -1; if (hava == Hava.SicakDalga) return r < .4f ? (int)Waste.Plastik : -1; return Season switch { 1 => r < .16f ? (int)Waste.Genel : -1, 3 => r < .25f ? (int)Waste.Plastik : -1, _ => -1 }; }

        bool yearDue;
        /// <summary>Sınıflar bir üst sınıfa geçer, 12'ler mezun olur, 9'lara okulu tanımayan öğrenciler gelir.</summary>
        void Graduate()
        {
            yearDue = true; int seats = Mathf.CeilToInt(students.Count / 21f); Student At(int cls, int seat) => students.Find(s => s.classNo == cls && s.index / 21 == seat);
            for (int l = 0; l < 6; l++) for (int s = 0; s < seats; s++)
                {
                    for (int y = 3; y > 0; y--) { var to = At(l * 4 + y, s); var from = At(l * 4 + y - 1, s); if (to && from) { to.know = from.know; to.habit = from.habit; } }
                    var n = At(l * 4, s); if (!n) continue; float b = Has(Tech.Kultur) ? .45f : .22f; n.know = Mathf.Clamp01(b + UnityEngine.Random.Range(-.08f, .08f)); n.habit = Mathf.Clamp01(b + UnityEngine.Random.Range(-.08f, .08f));
                }
        }
    }

    /// <summary>Çimen ve ağaç renkleri mevsime göre döner; kar yavaşça örter, yağmur zemini koyultup parlatır.</summary>
    public class Seasons : MonoBehaviour
    {
        // malzeme adı -> sonbahar, kış, ilkbahar, yaz (boşsa rengi mevsimle değişmez), karın örtme oranı, ıslakken parlaklık
        static readonly (string mat, string[] c, float snow, float gloss)[] Tint =
        {
            ("R_8DB26B_0", new[] { "A6AD62", "A3A583", "8DB26B", "9CB45A" }, 1, .12f), ("R_83AD5E_0", new[] { "9CA457", "99A07A", "83AD5E", "93AE50" }, 1, .12f), ("R_5E9742_0", new[] { "D08A2E", "8E8468", "6BA84A", "5E9742" }, .82f, .1f), ("R_4E8B3E_0", new[] { "B9602C", "857A60", "5C9C48", "4E8B3E" }, .78f, .1f),
            ("R_6DA447_0", new[] { "DDA83C", "978D70", "F0B9C8", "6DA447" }, .85f, .1f), ("R_7DB04B_0", new[] { "C87B32", "8F8768", "86BB55", "7DB04B" }, .82f, .1f), ("R_33704A_0", new[] { "33704A", "386B4C", "3A7A51", "33704A" }, .6f, .1f),
            ("R_CFCAC0_1", null, .8f, .8f), ("R_C2BDB2_1", null, .8f, .8f), ("R_BDB8AE_1", null, .72f, .8f), ("R_4A4E54_1", null, .42f, .86f), ("R_5A5F66_1", null, .5f, .86f), ("R_4F9A72_1", null, .72f, .8f), ("R_B5553A_1", null, .72f, .8f), ("R_AFA99C_1", null, .55f, .5f), ("R_B8B2A6_1", null, .8f, .4f), ("R_C23A3E_4", null, .86f, .75f), ("R_9C978C_1", null, .92f, .7f)
        };
        class Item { public Material m; public Color[] c; public float snow, gloss, dry; public Color now, from; }
        readonly System.Collections.Generic.List<Item> mats = new(); int seen = -1; float t = 1, seenSnow = -1, seenWet = -1, sn, we; static readonly Color White = Data.Hex("EDF3F8"); int loads;
        void Start()
        {
            var made = new System.Collections.Generic.Dictionary<Material, Material>(); var env = Game.I.map.transform.Find("Cevre"); if (env) Swap(env, made); foreach (var f in Game.I.map.facade) Swap(f.transform, made);
        }
        void Swap(Transform root, System.Collections.Generic.Dictionary<Material, Material> made)
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {   // Proje dosyası değişmesin diye malzemenin kopyası boyanır
                var l = r.sharedMaterials; bool any = false;
                for (int i = 0; i < l.Length; i++)
                {
                    int k = Array.FindIndex(Tint, x => l[i] && x.mat == l[i].name); if (k < 0) continue;
                    if (!made.TryGetValue(l[i], out var m)) { m = new Material(l[i]); made[l[i]] = m; var b = m.GetColor("_BaseColor"); mats.Add(new Item { m = m, c = Tint[k].c != null ? Array.ConvertAll(Tint[k].c, Data.Hex) : new[] { b, b, b, b }, snow = Tint[k].snow, gloss = Tint[k].gloss, dry = m.GetFloat("_Smoothness") }); }
                    l[i] = m; any = true;
                }
                if (any) r.sharedMaterials = l;
            }
        }
        void Update()
        {
            var g = Game.I; int s = g.Season; bool jump = seen < 0 || loads != g.loads; loads = g.loads; float dt = Time.unscaledDeltaTime;
            if (s != seen) { foreach (var x in mats) x.from = seen < 0 ? x.c[s] : x.now; t = jump ? 1 : 0; seen = s; seenSnow = -1; }
            sn = jump ? g.snow : Mathf.MoveTowards(sn, g.snow, dt * .4f); we = jump ? g.wet : Mathf.MoveTowards(we, g.wet, dt * .4f); if (t >= 1 && Mathf.Abs(sn - seenSnow) < .003f && Mathf.Abs(we - seenWet) < .003f) return;
            t = Mathf.Min(1, t + dt / 3); seenSnow = sn; seenWet = we; float cover = Mathf.SmoothStep(0, 1, sn);
            foreach (var x in mats) { x.now = Color.Lerp(x.from, x.c[s], t); x.m.SetColor("_BaseColor", Color.Lerp(x.now * Mathf.Lerp(1, .7f, we * Mathf.Clamp01(x.gloss + .2f)), White, cover * x.snow)); x.m.SetFloat("_Smoothness", Mathf.Lerp(x.dry, x.gloss, we * (1 - cover * x.snow))); }
        }
    }
}

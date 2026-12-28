using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SifirAtik
{
    public enum Hava { Acik, Bulutlu, Sis, Yagmur, Firtina, Kar, Tipi }
    [Serializable] public class WxPart { public int k; public float at; }

    /// <summary>Mevsime göre rastgele hava: her gün birkaç parçadan oluşur, yarının havası önceden bellidir.</summary>
    public partial class Game
    {
        public const int EvFirtina = 29, EvAgac = 30, EvKar = 31, EvTipi = 32, EvDam = 33;
        public static readonly string[] HavaName = { "açık", "bulutlu", "sisli", "yağmurlu", "fırtınalı", "karlı", "tipi" };
        // Acik, Bulutlu, Sis, Yagmur, Firtina, Kar, Tipi
        static readonly float[][] Odds = { new[] { 34f, 27, 10, 21, 8, 0, 0 }, new[] { 20f, 22, 9, 8, 0, 31, 10 }, new[] { 42f, 23, 5, 24, 6, 0, 0 }, new[] { 70f, 17, 0, 7, 6, 0, 0 } };
        public readonly List<WxPart> plan = new(), nextPlan = new(); [NonSerialized] public Hava hava;
        /// <summary>Yerdeki kar ve ıslaklık, 0-1.</summary>
        [NonSerialized] public float snow, wet; [NonSerialized] public bool snowPlay;
        int skyEvent = -1, skyDay; bool loose, warned; float gust; int blown;
        public bool Wet => hava is Hava.Yagmur or Hava.Firtina or Hava.Tipi;
        /// <summary>Yağışta ya da olay kararıyla teneffüsler bina içinde geçer.</summary>
        public bool Inside => Wet || indoor > 0;

        static int SeasonOf(int d) => (d - 1) % YearLen / 6;
        static Hava Pick(int season) { var o = Odds[season]; float s = 0; foreach (float x in o) s += x; float r = Random.value * s; for (int i = 0; i < o.Length; i++) { if (r < o[i]) return (Hava)i; r -= o[i]; } return Hava.Acik; }
        static bool Hard(Hava h) => h is Hava.Firtina or Hava.Tipi;
        static void DrawPlan(List<WxPart> l, int d)
        {
            l.Clear(); if (d == 1) { l.Add(new WxPart { k = (int)Hava.Acik }); l.Add(new WxPart { k = (int)Hava.Bulutlu, at = 1230 }); return; }
            int s = SeasonOf(d); float[] at = { 0, Random.Range(590f, 760), Random.Range(860f, 1010), Random.Range(1180f, 1420) }; bool hard = false; int last = -1;
            foreach (float t in at) { var h = Pick(s); if (Hard(h)) { if (hard || t == 0) h = s == 1 ? Hava.Kar : Hava.Bulutlu; else hard = true; } if ((int)h == last) continue; last = (int)h; l.Add(new WxPart { k = last, at = t }); }
        }
        Hava PlanAt(float m) { var h = Hava.Acik; foreach (var p in plan) if (p.at <= m) h = (Hava)p.k; return h; }
        /// <summary>Okul saatlerindeki havanın kısa özeti: "Bulutlu, sonra yağmurlu".</summary>
        public string Forecast(bool tomorrow)
        {
            var l = tomorrow ? nextPlan : plan; string s = ""; float from = tomorrow ? 0 : minute; int cur = tomorrow ? -1 : (int)hava; if (cur >= 0) s = HavaName[cur];
            for (int i = 0; i < l.Count; i++) { bool done = i + 1 < l.Count && l[i + 1].at <= from; if (done || l[i].at > Data.DayEnd || l[i].k == cur) continue; cur = l[i].k; s += (s == "" ? "" : ", sonra ") + HavaName[cur]; }
            return s == "" ? "" : char.ToUpper(s[0], new System.Globalization.CultureInfo("tr-TR")) + s[1..];
        }
        void WeatherMorning()
        {
            plan.Clear(); if (nextPlan.Count == 0) DrawPlan(nextPlan, day); plan.AddRange(nextPlan); DrawPlan(nextPlan, day + 1); snowPlay = false; warned = false; skyEvent = -1; SetHava(PlanAt(minute));
        }
        /// <summary>Şu andan başlayarak günün kalanını tek bir havaya çevirir.</summary>
        public void ForceWeather(Hava h) { plan.RemoveAll(p => p.at >= minute); plan.Add(new WxPart { k = (int)h, at = minute }); SetHava(h); }
        void SetHava(Hava h)
        {
            if (h == hava) return; hava = h; if (!Wet) { indoor = 0; loose = false; } gust = 3; blown = 0; version++;
            if (night || skyDay == day || minute > 1000) return;
            skyEvent = h switch { Hava.Yagmur => Random.value < .65f ? Random.value < .5f ? EvYagmur : EvDam : -1, Hava.Firtina => EvFirtina, Hava.Kar => Random.value < .6f ? EvKar : -1, Hava.Tipi => EvTipi, _ => -1 };
        }
        void TickWeather()
        {
            if (plan.Count == 0) DrawPlan(plan, day); if (nextPlan.Count == 0) DrawPlan(nextPlan, day + 1);
            float dt = Time.deltaTime * (night ? NightRate : 1); SetHava(PlanAt(minute));
            bool fall = hava is Hava.Kar or Hava.Tipi, rain = hava is Hava.Yagmur or Hava.Firtina;
            snow = Mathf.Clamp01(snow + dt * (fall ? hava == Hava.Tipi ? .022f : .012f : rain ? -.02f : Season == 1 ? -.0011f : -.02f)); wet = Mathf.Clamp01(wet + dt * (rain ? .035f : snow > .05f && !fall && Season != 1 ? .02f : -.009f));
            if (!warned && !night) foreach (var p in plan) if (Hard((Hava)p.k) && p.at > minute && p.at - minute < 45) { warned = true; Toast((Hava)p.k == Hava.Firtina ? "Fırtına yaklaşıyor: bahçedeki çöpler savrulabilir." : "Tipi yaklaşıyor.", true); }
            if (Hard(hava) && (gust -= Time.deltaTime) <= 0)
            {   // Her esintide yerdeki çöplerin bir kısmı havalanır, mahalleden de çöp gelir
                bool big = hava == Hava.Firtina; gust = Random.Range(2f, 4.5f); Gust(big ? Mathf.Max(8, litter.Count / 4) : 4); if (big && blown < 24) { blown++; BlowIn(); }
            }
            TickFlights();
        }
        /// <summary>Hava olayı günün sıradan olayının yerine geçer; günü belli özel olaylara dokunmaz.</summary>
        bool TickSkyEvent()
        {
            if (skyEvent < 0 || minute < 490) return false; int id = skyEvent; skyEvent = -1; if (minute > 1010) return false; skyDay = day; bool keep = forced; if (!forced) evId = -1; FireEvent(id); forced = keep; return true;
        }

        // --- Rüzgârda savrulan çöpler ---
        class Flight { public Litter l; public Vector3 a, b; public float t, len, h, phase; }
        readonly List<Flight> flights = new(); public int Flying => flights.Count;
        Vector3 WindDir => Weather.Wind.sqrMagnitude > .01f ? Weather.Wind.normalized : Vector3.right;
        void Launch(Litter l, Vector3 from, Vector3 to, int zone, float h)
        {
            to.y = 0; l.flying = true; l.zone = zone; l.pos = to; flights.Add(new Flight { l = l, a = from, b = to, h = h, len = 1.6f + Vector3.Distance(from, to) / 9 + h * .12f, phase = Random.Range(0, 6.28f) });
        }
        void Fling(Litter l, Vector3 from)
        {
            var p = from + Quaternion.Euler(0, Random.Range(-35f, 35f), 0) * WindDir * Random.Range(7f, 24f); int z = map.zones.FindIndex(x => x.kind == ZoneKind.Bahce && x.Contains(p, .6f)); float h = Random.Range(2.5f, 6);
            if (z < 0) { var o = map.All(ZoneKind.Bahce); z = o[Random.Range(0, o.Count)]; p = map.zones[z].RandomPoint(1); h = 15; } // binanın üstünden aşar
            Launch(l, from, p, z, h);
        }
        void Gust(int n)
        {
            var l = litter.FindAll(x => !x.flying && !x.claimed && map.zones[x.zone].Outdoor);
            for (; n > 0 && l.Count > 0; n--) { int i = Random.Range(0, l.Count); Fling(l[i], l[i].pos); l.RemoveAt(i); }
            if (loose) foreach (var b in bins) if (map.zones[b.zone].Outdoor && b.Count > 0 && Random.value < .5f) for (int k = 0; k < 2; k++) { int w = b.TakeOne(); if (w >= 0) BlowFrom((Waste)w, b.transform.position + Vector3.up); }
        }
        void BlowFrom(Waste w, Vector3 from) { int n = litter.Count, z = map.zones.FindIndex(x => x.name == "Avlu"); AddLitter(w, z, from); if (litter.Count > n) Fling(litter[^1], from); }
        void BlowIn()
        {
            string yer = Random.value < .6f ? "Ön Bahçe" : "Avlu"; int z = map.zones.FindIndex(x => x.name == yer), n = litter.Count; var to = map.zones[z].RandomPoint(2); var from = to - WindDir * 38 + Vector3.up * 5; AddLitter(Random.value < .5f ? Waste.Kagit : Waste.Plastik, z, from);
            if (litter.Count > n) Launch(litter[^1], from, to, z, 9);
        }
        void TickFlights()
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                var f = flights[i]; if (f.l.gone) { flights.RemoveAt(i); continue; } f.t += Time.deltaTime / f.len; var tr = f.l.go.transform;
                if (f.t >= 1) { f.l.flying = false; tr.SetPositionAndRotation(f.b, Quaternion.Euler(0, f.phase * 57, 0)); flights.RemoveAt(i); continue; }
                float up = Mathf.Sin(f.t * Mathf.PI), s = f.t * 9 + f.phase; var p = Vector3.Lerp(f.a, f.b, f.t * f.t * (3 - 2 * f.t)); p.y += up * f.h; p += new Vector3(Mathf.Cos(s), Mathf.Sin(s * 1.7f) * .4f, Mathf.Sin(s)) * (up * 1.3f);
                tr.SetPositionAndRotation(p, Quaternion.Euler(s * 80, s * 130, s * 55));
            }
        }
        void ClearWeather() { flights.Clear(); skyEvent = -1; loose = false; blown = 0; gust = 3; }

        void SkyEvents(int id, Action<int, string, string, string, string> Who, Action<string, string, int, Func<string>, bool> Opt)
        {
            switch (id)
            {
                case EvFirtina:
                    Who(10, Uncle ? "Ali dayı" : "Okul görevlisi", "Temizlik görevlisi", "Fırtına çıktı", "\"Müdürüm rüzgâr çöpleri havaya kaldırıyor, poşet kafama yapıştı! Bahçedeki kutuları bağlamazsak onlar da uçar.\"");
                    Opt("Kutuları bağla, bahçeyi topla", "Kutular uçmaz, yerdeki 25 çöp toplanır", 500, () => { int n = 0; for (int i = litter.Count - 1; i >= 0 && n < 25; i--) if (map.zones[litter[i].zone].Outdoor) { RemoveLitter(litter[i]); n++; } return "Halatlar gerildi, kapaklar kapandı. Rüzgâr geri kalanıyla uğraşsın."; }, true);
                    Opt("Kutuları içeri alalım", "Kutular uçmaz, bugün %15 daha çok çöp", 0, () => { AddEffect("Kutular içeride", 1, 1.15f); return "Kutular koridora dizildi. Dar oldu ama hiçbiri devrilmedi."; }, true);
                    Opt("Bir şey olmaz", "Bahçedeki kutulardaki çöpler savrulur", 0, () => { loose = true; return "Oldu. İlk kapak kırmızı çatının üstünden geçti."; }, true); if (Random.value < .6f && !later.Exists(x => x.id == EvAgac)) later.Add(new Later { id = EvAgac, day = day + 1 }); break;
                case EvAgac:
                    Who(3, "Kerem Bey", "Belediye görevlisi", "Fırtına bir ağacı devirdi", "\"Dün geceki rüzgâr yol kenarındaki yaşlı çınarı yatırmış. Kimseye bir şey olmadı. Gövdesini biz mi alalım, siz mi değerlendirirsiniz?\"");
                    Opt("Atölye bank yapsın", "Alışkanlık ve bilgi artar", 400, () => { Teach(.02f, .04f); return "Çınardan üç bank çıktı. En eski halkanın yanına okulun açılış yılını yazdılar."; }, true);
                    Opt("Kompost yapalım", "Depoya 30 kg organik atık", 0, () => { AddStock((int)Waste.Organik, Mathf.Clamp(StorageLeft, 0, 30)); return "Dallar parçalandı, yapraklar yığına karıştı. Bahar toprağı hazır."; }, true);
                    Opt("Belediye götürsün", "+600 ₺ odun bedeli", 0, () => { Money(600, "Olaylar"); return "Kamyon çınarı aldı. Yerinde güneşli bir boşluk kaldı."; }, true); break;
                case EvKar:
                    Who(4, "Elif", "10. sınıf öğrencisi", "Kar yağıyor!", "\"Hocam bakın lapa lapa! Bütün sınıf cama yapıştı, kimse ders dinlemiyor zaten. Teneffüste çıksak?\"");
                    Opt("Kartopu molası", "Herkes bahçeye çıkar, alışkanlık artar, bugün %15 daha çok çöp", 0, () => { snowPlay = true; AddEffect("Kartopu molası", 1, 1.15f); Teach(0, .025f); return "9'lar 12'leri köşeye sıkıştırdı. Bunu yıllarca anlatacaklar."; }, true);
                    Opt("Kardan adam yarışması", "Herkes bahçeye çıkar, atık malzemeyle süslenir, bilgi artar", 350, () => { snowPlay = true; Teach(.04f, .01f); return "Birinci, pet şişe düğmeli ve kaset gözlü bir kardan robot oldu."; }, true);
                    Opt("Hasta olurlar, içeride kalsınlar", "Bugün %10 daha az çöp", 0, () => { indoor = 1; AddEffect("Karda içeride", 1, .9f); return "Camlara burunlar dayandı. Selma Hoca haklıydı ama kimse mutlu değil."; }, true); break;
                case EvTipi:
                    Who(1, "Selma Hoca", "Müdür yardımcısı", "Tipi bastırdı", "\"Göz gözü görmüyor. Servisler yavaşlamış, veliler arıyor. Günü nasıl bitirelim?\"");
                    Opt("Kantinden sıcak çorba dağıt", "Alışkanlık artar, bugün %10 daha çok organik çöp", 600, () => { AddEffect("Çorba günü", 1, 1.1f); Teach(.01f, .04f); return "Recep Usta kazanı kaynattı. Kâseler yıkandı, tek bir karton bardak çıkmadı."; }, true);
                    Opt("Dersleri hafiflet", "Bugün %35 daha az çöp, araştırma %30 yavaşlar", 0, () => { AddEffect("Tipi günü", 1, .65f, work: .7f); return "Öğrenciler kitaplıkta kaldı. Okul uzun zamandır bu kadar sessiz olmamıştı."; }, true);
                    Opt("Program aynen sürsün", "Hiçbir şey değişmez", 0, () => "Zil her zamanki gibi çaldı. Dışarıda dünya beyazdı.", true); break;
                case EvDam:
                    Who(11, Huseyin ? "Hüseyin" : "Okul görevlisi", "Temizlik görevlisi", "Çatı damlatıyor", "\"Spor salonunun köşesinden su iniyor müdürüm. Altına kova koydum ama yağmur dinmezse kova yetmez.\"");
                    Opt("Çatıyı onart", "Sorun biter", 900, () => "Usta iki kiremit değiştirdi. Salon kuru, Hüseyin'in yüzü güldü.", true);
                    Opt("Yağmur suyunu biriktirelim", "Bilgi ve alışkanlık artar", 500, () => { Teach(.03f, .03f); return "Oluklar bir varile bağlandı. Bahçe artık şebeke suyu içmiyor."; }, true);
                    Opt("Kovayla idare et", "Spor salonuna 12 çöp dağılır", 0, () => { Scatter("Spor Salonu", 12); return "Kova doldu, sonra taştı. Eski pankartlar hamur oldu."; }, true); break;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SifirAtik
{
    public class EventOption { public string text, effect; public int cost; public bool can = true; public Func<string> run; }
    public class SchoolEvent { public int id, look; public string who, role, title, story; public readonly List<EventOption> options = new(); }
    /// <summary>Birkaç gün süren etki. Çarpanlar 1 ise o konuya dokunmaz.</summary>
    [Serializable] public class Effect { public string name; public int last; public float waste = 1, price = 1, work = 1; }
    [Serializable] public class Later { public int id, day; }

    /// <summary>Seçimli okul olayları: günde en çok bir tane, hepsinin bedava bir seçeneği vardır.</summary>
    public partial class Game
    {
        public const int EvIndirim = 0, EvYagmur = 1, EvHasta = 2, EvDenetim = 3, EvBardak = 4, EvKulup = 5, EvTop = 6, EvHurdaci = 7, EvGazeteci = 8, EvSinav = 9, EvVeli = 10, EvSponsor = 11, EvVeliDonus = 12, EvLig = 13, EvYarisma = 14, EvYeniYil = 15;
        /// <summary>Olayın gelebileceği saat aralığı (dakika). Sıra yukarıdaki numaralarla aynı.</summary>
        static readonly (int from, int to)[] EvTime = { (690, 710), (575, 590), (505, 515), (800, 830), (765, 785), (805, 825), (620, 635), (900, 930), (655, 675), (530, 550), (510, 520), (675, 700), (840, 860), (485, 485), (720, 740), (480, 480),
            (505, 530), (610, 640), (660, 690), (560, 600), (730, 760), (815, 840), (850, 880), (780, 800), (640, 670), (525, 560), (495, 510), (545, 570), (735, 765),
            (500, 1000), (500, 520), (500, 1000), (500, 1000), (500, 1000), (500, 1000), (500, 1000), (500, 1000),
            (560, 600), (640, 680), (700, 730), (520, 540), (800, 830), (505, 520), (505, 520), (660, 690) }; // hava olayları: Game.Weather.cs
        [NonSerialized] public int evId = -1, indoor; [NonSerialized] public float evMinute; bool forced;
        public readonly List<Effect> effects = new(); readonly List<Later> later = new(); readonly List<int> recent = new();
        public event Action<SchoolEvent> OnEvent;
        float Mul(Func<Effect, float> f) { float m = 1; foreach (var e in effects) m *= f(e); return m; }
        public float WasteRate => wasteOff ? 0 : wasteMul * Mul(e => e.waste) * PolicyWaste * Pace.Waste(YearDay);
        /// <summary>Olay çöpü çarpanını tam sayıya çevirir: 1,5 ise bazen 1 bazen 2.</summary>
        public int WasteCount(float n) { n *= WasteRate; return Mathf.FloorToInt(n) + (Random.value < n % 1 ? 1 : 0); }

        void Schedule(int id) { evId = id; evMinute = Random.Range(EvTime[id].from, EvTime[id].to); }
        bool Fits(int id) => id switch
        {
            EvHasta => collectors.FindAll(c => !c.robot && !c.temp).Count >= 2, EvHurdaci => stock[1] + stock[3] >= 20, EvVeli => litter.Count >= 40, EvSponsor => robotsBuilt > 0 || Has(Tech.Robot), EvVeliDonus or EvSinav or EvLig or EvYarisma or EvYeniYil or EvYagmur or >= EvFirtina and < EvTedarik or >= EvVeliGunu => false, EvTedarik => !effects.Exists(x => x.name.StartsWith("Kantin")), EvBagis => itibar >= 45, EvDenetim => day > 5,
            EvBardak => !effects.Exists(e => e.name.Contains("bardak") || e.name.Contains("Matara")),
            EvKesinti => Robots > 0 || Array.Exists(teams, t => t.Busy), EvAli => Uncle, EvTel => MixedTotal >= 10, _ => true
        };
        void DrawEvent(float after = 0)
        {
            evId = -1; var l = new List<int>(); for (int i = 0; i < EvTime.Length; i++) if (!recent.Contains(i) && EvTime[i].from > after && Fits(i) && !later.Exists(x => x.id == i)) l.Add(i);
            if (l.Count > 0) Schedule(l[Random.Range(0, l.Count)]);
        }
        /// <summary>Yeni gün: biten etkiler kalkar, çalışanlar döner, günün olayı seçilir.</summary>
        void NewDayEvents()
        {
            effects.RemoveAll(e => e.last < day); indoor = 0; forced = false; WeatherMorning();
            foreach (var c in collectors.FindAll(c => c.temp)) { c.DropInto(this); Fire(c); }
            foreach (var c in collectors) if (c.away) c.Return();
            int due = later.FindIndex(x => x.day <= day); if (Holiday) evId = -1; else if (Special is { eventId: >= 0 } s && s.day == YearDay && !Decided(s.eventId)) { Schedule(s.eventId); forced = true; } else if (due >= 0) { Schedule(later[due].id); forced = true; later.RemoveAt(due); }
            else if (day == 2) Schedule(EvIndirim); else if (Random.value < .5f) DrawEvent(); else evId = -1;
        }
        void TickEvent()
        {
            if (TickSkyEvent()) return;
            if (yearDue && minute >= 480) { yearDue = false; FireEvent(EvYeniYil); return; } if (leagueDue && minute >= 485) { leagueDue = false; FireEvent(EvLig); return; }
            if (evId < 0 || minute < evMinute) return; int id = evId; evId = -1;
            if (!forced && !Fits(id)) { DrawEvent(minute); return; }
            FireEvent(id);
        }
        public void FireEvent(int id)
        {
            if (id < EvLig || id > EvYeniYil) { recent.Remove(id); recent.Add(id); } if (recent.Count > 18) recent.RemoveAt(0);
            var e = MakeEvent(id); forced = false; blocked = true; Sfx.Play(true); OnEvent?.Invoke(e);
        }
        /// <summary>Seçimi uygular, sonucu anlatan yazıyı döndürür. Para yetmezse null.</summary>
        public string Choose(EventOption o) { if (!o.can || o.cost > 0 && !Pay(o.cost, "Olaylar")) return null; var s = o.run(); version++; return s; }

        public void AddEffect(string name, int days, float waste = 1, float price = 1, float work = 1) => effects.Add(new Effect { name = name, last = day + days - 1, waste = waste, price = price, work = work });
        void Teach(float k, float h) { foreach (var s in students) s.Learn(k, h); }
        int PickUp(int n) { n = Mathf.Min(n, litter.Count); for (int i = 0; i < n; i++) RemoveLitter(litter[^1]); return n; }
        void Rain(int mode) => indoor = mode;

        SchoolEvent MakeEvent(int id)
        {
            var e = new SchoolEvent { id = id };
            void Who(int look, string who, string role, string title, string story) { e.look = look; e.who = who; e.role = role; e.title = title; e.story = story; }
            void Opt(string text, string effect, int cost, Func<string> run, bool can = true) => e.options.Add(new EventOption { text = text, effect = effect, cost = cost, run = run, can = can });
            switch (id)
            {
                case EvIndirim:
                    Who(0, "Recep Usta", "Kantinci", "Kantinde indirim günü", "\"Öğle arasında tostla ayranı yarı fiyatına vereyim diyorum. Kuyruk kapıya dayanır, sana da kazançtan pay veririm. Ama ambalajı bol olur, haberin olsun.\"");
                    Opt("İndirime izin ver", "+1.200 ₺, bugün %60 daha çok çöp", 0, () => { Money(1200, "Olaylar"); AddEffect("Kantinde indirim", 1, 1.6f); return "Haber iki dakikada bütün okula yayıldı. Ekibini öğle arasından önce kantine yollamanda fayda var."; });
                    Opt("Yıkanabilir bardak ve tabakla yapsın", "Bugün %10 daha çok çöp, alışkanlık biraz artar", 600, () => { AddEffect("Bardaklı indirim", 1, 1.1f); Teach(.01f, .03f); return "Recep Usta önce söylendi, sonra bulaşıkların başına geçti. Öğrenciler bardakları kendileri geri getiriyor."; });
                    Opt("İzin verme", "Hiçbir şey değişmez", 0, () => "Recep Usta omuz silkti: \"Sen bilirsin müdürüm.\""); break;
                case EvYagmur:
                    Who(1, "Selma Hoca", "Müdür yardımcısı", "Sağanak yağmur başladı", "\"Bahçe göle döndü, kimse dışarı çıkamaz. Teneffüslerde bütün okul içeride olacak. Öğrencileri nereye alalım?\"");
                    Opt("Koridorlarda dursunlar", "Bugün %25 daha çok çöp, hepsi bina içinde", 0, () => { Rain(1); AddEffect("Yağmurlu gün", 1, 1.25f); return "Koridorlar doldu taştı. Bahçedeki görevlileri içeri almayı düşünebilirsin."; });
                    Opt("Spor salonunu aç", "Çöp artmaz, öğrenciler salona dağılır", 500, () => { Rain(2); return "Salonda iki pota arasında turnuva başladı bile. Çöpün çoğu artık salonda birikecek."; });
                    Opt("Sınıflarda sıfır atık filmi göster", "Bugün %20 daha az çöp, bilgi artar", 900, () => { Rain(1); AddEffect("Film günü", 1, .8f); Teach(.04f, .01f); return "Okyanustaki plastik adası sahnesinde sınıflar sessizleşti. Çıkışta herkes onu konuşuyordu."; }); break;
                case EvHasta:
                    var team = collectors.FindAll(c => !c.robot && !c.temp && !c.away); var w = team[Random.Range(0, team.Count)];
                    Who(w.title == "Ali dayı" ? 10 : w.title == "Hüseyin" ? 11 : 2, w.title, "Temizlik görevlisi", "Ekipten biri hastalandı", "\"Kusura bakmayın, sabahtan beri ateşim var. İsterseniz çalışırım ama pek verimli olamam.\"");
                    Opt("Ücretli izin ver", $"{w.title} bugün yok, dönünce daha istekli (+0,05 beceri)", 0, () => { w.skill += .05f; w.SendHome(); return $"{w.title} evine gitti. Yarın sabah işinin başında."; });
                    Opt("Yerine günlük işçi çağır", "İzin verirsin, işi bugün başkası yapar", 700, () =>
                    {
                        w.skill += .05f; w.SendHome(); var t = AddCollector(new Candidate { name = "Günlük işçi", skill = .95f, look = Random.Range(0, 12) }); t.temp = true; t.area = w.area; t.duty = w.duty;
                        return $"{w.title} dinleniyor. Günlük işçi onun bölgesinde çalışmaya başladı, akşam ayrılacak.";
                    });
                    Opt("Çalışmaya devam etsin", $"{w.title} kalır ama kalıcı olarak yavaşlar (-0,10 beceri)", 0, () => { w.skill = Mathf.Max(.5f, w.skill - .1f); return $"{w.title} sesini çıkarmadan arabasını aldı. Ekip bunu fark etti."; }); break;
                case EvDenetim:
                    string Check()
                    {
                        float c = Clean; if (c >= 85) { Money(3500, "Olaylar"); return $"Temizlik %{c:0}. Kerem Bey defterine uzun uzun yazdı: \"Bu okulu örnek göstereceğim.\" Okula 3.500 ₺ destek çıktı."; }
                        if (c >= 65) { Money(1000, "Olaylar"); return $"Temizlik %{c:0}. \"Fena değil, daha iyisini de görürüz.\" Okula 1.000 ₺ destek çıktı."; }
                        Money(-1500, "Olaylar"); return $"Temizlik %{c:0}. Kerem Bey yerdeki çöpleri tek tek fotoğrafladı. 1.500 ₺ ceza kesildi.";
                    }
                    Who(3, "Kerem Bey", "Belediye denetçisi", forced ? "Denetçi geri geldi" : "Habersiz denetim", (forced ? "\"Söz verdiğim gibi döndüm. Bu sefer erteleme yok, okulu gezelim.\"" : "\"İyi günler. Sıfır atık denetimi için geldim, önceden haber vermiyoruz. Okulu birlikte gezelim mi?\"") + $"\n\nŞu anki temizlik: %{Clean:0}. Ödül için en az %65, büyük ödül için %85 gerekli.");
                    Opt("Kapıları aç", "%85 ve üstü +3.500 ₺, %65 ve üstü +1.000 ₺, altı -1.500 ₺", 0, Check);
                    Opt("Çay ısmarla, bu arada ekip temizlesin", "Denetimden önce 40 çöp toplanır", 900, () => { PickUp(40); return "Çay iki kez tazelendi, o arada bahçe pırıl pırıl oldu. " + Check(); });
                    if (!forced) Opt("Başka gün gelmesini iste", "2 gün sonra yine gelir, o zaman ertelenemez", 0, () => { later.Add(new Later { id = EvDenetim, day = day + 2 }); return "Kerem Bey takvimine baktı: \"İki gün sonra buradayım.\""; }); break;
                case EvBardak:
                    int luck = Mathf.RoundToInt(Mathf.Clamp(Habit * 100 + 15, 20, 95));
                    Who(0, "Recep Usta", "Kantinci", "Plastik bardaklar bitti", "\"Toptancı yeni parti plastik bardak getirecek. Yoksa artık başka bir şeye mi geçsek? Karar senin ama masrafı da senin.\"");
                    Opt("Cam bardak ve makine al", "10 gün boyunca %20 daha az çöp", 2500, () => { AddEffect("Cam bardak", 10, .8f); return "İlk gün üç bardak kırıldı, ikinci gün hiç. Kantinin çöp kutusu artık öğlene kadar dolmuyor."; });
                    Opt("Herkes matarasını getirsin", $"%{luck} ihtimalle 5 gün %15 daha az çöp (alışkanlığa bağlı)", 0, () => { if (Random.Range(0, 100) < luck) { AddEffect("Matara kampanyası", 5, .85f); return "Tuttu! Koridorda matara markaları yarışıyor, plastik bardak isteyen azaldı."; } return "İlk gün on kişi matara getirdi, ikinci gün üç. Alışkanlık daha yerleşmemiş, Recep Usta plastik bardağa döndü."; });
                    Opt("Plastik bardakla devam", "Hiçbir şey değişmez", 0, () => "Kamyonet geldi, koliler indi. Her şey eskisi gibi."); break;
                case EvKulup:
                    Who(4, "Elif", "10. sınıf öğrencisi", "Bir öğrencinin fikri var", "\"Arkadaşlarla sıfır atık kulübü kurmak istiyoruz. Teneffüslerde kutuların başında durup hangisi nereye atılır anlatırız. Bize yardım eder misiniz?\"");
                    Opt("Yelek, afiş ve malzeme al", "Bilgi ve alışkanlık artar", 1200, () => { Teach(.05f, .06f); return "Yeşil yelekli on iki öğrenci teneffüste kutuların başındaydı. Şakalaşan da oldu, dinleyen de."; });
                    Opt("Boş bir oda ver, gerisini kendileri yapsın", "Bilgi ve alışkanlık biraz artar", 0, () => { Teach(.02f, .02f); return "Odayı bir günde boyadılar. İlk afişte küçük bir yazım hatası var ama kimse umursamıyor."; });
                    Opt("Önce dersler", "Alışkanlık biraz azalır", 0, () => { foreach (var s in students) s.habit *= .97f; return "Elif \"Peki hocam\" deyip çıktı. Konu koridorda hızla yayıldı."; }); break;
                case EvTop:
                    int yard = map.zones.FindIndex(z => z.name == "Avlu"); for (int i = 0; i < 24; i++) AddLitter((Waste)Random.Range(0, 5), yard, map.zones[yard].RandomPoint(3));
                    Who(5, "Burak", "11. sınıf öğrencisi", "Top kutuyu devirdi", "\"Hocam yemin ederim bilerek olmadı! Voleyi vurdum, top direkten döndü, kutu da yerle bir oldu.\"\n\nAvluya 24 parça çöp saçıldı.");
                    Opt("Burak ve arkadaşları toplasın", "18 parça toplanır, alışkanlık biraz artar", 0, () => { PickUp(18); Teach(0, .015f); return "Söylene söylene topladılar, sonunda kim daha çok topladı diye iddiaya girdiler."; });
                    Opt("Kutuları yere sabitlet", "Hepsi hemen toplanır, ekip oyalanmaz", 500, () => { PickUp(24); return "Usta kutuları dübelledi, ortalık da toplandı. Burak rahat bir nefes aldı."; });
                    Opt("Temizlik ekibine bırak", "24 parça çöp ekibini bekler", 0, () => "Burak topunu alıp sessizce uzaklaştı. İş ekibine kaldı."); break;
                case EvHurdaci:
                    int kg = stock[1] + stock[3]; float worth = stock[1] * UnitPrice(1) + stock[3] * UnitPrice(3);
                    void SellTo(float m) { Money(worth * m, "Geri dönüşüm satışı"); saleTotal += worth * m; totalSales += worth * m; stock[1] = stock[3] = 0; quality[1] = quality[3] = 1; }
                    Who(6, "Cemal Abi", "Hurdacı", "Kapıda bir hurdacı var", $"\"Metalle plastiği bana ver, fabrikadan çok öderim. Fiş, belge falan uğraşmayalım ama.\"\n\nDepoda {kg} kg metal ve plastik var, bugünkü değeri {Data.TL(worth)}.");
                    Opt("Belgesiz sat", $"+{Data.TL(worth * 1.4f)}, {kg} kg geri kazanım kaydından silinir", 0, () => { SellTo(1.4f); recycledKg = Mathf.Max(0, recycledKg - kg); return "Para peşin geldi. Ama atığın nereye gittiğini kimse bilmiyor, belge için de sayılmıyor."; });
                    Opt("Belgeli satış için pazarlık et", $"%50 ihtimalle +{Data.TL(worth * 1.2f)}, olmazsa çekip gider", 0, () => { if (Random.value < .5f) { SellTo(1.2f); return "Cemal Abi biraz düşündü, sonra fatura defterini çıkardı. Hem kazançlı hem kayıtlı."; } return "\"Benim işim belgeyle olmaz\" dedi, kamyonetine bindi. Atıklar depoda duruyor."; });
                    Opt("Geri çevir", "Hiçbir şey değişmez", 0, () => "Cemal Abi kartını bıraktı: \"Fikrin değişirse ararsın.\""); break;
                case EvGazeteci:
                    Who(7, "Deniz Hanım", "Yerel gazete muhabiri", "Gazeteci okulu merak ediyor", $"\"Çöpten para kazanan bir okul olduğunu duydum. Kısa bir haber yapmak istiyorum, beni gezdirir misiniz?\"\n\nŞu anki temizlik: %{Clean:0}. Üretilen robot: {robotsBuilt}.");
                    Opt("Okulu gezdir", "Temizlik %75 ve üstüyse +2.500 ₺ bağış, altındaysa alışkanlık düşer", 0, () => { if (Clean >= 75) { Money(2500, "Olaylar"); return "Haber ilk sayfaya çıktı. Mezunlardan 2.500 ₺ bağış geldi."; } foreach (var s in students) s.habit *= .96f; return "Fotoğrafın arka planında yerdeki çöpler görünüyor. Öğrencilerin morali bozuldu."; });
                    Opt("Robotları göster", robotsBuilt > 0 ? "+1.500 ₺ bağış, 2 gün araştırma %20 hızlanır" : "Önce bir robot üretmelisin", 0, () => { Money(1500, "Olaylar"); AddEffect("Takımların keyfi yerinde", 2, work: 1.2f); return "Robot tam fotoğraf çekilirken Deniz Hanım'ın kalemini de çöp sanıp topladı. Haberin başlığı hazır."; }, robotsBuilt > 0);
                    Opt("Şimdi uygun değil", "Hiçbir şey değişmez", 0, () => "Deniz Hanım teşekkür edip ayrıldı."); break;
                case EvSinav:
                    Who(1, "Selma Hoca", "Müdür yardımcısı", "Sınav haftası kâğıtları", "\"Eski sınav kâğıtları ve fotokopiler dolapları doldurdu. 80 kilo kadar var, bugün hepsini çıkarıyoruz. Nasıl toplayalım?\"");
                    Opt("Ayrı kolilere koydur", "Depoya 80 kg temiz kâğıt girer", 300, () => { AddStock(0, Mathf.Min(80, StorageLeft), Data.CleanBonus); return "Koliler mavi etiketle depoya indi. Alıcı temiz kâğıda daha çok ödüyor."; });
                    Opt("Çöpe karışsın, biz ayırırız", "Depoya 80 kg karışık atık girer", 0, () => { mixed[0] += Mathf.Clamp(StorageLeft, 0, 80); return "Torbalar atık merkezine yığıldı. Ayrıştırma bandına epey iş çıktı."; });
                    Opt("Arka yüzleri müsvedde olsun", "Depoya 30 kg karışık atık girer, bilgi biraz artar", 0, () => { mixed[0] += Mathf.Clamp(StorageLeft, 0, 30); Teach(.02f, .01f); return "Her sınıfa bir müsvedde kutusu kondu. En iyi atık, hiç çıkmayan atık."; }); break;
                case EvVeli:
                    Who(8, "Nermin Hanım", "Okul aile birliği başkanı", "Veliler şikâyetçi", $"\"Çocuğumu bırakırken yerlerdeki çöpleri gördüm. Bu okul sıfır atık okulu değil miydi?\"\n\nŞu an yerde {litter.Count} parça çöp var.");
                    Opt("Hemen temizlik ekibi tut", "60 parça çöp toplanır", 1000, () => $"Dışarıdan gelen ekip {PickUp(60)} parça çöp topladı. Nermin Hanım başıyla onayladı.");
                    Opt("Söz ver: iki güne düzelecek", "2 gün sonra temizlik %80 altındaysa -2.000 ₺, üstündeyse +2.000 ₺", 0, () => { later.Add(new Later { id = EvVeliDonus, day = day + 2 }); return "\"İki gün sonra geleceğim\" dedi. Sesinden şaka yapmadığı belli."; });
                    Opt("Velileri de temizliğe çağır", "25 parça çöp toplanır, alışkanlık biraz artar, okul 400 ₺ ikram verir", 400, () => { int n = PickUp(25); Teach(0, .02f); return $"Yirmi veli geldi, {n} parça çöp toplandı. Çocuklar annelerinin yanında yere bir şey atamadı."; }); break;
                case EvVeliDonus:
                    Who(8, "Nermin Hanım", "Okul aile birliği başkanı", "Nermin Hanım sözünü soruyor", $"\"İki gün önce düzelecek demiştiniz. Bakalım.\"\n\nŞu anki temizlik: %{Clean:0}. Sözün %80 idi.");
                    Opt("Birlikte gezin", "%80 ve üstü +2.000 ₺, altı -2.000 ₺", 0, () => { if (Clean >= 80) { Money(2000, "Olaylar"); return "\"Sözünüzü tutmuşsunuz.\" Aile birliği okula 2.000 ₺ bağışladı."; } Money(-2000, "Olaylar"); return "Nermin Hanım başını salladı. Aile birliği bu ayki 2.000 ₺ desteğini geri çekti."; });
                    Opt("Önce son bir temizlik yaptır", "Gezmeden önce 40 çöp toplanır", 800, () => { PickUp(40); if (Clean >= 80) { Money(2000, "Olaylar"); return "Tam zamanında yetişti. Aile birliği okula 2.000 ₺ bağışladı."; } Money(-2000, "Olaylar"); return "Son dakika temizliği yetmedi. Aile birliği 2.000 ₺ desteğini geri çekti."; }); break;
                case EvSponsor:
                    Who(9, "Tolga Bey", "Teknoloji şirketi temsilcisi", "Robotlara sponsor", "\"Takımlarınızın işini çok beğendik. Destek olmak isteriz, karşılığında robotlar birkaç gün fuarımızda sergilensin.\"");
                    Opt("Para desteğini al", "+4.000 ₺, 3 gün boyunca araştırma %30 yavaşlar", 0, () => { Money(4000, "Olaylar"); AddEffect("Takımlar fuarda", 3, work: .7f); return "Takımlar fuar standını kurdu. Akşamları yorgun ama mutlu dönüyorlar."; });
                    Opt("Para yerine malzeme iste", "Depoya 20 kg metal ve 20 kg plastik", 0, () => { int half = Mathf.Clamp(StorageLeft / 2, 0, 20); stock[3] += half; stock[1] += half; return $"Bir kutu dolusu parça geldi: {half} kg metal, {half} kg plastik. Robot üretiminde işine yarar."; });
                    Opt("Kibarca reddet", "Hiçbir şey değişmez", 0, () => "Tolga Bey \"Teklifimiz açık\" deyip kartını bıraktı."); break;
                case EvLig:
                    var rank = Ranking(); if (champion < 0) champion = rank[0]; int first = champion, last = rank[^1]; float mul = Has(Tech.Yaris) ? 2 : 1; string fn = ClassName(first), ln = ClassName(last);
                    void Class(int c, float k, float h) { foreach (var s in students) if (s.classNo == c) s.Learn(k * mul, h * mul); }
                    Who(4, fn, "haftanın sınıfı", $"Ligin birincisi {fn}", $"Bu hafta attıkları her 100 çöpün {Score(first) * 100:0} tanesi doğru kutuya gitti. Kupa bir hafta onların sınıfında duracak.\n\nSonuncu {ln}, doğru oranı %{Score(last) * 100:0}."); LeagueReset();
                    Opt("Sınıfı sinemaya götür", $"{fn} alışkanlığı çok artar, diğer sınıflar özenir", 900, () => { Class(first, .05f, .25f); Teach(0, .015f); return $"{fn} filmi konuşa konuşa döndü. Yan sınıflar gelecek haftanın hesabını yapmaya başladı."; });
                    Opt($"Parayı {ln} için atölyeye harca", $"{ln} bilgisi çok artar", 700, () => { Class(last, .3f, .1f); return $"{ln} bir öğleden sonrayı kutuların başında geçirdi. Artık hangisi nereye biliyorlar."; });
                    Opt("Kupa ve alkış yeter", $"{fn} alışkanlığı biraz artar", 0, () => { Class(first, 0, .08f); return "Bayrak töreninde kupayı kaldırdılar. Alkış uzun sürdü."; }); break;
                case EvYarisma:
                    Who(9, "Tolga Bey", "Yarışma jürisi", "Robot Yarışması", robotsBuilt > 0 ? "\"Salon dolu, saha hazır. Hangi takımınız sahaya çıkıyor?\"" : "\"Sahaya çıkacak bir robotunuz yok sanırım. Yine de izlemeye gelin, seneye yarışırsınız.\"");
                    for (int i = 0; i < 2 && robotsBuilt > 0; i++)
                    {
                        var tm = teams[i]; int no = i; var best = collectors.FindAll(c => c.robot && c.team == no); int part = 0; foreach (var b in best) part = Mathf.Max(part, (b.spec.body == 1 ? 0 : 1) + (b.spec.mouth == 0 ? 0 : 1) + (b.spec.bat == 1 ? 0 : 1));
                        int ch = Mathf.Min(90, 20 + tm.Level * 8 + part * 5 + (Has(Tech.Goruntu) ? 8 : 0) + (Has(Tech.RobotKol) ? 8 : 0) + (Has(Tech.Suru) ? 8 : 0));
                        Opt(tm.name, best.Count == 0 ? "Bu takımın kendi robotu yok" : $"%{ch} ihtimalle birincilik ve +8.000 ₺, yoksa +1.500 ₺ ve deneyim", 0, () => { bool win = Random.Range(0, 100) < ch; Money(win ? 8000 : 1500, "Robot Yarışması"); Gain(tm, win ? 5 : 3); return win ? $"Son on saniyede öne geçtiler! {tm.name} birinci oldu, okula 8.000 ₺ ödül geldi." : "Finalde bir tekerlek gevşedi. Birincilik kaçtı ama 1.500 ₺ katılım ödülü ve bir dolu fikirle döndüler."; }, best.Count > 0);
                    }
                    Opt("Bu yıl izleyelim", "Takımlar küçük bir deneyim kazanır", 0, () => { foreach (var tm in teams) Gain(tm, 1); return "Tribünden notlar aldılar. Seneye için defter doldu."; }); break;
                case EvYeniYil:
                    Who(1, "Selma Hoca", "Müdür yardımcısı", $"{Year}. öğretim yılı başladı", "\"12'leri uğurladık, herkes bir üst sınıfa geçti. Yeni gelen 9'lar okulun atık düzenini hiç bilmiyor. Onları nasıl karşılayalım?\"");
                    Opt("Tanıtım günü düzenle", "9. sınıfların bilgisi ve alışkanlığı çok artar", 2000, () => { foreach (var s in students) if (s.classNo % 4 == 0) s.Learn(.35f, .3f); return "Yeni öğrenciler atık merkezini gezdi, ilk çöplerini kendileri ayırdı."; });
                    Opt("Üst sınıflar anlatsın", "Bilinç yükseldikçe 9'lar daha çok öğrenir", 0, () => { float a = Awareness; foreach (var s in students) if (s.classNo % 4 == 0) s.Learn(.3f * a, .3f * a); return a > .5f ? "Üst sınıflar işi biliyordu, 9'lara güzelce anlattılar." : "Üst sınıfların kendisi de pek bilmiyordu. 9'ların kafası biraz karıştı."; }); break;
                case >= EvTedarik: NewEvents(id, Who, Opt); break;
                case >= EvFirtina: SkyEvents(id, Who, Opt); break;
                default: MoreEvents(id, Who, Opt); break;
            }
            return e;
        }
    }
}

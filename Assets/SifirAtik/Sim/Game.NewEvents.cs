using System;
using SifirAtik.Contracts;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SifirAtik
{
    /// <summary>Okul yılının dönüm noktaları ve yeni gündelik olaylar. Numaralar kayıtta kullanılır, yeni olayı sona ekle.</summary>
    public partial class Game
    {
        public const int EvTedarik = 37, EvBoya = 38, EvBagis = 39, EvVeliGunu = 40, EvMufettis = 41, EvKantinKarar = 42, EvSozlesme = 43, EvKonferans = 44;
        /// <summary>Kalıcı karar bir kez verilir; sonraki yıllarda yeniden sorulmaz.</summary>
        bool Decided(int ev) => ev == EvKantinKarar && policy[0] != 0 || ev == EvSozlesme && policy[1] != 0;
        void Spread(float v) { for (int i = 0; i < map.zones.Count; i++) if (!map.zones[i].Outdoor) odor.Add(i, v); }

        void NewEvents(int id, Action<int, string, string, string, string> Who, Action<string, string, int, Func<string>, bool> Opt)
        {
            switch (id)
            {
                case EvTedarik:
                    Who(0, "Recep Usta", "Kantin işletmecisi", "Kantine mal gelmedi", "\"Müdürüm toptancı yolda kaldı. Elimde ambalajlı bisküviden başka bir şey yok. Öğlene ne çıkaracağım?\"");
                    Opt("Yerel fırınla anlaş", "3 gün %12 daha az çöp, moral artar", 800, () => { AddEffect("Kantinde fırın günü", 3, .88f); Mood(4); return "Simitler kâğıtsız, sıcak geldi. Kimse bisküviyi sormadı."; }, true);
                    Opt("Ambalajlı ürün sat", "+900 ₺, 2 gün %20 daha çok çöp", 0, () => { Money(900, "Olaylar"); AddEffect("Kantinde ambalaj", 2, 1.2f); return "Kasa doldu, kutular da."; }, true);
                    Opt("Bugün evden getirsinler", "Alışkanlık artar, moral düşer", 0, () => { Teach(0, .03f); Mood(-3); return "Saklama kapları çıktı. En çok annelerin dolması konuşuldu."; }, true); break;
                case EvBoya:
                    Who(6, "Orhan Bey", "Boya ustası", "Koridorlar boyanacak", "\"Duvarlar dökülmüş. İki günde bitiririm ama kokusu biraz kalır. Hafta sonu yaparsam fark isterim.\"");
                    Opt("Kokusuz boyayla yap", "İtibar ve moral artar", 1600, () => { Rep(4); Mood(4); return "Koridorlar aydınlandı. Boya tenekeleri metal kutusuna gitti."; }, true);
                    Opt("Ucuz boyayla yap", "İtibar artar, okul içinde koku yayılır", 600, () => { Rep(3); Spread(18); return "Renk güzel oldu. Pencereler iki gün açık kaldı."; }, true);
                    Opt("Resim kulübü boyasın", "Moral artar, koridorlara 15 çöp yayılır", 0, () => { Mood(6); var l = map.All(ZoneKind.Koridor); for (int i = 0; i < 15; i++) { int z = l[Random.Range(0, l.Count)]; AddLitter(i % 2 == 0 ? Waste.Genel : Waste.Plastik, z, map.zones[z].RandomPoint(1)); } return "Duvarda dev bir ağaç var artık. Yaprakları el izi."; }, true); break;
                case EvBagis:
                    Who(8, "Nilgün Hanım", "Mezunlar derneği başkanı", "Bağış teklifi", "\"Okulun adını duyuyoruz, gurur duyduk. Dernek olarak destek olmak isteriz. Nereye harcansın?\"");
                    Opt("Robot takımlarına", "Araştırma 4 gün %30 hızlanır", 0, () => { AddEffect("Mezun desteği", 4, work: 1.3f); return "Atölyeye yeni bir matkap seti geldi, kutusu bile sökülüp ayrıldı."; }, true);
                    Opt("Kulüplere", "Bütün aktif kulüpler canlanır", 0, () => { foreach (var c in clubs.clubs) if (!c.passive) c.active = Mathf.Min(100, c.active + 20); return "Kulüp panosunda boş yer kalmadı."; }, true);
                    Opt("Okul kasasına", "+3.000 ₺", 0, () => { Money(3000, "Olaylar"); return "Makbuz kesildi, teşekkür plaketi hurda metalden yapıldı."; }, true); break;
                case EvVeliGunu:
                    Who(8, "Nilgün Hanım", "Veli", "Veli günü", "\"Bugün bütün veliler okulda. Çocuğumun anlattığı şu ayrıştırma işini gözümle görmek istiyorum.\"");
                    Opt("Atık merkezini gezdir", "Temizlik %80 üstüyse itibar çok artar, değilse düşer", 0, () => { bool ok = Clean >= 80; Rep(ok ? 8 : -5); return ok ? "Veliler çıkışta kendi apartmanlarına kutu sordu." : "Tur, taşan bir kutunun önünde erken bitti."; }, true);
                    Opt("İkram ve sunum hazırla", "İtibar ve moral artar, bugün %15 daha çok çöp", 700, () => { Rep(5); Mood(4); AddEffect("Veli günü ikramı", 1, 1.15f); return "Bardaklar cam, tabaklar porselendi. Bulaşığa veliler de girdi."; }, true);
                    Opt("Kermes masası aç", "+1.400 ₺, bugün %25 daha çok çöp", 0, () => { Money(1400, "Olaylar"); AddEffect("Veli kermesi", 1, 1.25f); return "Börekler yarım saatte bitti."; }, true); break;
                case EvMufettis:
                    float score = Clean * .6f + Awareness * 40 - odor.Average * .5f; Who(7, "Derya Hanım", "Bakanlık müfettişi", "Müfettiş geldi", $"\"Sıfır Atık uygulamanızı yerinde inceleyeceğim. Koridorları, kantini ve atık merkezini göreceğim.\"\n\nŞu anki durumla puanın {Mathf.Clamp(score, 0, 100):0}, geçer not 70.");
                    string Grade(float s) { if (s >= 85) { Rep(12); Money(5000, "Olaylar"); return "\"Raporuma örnek okul yazıyorum.\" Okula 5.000 ₺ ödenek çıktı."; } if (s >= 70) { Rep(5); Money(1500, "Olaylar"); return "\"Eksikler var ama yol doğru.\" Okula 1.500 ₺ ödenek çıktı."; } Rep(-10); Mood(-4); Money(-2000, "Olaylar"); return "Rapor ağır geldi: 2.000 ₺ ceza ve bir uyarı yazısı."; }
                    Opt("Olduğu gibi göster", "Sonuç şu anki duruma bağlı", 0, () => Grade(Clean * .6f + Awareness * 40 - odor.Average * .5f), true);
                    Opt("Gelmeden acele temizlik", "30 çöp toplanır, okul havalandırılır", 900, () => { PickUp(30); Spread(-25); return Grade(Clean * .6f + Awareness * 40 - odor.Average * .5f); }, true);
                    Opt("Sunumu öğrenciler yapsın", "Bilgi %55 üstüyse puan 15 artar, değilse 10 düşer", 0, () => Grade(Clean * .6f + Awareness * 40 - odor.Average * .5f + (Know >= .55f ? 15 : -10)), true); break;
                case EvKantinKarar:
                    Who(0, "Recep Usta", "Kantin işletmecisi", "Kantin sözleşmesi", "\"Yıllık sözleşme yenileniyor müdürüm. Ne yazarsak o olacak, bir daha değişmez.\"\n\nBu karar geri alınamaz.");
                    Opt("Tek kullanımlık yasak", "Kalıcı: %8 daha az çöp, alışkanlık artar", 1500, () => { policy[0] = 1; Teach(0, .05f); return "Cam şişe, metal kaşık. Recep Usta bulaşık makinesinin adını Yeşil koydu."; }, true);
                    Opt("İçecek otomatı koy", "Kalıcı: her gün +250 ₺, %8 daha çok çöp", 0, () => { policy[0] = 2; return "Otomat uğuldamaya başladı. Yanına bir plastik kutusu iyi gider."; }, true);
                    Opt("Aynen devam", "Hiçbir şey değişmez, seneye yine sorulur", 0, () => "Eski sözleşme bir yıl uzadı.", true); break;
                case EvSozlesme:
                    Who(3, "Kerem Bey", "Belediye görevlisi", "Atık alım sözleşmesi", "\"İkinci dönem için alım sözleşmesi imzalıyoruz. Bizimle çalışırsan fiyat sabit, serbest satarsan piyasa ne derse o.\"\n\nBu karar geri alınamaz.");
                    Opt("Belediye ile sabit fiyat", "Kalıcı: fiyatlar taban fiyatın %5 üstünden aşağı inmez", 0, () => { policy[1] = 1; Rep(3); return "İmzalar atıldı. Artık hurda haberlerine bakmana gerek yok."; }, true);
                    Opt("Serbest piyasa", "Kalıcı: bütün satışlar %8 daha pahalı, düşüşten korunmazsın", 0, () => { policy[1] = 2; return "Telefon rehberine altı yeni alıcı eklendi."; }, true); break;
                case EvKonferans:
                    Who(7, "Derya Hanım", "Çevre bilimci", "Sıfır Atık konferansı", "\"İlçedeki on okul bugün konferans salonunuzda. Açılış konuşmasını kim yapsın?\"");
                    Opt("Ben yapayım", "İtibar artar", 0, () => { Rep(6); return "Alkış kısa sürdü ama içtendi. İki okul sistemini sordu."; }, true);
                    Opt("Öğrenciler yapsın", "Bilgi ve moral artar, itibar biraz artar", 0, () => { Teach(.04f, .01f); Mood(5); Rep(3); return "9. sınıftan bir ses, bütün salonu susturdu."; }, true);
                    Opt("Robotlar açsın", Robots > 0 ? "İtibar çok artar" : "Önce bir robotun olmalı", 300, () => { Rep(10); return "Robot sahneye çıktı, yerdeki kâğıdı aldı, indi. Gecenin en kısa konuşmasıydı."; }, Robots > 0); break;
            }
        }
    }
}

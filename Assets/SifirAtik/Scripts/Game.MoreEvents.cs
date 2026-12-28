using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SifirAtik
{
    /// <summary>Okul olaylarının ikinci bölümü. Numaralar kayıtta kullanılır, yeni olayı hep sona ekle.</summary>
    public partial class Game
    {
        public const int EvKedi = 16, EvMac = 17, EvKesinti = 18, EvFuar = 19, EvTakas = 20, EvFidan = 21, EvMezun = 22, EvYag = 23, EvBoru = 24, EvPil = 25, EvAli = 26, EvFilm = 27, EvTel = 28;
        Collector Uncle => collectors.Find(c => c.title == "Ali dayı" && !c.away); Collector Huseyin => collectors.Find(c => c.title == "Hüseyin" && !c.away);
        void Scatter(string zone, int n) { int z = map.zones.FindIndex(x => x.name == zone); for (int i = 0; i < n; i++) AddLitter((Waste)Random.Range(0, 5), z, map.zones[z].RandomPoint(2)); }

        void MoreEvents(int id, Action<int, string, string, string, string> Who, Action<string, string, int, Func<string>, bool> Opt)
        {
            switch (id)
            {
                case EvKedi:
                    Scatter("Avlu", 14); Who(5, "Burak", "11. sınıf öğrencisi", "Kediler kutuyu devirdi", "\"Hocam avludaki kediler yine kutuya dalmış. Ama bir görseniz, üç tane de yavru var!\"\n\nAvluya 14 parça çöp saçıldı.");
                    Opt("Kedi evi ve mama kabı yaptır", "Çöp toplanır, alışkanlık artar", 600, () => { PickUp(14); Teach(0, .04f); return "Ahşap atölyesi iki katlı bir kedi evi yaptı. Mama kabı kutulardan uzakta, kutular artık rahat."; }, true);
                    Opt("Kantin artıklarını verelim", "5 gün boyunca %8 daha az çöp", 0, () => { AddEffect("Kedilere artık yemek", 5, .92f); return "Recep Usta her öğlen bir tabak ayırıyor. Kediler de kutuyu unuttu."; }, true);
                    Opt("Kapaklı kutuya geçelim", "Çöp hemen toplanır", 300, () => { PickUp(14); return "Kapaklar takıldı. Kediler bir süre kapağa bakıp gitti."; }, true); break;
                case EvMac:
                    Who(9, "Serkan Hoca", "Beden eğitimi öğretmeni", "Okullar arası maç", "\"Yarı final bizim sahada! Karşı okul iki otobüs taraftarla geliyor. Tribün dolar, çöp de çıkar tabii.\"");
                    Opt("Bilet sat", "+2.000 ₺, bugün %50 daha çok çöp", 0, () => { Money(2000, "Olaylar"); AddEffect("Maç günü", 1, 1.5f); return "Son saniye basketiyle kazandık! Tribünün altı ise bambaşka bir hikâye."; }, true);
                    Opt("Çöpünü getirene bedava giriş", "+700 ₺, 60 kg ayrılmış plastik", 0, () => { Money(700, "Olaylar"); AddStock(1, Mathf.Clamp(StorageLeft, 0, 60)); return "Kapıda pet şişe kuyruğu oluştu. Rakip okul da fikri not aldı."; }, true);
                    Opt("Seyircisiz oynansın", "Hiçbir şey değişmez", 0, () => "Salon sessizdi ama maçı yine de aldık.", true); break;
                case EvKesinti:
                    Who(3, "Kerem Bey", "Belediye görevlisi", "Elektrik kesildi", "\"Trafo arızası var, akşama kadar mahallede elektrik yok. Haber vereyim dedim.\"");
                    if (Has(Tech.Gunes)) Opt("Güneş panellerini devreye al", "Hiç etkilenmezsin, bilgi artar", 0, () => { Teach(.03f, .01f); return "Mahallede ışığı yanan tek bina okul oldu. Komşular telefonunu şarj etmeye geldi."; }, true);
                    Opt("Jeneratör kirala", "İşler aynen sürer", 900, () => "Jeneratör gürültülü ama iş görüyor. Bant da takımlar da çalışıyor.", true);
                    Opt("Bugünü elektriksiz geçir", "Bugün araştırma %60 yavaşlar, %10 daha az çöp", 0, () => { AddEffect("Elektrik kesintisi", 1, .9f, work: .4f); return "Dersler pencere kenarına taşındı. Robotik takımları bugün kâğıt kalemle çalıştı."; }, true); break;
                case EvFuar:
                    Who(7, "Zeynep Hoca", "Fizik öğretmeni", "Bilim fuarı", "\"Öğrencilerin projeleri hazır. Atıktan yapılmış bir rüzgâr türbini bile var! Fuarı nasıl yapalım?\"");
                    Opt("Bütün mahalleye aç", "+1.600 ₺, bugün %30 daha çok çöp, bilgi artar", 500, () => { Money(1600, "Olaylar"); AddEffect("Bilim fuarı", 1, 1.3f); Teach(.04f, .01f); return "Türbin bir telefonu gerçekten şarj etti. Komşular alkışladı."; }, true);
                    Opt("Yalnızca atık projeleri yarışsın", "Bilgi ve alışkanlık artar", 700, () => { Teach(.06f, .04f); return "Birinciliği plastik kapaklardan yapılmış bir su filtresi aldı."; }, true);
                    Opt("Küçük bir sergi yeter", "Bilgi biraz artar", 0, () => { Teach(.02f, 0); return "Projeler giriş holüne dizildi. Gelen geçen bir göz atıyor."; }, true); break;
                case EvTakas:
                    Who(4, "Elif", "10. sınıf öğrencisi", "Takas günü", "\"Dolapta duran kitaplar, küçülen montlar... Çöpe gideceğine değiştirelim diyoruz. Bir masa yeter bize!\"");
                    Opt("Her ay yapılsın", "10 gün boyunca %8 daha az çöp, alışkanlık artar", 800, () => { AddEffect("Takas masası", 10, .92f); Teach(0, .03f); return "İlk gün 140 parça el değiştirdi. En çok aranan şey test kitabıydı."; }, true);
                    Opt("Bugünlük kurulsun", "Bugün %20 daha az çöp", 0, () => { AddEffect("Takas günü", 1, .8f); return "Masa öğlene kadar boşaldı, sonra yeniden doldu."; }, true);
                    Opt("Kalanları satalım", "+900 ₺", 0, () => { Money(900, "Olaylar"); return "Kalan kitaplar sahafa gitti. Elif biraz buruldu ama kasaya para girdi."; }, true); break;
                case EvFidan:
                    Who(8, "Nermin Hanım", "Okul aile birliği başkanı", "Fidan dikme günü", "\"Orman idaresi elli fidan verecek. Dikecek yerimiz var, kürek de buluruz. Çocuklar toprağa dokunsun.\"");
                    Opt("Bütün okul diksin", "Alışkanlık çok artar", 1000, () => { Teach(.01f, .08f); return "Her sınıfın bir fidanı var artık. İsim bile taktılar."; }, true);
                    Opt("Kendi gübremizi kullanalım", stock[4] >= 30 ? "30 kg organik atık gider, alışkanlık artar" : "Depoda 30 kg organik atık gerekli", 0, () => { stock[4] -= 30; Teach(.02f, .06f); return "Kantinin artığı fidana gübre oldu. Döngü tam da böyle bir şey."; }, stock[4] >= 30);
                    Opt("Bu yıl olmasın", "Hiçbir şey değişmez", 0, () => "Fidanlar komşu okula gitti.", true); break;
                case EvMezun:
                    Who(9, "Volkan Bey", "Okulun eski mezunu", "Eski bir mezun geldi", "\"2004 elektrik mezunuyum. Şimdi kendi fabrikam var. Okulu böyle görünce bir katkım olsun istedim.\"");
                    Opt("Okula bağış yapsın", "+2.500 ₺", 0, () => { Money(2500, "Olaylar"); return "Volkan Bey eski sırasını buldu, adı hâlâ altında kazılıymış."; }, true);
                    Opt("Takımlara ders versin", "3 gün araştırma %30 hızlanır", 0, () => { AddEffect("Mezun desteği", 3, work: 1.3f); return "İki takım da defterini doldurdu. Volkan Bey haftaya yine gelecek."; }, true);
                    Opt("Atığımızı fabrikasına alsın", "4 gün satış fiyatları %20 artar", 0, () => { AddEffect("Mezunun fabrikası", 4, price: 1.2f); return "\"Benim okulumun plastiği başkasına gitmez\" dedi."; }, true); break;
                case EvYag:
                    Who(0, "Recep Usta", "Kantinci", "Kızartma yağı birikti", "\"Beş teneke eski yağ var. Lavaboya döksem gider tıkanır, bir litresi bin ton su kirletirmiş diyorlar. Ne yapayım?\"");
                    Opt("Biyodizel tesisine sat", "+1.100 ₺", 0, () => { Money(1100, "Olaylar"); return "Tesis tenekeleri aldı, yağ yakıt olacak. Recep Usta yeni tenekeye tarih yazdı."; }, true);
                    Opt("Kimya atölyesi sabun yapsın", "Bilgi ve alışkanlık artar", 300, () => { Teach(.04f, .03f); return "Bütün okul bir hafta limon kokulu sabun kokusuyla gezdi."; }, true);
                    Opt("Lavaboya dök", "%50 ihtimalle gider tıkanır, -1.500 ₺", 0, () => { if (Random.value < .5f) { Money(-1500, "Olaylar"); return "Gider akşama kalmadan tıkandı. Tesisatçı 1.500 ₺ aldı, söylene söylene."; } return "Bu sefer bir şey olmadı. Ama kimse bununla övünmüyor."; }, true); break;
                case EvBoru:
                    Who(11, Huseyin ? "Hüseyin" : "Okul görevlisi", "Temizlik görevlisi", "Su borusu patladı", "\"Müdürüm koş, giriş holü göl oldu! Vanayı kapattım ama her yer kâğıt hamuru gibi.\"\n\nHole 20 parça çöp dağıldı."); Scatter("Giriş Holü", 20);
                    Opt("Hemen tesisatçı çağır", "Çöp de temizlenir", 1200, () => { PickUp(20); return "Bir saatte her şey kurudu. Tesisatçı eski boruyu metal kutusuna attı, aferin."; }, true);
                    Opt("Tesisat atölyesi tamir etsin", "%65 ihtimalle bedavaya çözülür, olmazsa -1.800 ₺", 0, () => { if (Random.value < .65f) { Teach(.02f, .01f); return "Öğrenciler boruyu değiştirdi, tek damla sızmıyor. Not defterlerine 100 yazıldı."; } Money(-1800, "Olaylar"); return "Tamir iki saat dayandı. Usta çağrıldı, 1.800 ₺ ödendi."; }, true); break;
                case EvPil:
                    Who(1, "Selma Hoca", "Müdür yardımcısı", "Pil toplama yarışı", "\"Belediye okullar arasında pil toplama yarışı açmış. Bir atık pil dört metrekare toprağı zehirliyormuş. Katılalım mı?\"");
                    Opt("Ödüllü yarış yapalım", "Depoya 40 kg pil ve e-atık, bilgi artar", 600, () => { AddStock(5, Mathf.Clamp(StorageLeft, 0, 40)); Teach(.03f, .01f); return "Çekmecelerdeki bütün eski kumandalar okula taşındı."; }, true);
                    Opt("İsteyen getirsin", "Depoya 15 kg pil ve e-atık", 0, () => { AddStock(5, Mathf.Clamp(StorageLeft, 0, 15)); return "Bir kavanoz dolusu pil birikti. Fena başlangıç değil."; }, true);
                    Opt("Zamanımız yok", "Hiçbir şey değişmez", 0, () => "Yarışı yan okul kazandı.", true); break;
                case EvAli:
                    var u = Uncle; var h = Huseyin; Who(10, "Ali dayı", "Temizlik görevlisi", "Ali dayı bir şey düşünmüş", "\"Evladım otuz yıldır süpürge tutarım. Şu eski sıralardan iki tekerlekli bir araba çakarım, belim de rahat eder işim de hızlanır.\"");
                    Opt("Malzemesini al", "Ali dayı kalıcı olarak hızlanır (+0,15 beceri)", 700, () => { if (u) u.skill += .15f; return "Araba gıcırdıyor ama uçuyor. Ali dayı kornasını da takmış."; }, true);
                    Opt("Hüseyin'e de bir tane yapsın", h ? "İkisi de hızlanır (+0,12 beceri)" : "Hüseyin bugün okulda değil", 1200, () => { if (u) u.skill += .12f; if (h) h.skill += .12f; return "Koridorda ilk yarışı Hüseyin kazandı. Ali dayı itiraz etti, zemin ıslakmış."; }, h);
                    Opt("Çay koy, dinlensin", "Alışkanlık biraz artar", 0, () => { Teach(0, .015f); return "Ali dayı çayını içerken etrafına öğrenciler toplandı. En iyi sıfır atık dersi buydu."; }, true); break;
                case EvFilm:
                    Who(6, "Orhan Bey", "Yapım sorumlusu", "Okulda dizi çekilecek", "\"Bir gençlik dizisi çekiyoruz, koridorlarınız tam aradığımız gibi. Bir günlüğüne kiralasak? Ekip kalabalık, haberiniz olsun.\"");
                    Opt("Kabul et", "+3.200 ₺, bugün %40 daha çok çöp", 0, () => { Money(3200, "Olaylar"); AddEffect("Dizi seti", 1, 1.4f); return "Başrol oyuncusu kantinde sıraya girdi, sıra bahçeye taştı."; }, true);
                    Opt("Çöpsüz set şartı koy", "+1.800 ₺, alışkanlık biraz artar", 0, () => { Money(1800, "Olaylar"); Teach(0, .02f); return "Ekip mataralarıyla geldi. Yönetmen geri dönüşüm kutusunu sahneye bile koydu."; }, true);
                    Opt("Dersler bölünmesin", "Hiçbir şey değişmez", 0, () => "Orhan Bey karşı liseye yöneldi.", true); break;
                case EvTel:
                    Who(5, "Kaan", "9. sınıf öğrencisi", "Diş teli çöpe gitti", "\"Hocam tostu yerken peçeteye sarmıştım... Diş telim çöpte! Annem beni keser. Kantinin kutusunda olmalı.\"");
                    Opt("Hep birlikte arayalım", "Kutular elden geçer: 25 kg karışık atık ayrılır", 0, () => { for (int i = 0; i < 25; i++) if (!SortOne()) break; Teach(.02f, .01f); return "Tel, bir ayran kutusunun içinden çıktı. Arada herkes neyin nereye atıldığını öğrendi."; }, true);
                    Opt("Bulana ödül koy", "Alışkanlık ve bilgi artar", 400, () => { Teach(.02f, .04f); return "Yirmi kişi eldiven giydi. Teli bulan, ödülünü Kaan'la bölüştü."; }, true);
                    Opt("Yenisini yaptırsınlar", "Alışkanlık biraz azalır", 0, () => { foreach (var s in students) s.habit *= .985f; return "Kaan eve yavaş yavaş yürüdü."; }, true); break;
            }
        }
    }
}

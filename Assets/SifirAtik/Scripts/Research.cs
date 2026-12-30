using System;
using UnityEngine;

namespace SifirAtik
{
    public enum TechState { Kilitli, Acik, Sirada, Suruyor, Tamam, Kapandi }

    /// <summary>Araştırma ağacı. Sıra numarası kayıt dosyasında kullanılır: yeni araştırmayı hep sona ekle.</summary>
    public static class Tech
    {
        // Oyun kodunun okuduğu araştırmalar
        public const int Robot = 0, Goruntu = 1, Batarya = 2, Motor = 3, RobotKol = 4, Sensor = 5, Bant = 6, Etiket = 7, Elci = 8, Radyo = 9, Yaris = 10, Depozito = 11, Kultur = 12,
            Cekcek = 13, Rota = 14, Sikistirma = 15, Istasyon = 16, SifirTasma = 17, Yikama = 18, Balya = 19, Fabrika = 20, Kooperatif = 21, Optik = 22, Suru = 23,
            Kompost = 24, Bahce = 25, Gunes = 26, Onarim = 27, Sergi = 28, Kampus = 29, Palet = 35, Vizyon = 36, Otomasyon = 37, Saha = 38, OnBakim = 39, Filo = 40, Vardiya = 41, Usta = 42;
        /// <summary>Bir oyunda alınabilecek araştırma sayısı: birbirini kapatanlardan yalnızca biri sayılır.</summary>
        public const int Reach = 30;
        /// <summary>Bu numaradan başlayan beş düğüm dal başına bir tane, tekrar tekrar yapılan Ar-Ge.</summary>
        public const int Endless = 30; public static bool IsEndless(int t) => t >= Endless && t < Endless + 5;

        public class Node
        {
            public string name, desc, effect, icon; public int branch, cost, minutes, excl = -1; public int[] all = Array.Empty<int>(), any = Array.Empty<int>(); public Vector2 pos;
        }
        public static readonly string[] BranchName = { "Bilinç", "Toplama", "Atık Merkezi", "Robotik", "Yeşil Okul", "Okulun Odağı" };
        public static readonly Color[] BranchColor = { Data.Hex("C2447A"), Data.Hex("2F78C4"), Data.Hex("D08A14"), Data.Hex("7A55C7"), Data.Hex("3E9B46"), Data.Hex("4A6572") };
        /// <summary>Takımın uzmanlık dalları %25 daha kısa sürer.</summary>
        public static bool Expert(int team, int branch) => team == 0 ? branch is 1 or 3 : branch is 2 or 4;

        static Node N(int branch, string name, string desc, string effect, int cost, int minutes, float x, float y, string icon, int[] all = null, int[] any = null, int excl = -1) =>
            new Node { branch = branch, name = name, desc = desc, effect = effect, cost = cost, minutes = minutes, pos = new Vector2(x, y), icon = icon, all = all ?? Array.Empty<int>(), any = any ?? Array.Empty<int>(), excl = excl };
        static int[] A(params int[] v) => v;

        // icon: c x y r = dolu daire, o x y r = halka, a x y r a0 a1 = yay, l = çizgi, p = dolu çokgen (24 birimlik alan, merkez 0,0)
        public static readonly Node[] All =
        {
            N(3, "Temizlik Robotu Prototipi", "İki robotik takımının ilk ortak projesi: yerdeki çöpü toplayan küçük bir araç.", "Robot üretimi açılır", 3000, 240, 215, 258, "l -7 -6 7 -6 7 4 -7 4 -7 -6;c -3 -1 1.7;c 3 -1 1.7;l 0 4 0 8;c 0 9 1.6"),
            N(3, "Görüntü İşleme", "Kamera topladığı çöpün türünü tanır.", "Robotlar topladığının %70'ini ayrıştırılmış getirir, sensör modülü açılır", 5000, 360, 455, 301, "l -10 0 -5 5 0 6.5 5 5 10 0 5 -5 0 -6.5 -5 -5 -10 0;c 0 0 3", A(Robot)),
            N(3, "Yüksek Kapasiteli Batarya", "Daha ağır ama uzun ömürlü pil paketi. Motor yolunu kapatır.", "Robot şarjı 2 kat uzun gider", 4000, 300, 715, 301, "l -9 -5 7 -5 7 5 -9 5 -9 -5;p 8 -2 10 -2 10 2 8 2;p -7 -3 -3 -3 -3 3 -7 3;p -2 -3 2 -3 2 3 -2 3", A(Goruntu), null, Motor),
            N(3, "Fırçasız Motorlar", "Hafif ve hızlı sürüş takımı. Batarya yolunu kapatır.", "Robotlar %50 hızlanır", 4500, 300, 715, 215, "p 2 10 -6 -1 0 -1;p 0 1 6 1 -2 -10", A(Goruntu), null, Batarya),
            N(3, "Robot Kol", "Tutucu kol, kutunun içindeki poşeti çıkarabilir.", "Robotlar dolu kutuları da boşaltır", 7000, 420, 985, 258, "l -8 -9 -8 0 0 7 7 3;c -8 0 2;c 0 7 2;l 7 3 10 5;l 7 3 9 -1;l -11 -9 -5 -9", null, A(Batarya, Motor)),
            N(1, "Akıllı Kutu Sensörü", "Doluluk sensörü, taşmadan önce ekibe haber verir.", "Kutu kapasitesi %50 artar", 2500, 180, 215, 602, "l -5 -9 -6 1 6 1 5 -9 -5 -9;a 0 2 4 30 150;a 0 2 8 40 140"),
            N(2, "Otomatik Ayrıştırma Bandı", "Motorlu bant, çalışanın önüne sürekli atık getirir.", "Ayrıştırma hızı 2 katına çıkar", 5000, 360, 545, 473, "l -10 -3 10 -3;o -7 -6.5 2;o 0 -6.5 2;o 7 -6.5 2;p -7 -1 -1 -1 -1 5 -7 5;p 2 -1 7 -1 7 4 2 4", A(Yikama)),
            N(0, "Renk Kodlu Etiketler", "Her kutuya büyük simge, renk ve örnek ürün resmi.", "Öğrenciler doğru kutuyu daha kolay seçer", 1500, 150, 215, 774, "l -9 1 0 10 9 10 9 1 0 -8 -9 1;c 5 6 1.7"),
            N(0, "Sıfır Atık Elçileri", "Her sınıftan bir öğrenci arkadaşlarına örnek olur.", "Bilgi ve alışkanlık her gün kendiliğinden artar", 3000, 240, 545, 817, "c -5 4 3;c 5 4 3;a -5 -8 6 0 180;a 5 -8 6 0 180", A(Etiket)),
            N(0, "Okul Radyosu", "Her sabah kısa bir hatırlatma ve günün sınıfı anonsu.", "Unutma yarıya iner", 2500, 210, 545, 731, "p -9 -2 -4 -2 -4 4 -9 4;p -4 -2 4 -7 4 9 -4 4;a 4 1 6 -45 45", A(Etiket)),
            N(0, "Sınıflar Arası Yarış", "Doğru ayıran sınıf puan kazanır. Depozito yolunu kapatır.", "Doğru atılan her çöp 3 kat alışkanlık kazandırır, lig ödülü iki katına çıkar", 5000, 360, 885, 817, "p -5 9 5 9 3 0 -3 0;l 0 0 0 -7;l -5 -8 5 -8;a -5 6 3.5 90 270;a 5 6 3.5 -90 90", A(Elci), null, Depozito),
            N(0, "Depozito Sistemi", "Şişe ve kutuyu geri getiren öğrenci para puan alır. Yarış yolunu kapatır.", "Plastik, cam ve metal yere atılmaz; satış geliri bu üçünde %10 azalır", 5500, 360, 885, 731, "l -4 -10 4 -10 4 2 2 5 2 9 -2 9 -2 5 -4 2 -4 -10;l -4 -3 4 -3", A(Radyo), null, Yaris),
            N(0, "Sıfır Atık Kültürü", "Artık kimsenin hatırlatmasına gerek yok, okulun huyu bu.", "Unutma biter, eğitimler %50 daha etkili olur", 9000, 540, 1225, 774, "l 0 10 -2.5 3.4 -9.5 3.1 -4 -1.3 -5.9 -8.1 0 -4.2 5.9 -8.1 4 -1.3 9.5 3.1 2.5 3.4 0 10;c 0 0 2", null, A(Yaris, Depozito)),
            N(1, "Çekçekli Toplama Arabası", "Görevliler poşeti sırtlamak yerine arabayla taşır.", "Görevlilerin taşıma kapasitesi %60 artar", 3500, 240, 545, 645, "l -10 8 -7 8 -4 -3 7 -3 9 5 -6 5;o -2 -7 2;o 5 -7 2", A(Sensor)),
            N(1, "Rota Planlama", "Sensör verisiyle en kısa toplama turu çıkarılır.", "Görevliler %25 hızlanır", 3500, 240, 545, 559, "c -7 -7 2.5;c 7 7 2.5;l -7 -7 2 -7 2 0 -4 0 -4 7 7 7", A(Sensor)),
            N(1, "Sıkıştırmalı Kutular", "Kutu dolunca içindekini presler. İstasyon yolunu kapatır.", "Kutu kapasitesi %60 daha artar", 5500, 360, 885, 645, "l -8 -9 8 -9;l -8 9 8 9;p -4 5 4 5 0 1;p -4 -5 4 -5 0 -1", A(Cekcek), null, Istasyon),
            N(1, "Mini İstasyonlar", "Koridor boyunca yönlendirme çizgileri ve ufak ara duraklar. Sıkıştırma yolunu kapatır.", "Öğrenciler kutuya %50 daha uzaktan yürür", 5000, 360, 885, 559, "a 0 3 6 -20 200;l -5.6 1 0 -10 5.6 1;c 0 3 2.2", A(Rota), null, Sikistirma),
            N(1, "Sıfır Taşma Ekibi", "Ekip teneffüs zilinden önce yerini alır.", "Kutular çok hızlı ve daha dolmadan boşaltılır", 9000, 540, 1225, 602, "l 0 10 8 7 8 -1 0 -10 -8 -1 -8 7 0 10;l -4 1 -1 -3 4 4", null, A(Sikistirma, Istasyon)),
            N(2, "Yıkama İstasyonu", "Yoğurt kabı ve tenekeler satıştan önce durulanır.", "Kirlilik oranı her partide 8 puan düşer", 2500, 180, 215, 430, "l 0 10 -5.4 0;l 0 10 5.4 0;a 0 -3 6 150 390"),
            N(2, "Balya Presi", "Ayrılmış atık sıkı balyalara dönüşür.", "Satışa hazır atık depoda yarı yer kaplar", 4000, 300, 545, 387, "l -8 -8 8 -8 8 8 -8 8 -8 -8;l -3 -8 -3 8;l 3 -8 3 8", A(Yikama)),
            N(2, "Fabrika Anlaşması", "Geri dönüşüm fabrikası temiz partiye prim öder. Kooperatif yolunu kapatır.", "Temiz parti primi %20'den %50'ye çıkar", 6000, 420, 885, 473, "l -10 -9 -10 3 -4 -1 -4 3 2 -1 2 9 6 9 6 -1 10 -1 10 -9 -10 -9", A(Bant), null, Kooperatif),
            N(2, "Kooperatif Ağı", "Komşu okullarla ortak satış. Fabrika yolunu kapatır.", "Fiyatlar taban fiyatın altına inmez, genel atık bertarafı ücretsiz olur", 6000, 420, 885, 387, "c 0 7 3;c -7 -5 3;c 7 -5 3;l 0 7 -7 -5 7 -5 0 7", A(Balya), null, Fabrika),
            N(2, "Optik Ayırıcı", "Kızılötesi göz, malzemeyi banda düşerken tanır.", "Merkeze gelen karışık atığın yarısı anında ayrılır", 10000, 600, 1225, 430, "l -7 -6 7 -6 0 7 -7 -6;l -12 0 -5 0;l 4 1 11 4;l 5 -1 11 -1;l 6 -3 11 -6", null, A(Fabrika, Kooperatif)),
            N(3, "Sürü Zekâsı", "Robotlar bölgeyi paylaşır, aynı çöpe iki robot gitmez.", "Robot sınırı 12 olur, robotlar iki kat hızlı toplar", 11000, 600, 1235, 258, "c 0 0 3;c 0 8 2;c 7 4 2;c 7 -4 2;c 0 -8 2;c -7 -4 2;c -7 4 2", A(RobotKol)),
            N(4, "Kompost Alanı", "Kantin artıkları ön bahçede toprağa dönüşür.", "Organik atık 3 kat fazla para eder", 2000, 180, 215, 86, "l 0 -9 0 3;p 0 2 -8 3 -8 8 -2 7;p 0 0 8 1 8 6 2 5;l -7 -9 7 -9"),
            N(4, "Okul Bahçesi", "Kompostla beslenen sebze yatakları. Ürünler kantine satılır.", "Her gün +600 ₺ ve küçük bir alışkanlık artışı", 3500, 240, 545, 129, "c 0 4 2.4;o 0 8.6 2;o 4.6 4 2;o -4.6 4 2;o 0 -.6 2;l 0 -3 0 -10", A(Kompost)),
            N(4, "Güneş Panelleri", "Elektrik atölyesi çatıya panel kurar.", "Robot bakımı ücretsiz olur, her gün +400 ₺", 4500, 300, 545, 43, "c 0 0 4.4;l 0 7 0 10;l 0 -7 0 -10;l 7 0 10 0;l -7 0 -10 0;l 5 5 7 7;l -5 5 -7 7;l 5 -5 7 -7;l -5 -5 -7 -7", A(Kompost)),
            N(4, "Onarım Atölyesi", "Bozuk elektronik çöpe gitmez, parçası robotta kullanılır. Sergi yolunu kapatır.", "Robot maliyeti yarıya iner, pil ve e-atık %50 değerlenir", 5500, 360, 885, 43, "l -7 -7 3 3;a 5.5 5.5 4 95 355;c -7 -7 2", A(Gunes), null, Sergi),
            N(4, "İleri Dönüşüm Sergisi", "Atıktan yapılan ürünler veliler gününde satılır. Onarım yolunu kapatır.", "Her gün okul bilincine göre 2.000 ₺'ye kadar gelir", 5000, 360, 885, 129, "l -9 -7 9 -7 9 7 -9 7 -9 -7;p -7 -5 1 -5 -3 2;p 0 -5 7 -5 3.5 0;c 4 4 1.5", A(Bahce), null, Onarim),
            N(4, "Sıfır Atık Kampüsü", "Tek kullanımlık ürünler kantinden tamamen kalkar.", "Çöp üretimi %20 azalır, okul bütçesi %25 artar", 10000, 600, 1225, 86, "c 0 5 5;c -5 1 3.6;c 5 1 3.6;l 0 0 0 -10;l -5 -10 5 -10", null, A(Onarim, Sergi)),
            N(0, "Eğitim Ar-Ge'si", "Dal bitti, araştırma bitmedi. Tekrar tekrar yapılabilir.", "Her seviye eğitimleri %8 güçlendirir", 8000, 420, 1545, 774, "o -4.6 0 4.4;o 4.6 0 4.4", A(Kultur)),
            N(1, "Ekip Ar-Ge'si", "Dal bitti, araştırma bitmedi. Tekrar tekrar yapılabilir.", "Her seviye görevlileri %4 hızlandırır", 8000, 420, 1545, 602, "o -4.6 0 4.4;o 4.6 0 4.4", A(SifirTasma)),
            N(2, "Satış Ar-Ge'si", "Dal bitti, araştırma bitmedi. Tekrar tekrar yapılabilir.", "Her seviye satış fiyatlarını %4 artırır", 8000, 420, 1545, 430, "o -4.6 0 4.4;o 4.6 0 4.4", A(Optik)),
            N(3, "Robot Ar-Ge'si", "Dal bitti, araştırma bitmedi. Tekrar tekrar yapılabilir.", "Her seviye robotları %5 hızlandırır", 8000, 420, 1545, 258, "o -4.6 0 4.4;o 4.6 0 4.4", A(Suru)),
            N(4, "Yeşil Ar-Ge", "Dal bitti, araştırma bitmedi. Tekrar tekrar yapılabilir.", "Her seviye günde 250 ₺ getirir", 8000, 420, 1545, 86, "o -4.6 0 4.4;o 4.6 0 4.4", A(Kampus)),
            N(3, "Merdiven Paleti", "Tekerleklerin yerine geçen lastik palet, basamağı kavrayıp tırmanır.", "Robotlar merdiven çıkar, üst katları da temizler", 3500, 240, 455, 215, "l -10 -8 -4 -8 -4 -2 2 -2 2 4 8 4 8 10", A(Robot)),
            N(5, "Okul Vizyonu", "Müdür, öğretmenler ve öğrenciler aynı masada: bu okul neyle anılsın?", "Moral hedefi 6 puan artar, iki yoldan biri seçilebilir", 2500, 180, 215, -86, "c 0 0 3;a 0 0 9 0 360;l 0 6 0 10;l 0 -6 0 -10;l 6 0 10 0;l -6 0 -10 0"),
            N(5, "Otomasyon ve FRC Hattı", "Ağır işi robotlar yapsın, ekip onları yönetsin. Saha ekibi yolunu kapatır.", "Robot sınırı 3 artar, robotlar %20 hızlanır; işe alım 3 kat pahalı", 6500, 420, 545, -43, "l -8 -6 8 -6 8 4 -8 4 -8 -6;c -3.5 -1 1.7;c 3.5 -1 1.7;l 0 4 0 9;l -10 -9 10 -9", A(Vizyon), null, Saha),
            N(5, "Saha Ekibi Hattı", "Okulu insanlar temiz tutar. Otomasyon yolunu kapatır.", "Görevliler %20 hızlanır ve %25 fazla taşır; robot sınırı 4 azalır", 6000, 420, 545, -129, "c -5 4 3;c 5 4 3;a -5 -8 6 0 180;a 5 -8 6 0 180", A(Vizyon), null, Otomasyon),
            N(5, "Öngörülü Bakım", "Titreşim verisi, parça kırılmadan haber verir.", "Robotlar yarı hızda yıpranır, bakıma kendileri gider", 6000, 360, 885, -43, "a 0 0 8 20 320;l 0 0 0 6;l 0 0 4 -2", A(Otomasyon)),
            N(5, "Otonom Filo", "Robotlar turnuvadaki gibi görev bölüşür.", "Robotlar %25 hızlanır, şarjları yarı sürede dolar", 10000, 540, 1225, -43, "c -7 -5 2.5;c 7 -5 2.5;c 0 7 2.5;l -7 -5 7 -5 0 7 -7 -5", A(OnBakim)),
            N(5, "Vardiya Planı", "Kimin ne zaman nerede olacağı belli, kimse boşa yürümez.", "Görevliler kutuları iki kat hızlı boşaltır", 5500, 360, 885, -129, "a 0 0 9 0 360;l 0 0 0 6;l 0 0 5 0", A(Saha)),
            N(5, "Usta Çırak", "Ali dayının otuz yılı, yeni gelenin ilk gününe sığar.", "Maaş gideri %15 azalır, görevliler %15 hızlanır", 9000, 540, 1225, -129, "c -4 3 4;c 6 0 2.6;a -4 -10 8 0 180;a 6 -9 5 0 180", A(Vardiya)),
        };
    }
}

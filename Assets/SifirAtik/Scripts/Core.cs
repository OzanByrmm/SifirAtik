using System;
using UnityEngine;

namespace SifirAtik
{
    public enum Waste { Kagit, Plastik, Cam, Metal, Organik, Pil, Genel }
    public enum BinKind { Cop, GeriDonusum, Pil }
    public enum Area { Tumu, Bahce, Zemin, Kat1, Kat2, Kantin, Avlu, Basket, Hol, Siniflar, Atolyeler, Koridorlar, Spor, Konferans }
    public enum Duty { Hepsi, YerTemizligi, KutuBosaltma }
    public enum ZoneKind { Sinif, Atolye, Koridor, Merdiven, Kantin, RobotLab, Konferans, Spor, Oda, Bahce, AtikMerkezi, Kaldirim }

    /// <summary>Oyunun denge tabloları. Fiyat/maliyet ayarı için tek yer burası.</summary>
    public static class Data
    {
        public const int WasteCount = 7;
        public static readonly string[] WasteName = { "Kağıt", "Plastik", "Cam", "Metal", "Organik", "Pil / E-atık", "Genel Atık" };
        // Türkiye Sıfır Atık renk kodları: mavi kağıt, sarı plastik, yeşil cam, gri metal, kahverengi organik, kırmızı pil
        public static readonly Color[] WasteColor =
        {
            Hex("2F7DD1"), Hex("F2BE22"), Hex("3BA55D"), Hex("98A2AD"), Hex("8A5A34"), Hex("D23C3C"), Hex("3A3F45")
        };
        public static readonly float[] BasePrice = { 8, 14, 6, 28, 5, 35, -2 };

        public static readonly string[] BinName = { "Çöp Kutusu", "5'li Geri Dönüşüm Ünitesi", "Atık Pil Kutusu" };
        public static readonly string[] BinDesc =
        {
            "Her şeyi alır ama içindekiler karışır, ayrıştırmak gerekir.",
            "Kağıt, plastik, cam, metal ve organik ayrı toplanır.",
            "Pil ve elektronik atık için. Atölye katlarına koy."
        };
        public static readonly int[] BinCost = { 400, 1800, 600 };
        public static readonly int[] BinCap = { 25, 60, 20 };

        public static bool Accepts(BinKind k, Waste w) =>
            k == BinKind.Cop ? w == Waste.Genel : k == BinKind.Pil ? w == Waste.Pil : (int)w <= (int)Waste.Organik;

        public class Phase { public string name; public int start; public bool lesson, isBreak, lunch, exit; public int no; }
        public static readonly Phase[] Phases =
        {
            new Phase{name="Okula giriş", start=7*60+45},
            new Phase{name="1. ders", start=8*60+40, lesson=true, no=0},
            new Phase{name="Teneffüs", start=10*60, isBreak=true},
            new Phase{name="2. ders", start=10*60+45, lesson=true, no=1},
            new Phase{name="Öğle arası", start=12*60, isBreak=true, lunch=true},
            new Phase{name="3. ders", start=13*60+15, lesson=true, no=2},
            new Phase{name="Teneffüs", start=14*60+30, isBreak=true},
            new Phase{name="4. ders", start=15*60+15, lesson=true, no=3},
            new Phase{name="Okul çıkışı", start=16*60+30, exit=true},
        };
        public const int DayStart = 7 * 60 + 45, DayEnd = 18 * 60;

        public class Training { public string name, desc; public int cost; public float gain; public int minutes; }
        public static readonly Training[] Trainings =
        {
            new Training{name="Sıfır Atık Semineri", desc="Belediyeden bir eğitimci konferans salonunda anlatır.", cost=2500, gain=.16f, minutes=45},
            new Training{name="Geri Dönüşüm Atölyesi", desc="Uygulamalı ayrıştırma eğitimi. Öğrenciler deneyerek öğrenir.", cost=6000, gain=.32f, minutes=60},
            new Training{name="Çevre Mühendisi Kampanyası", desc="Uzman ekip ve okul çapında kampanya. En kalıcı etki.", cost=13000, gain=.55f, minutes=75},
        };

        public const int RobotCost = 6000, RobotKg = 15, RobotMinutes = 200, RobotUpkeep = 80;

        public class Cert { public string name; public int kg, robots, reward; public float aware, clean; }
        public static readonly Cert[] Certs =
        {
            new Cert{name="Temel Seviye", kg=300, aware=.30f, reward=3000},
            new Cert{name="Gümüş", kg=1500, aware=.50f, reward=7500},
            new Cert{name="Altın", kg=7000, aware=.70f, robots=1, reward=15000},
            new Cert{name="Platin", kg=20000, aware=.85f, robots=3, clean=85, reward=30000},
        };

        /// <summary>Kutudaki yanlış atık oranına göre partinin fiyat çarpanı. %30 üstünü alıcı kabul etmez.</summary>
        public const float CleanBatch = .05f, NormalBatch = .15f, RejectBatch = .30f, CleanBonus = 1.2f, DirtyPenalty = .5f, WrongSlot = .55f;
        /// <summary>Demo bitiş şartı: bu belge ve bu kadar kârlı gün.</summary>
        public const int DemoCert = 2, DemoProfitDays = 5;

        public static readonly string[] AreaName = { "Tüm okul", "Bahçe ve yollar", "Zemin kat", "1. kat", "2. kat", "Kantin", "Avlu", "Basket sahası", "Giriş holü", "Sınıflar", "Atölyeler", "Koridor ve merdiven", "Spor salonu", "Konferans salonu" };
        /// <summary>Listedeki sıra; sayılar kayıtta kullanıldığı için enum sırası değişmez.</summary>
        public static readonly Area[] AreaOrder = { Area.Tumu, Area.Kantin, Area.Avlu, Area.Hol, Area.Koridorlar, Area.Siniflar, Area.Atolyeler, Area.Spor, Area.Konferans, Area.Basket, Area.Bahce, Area.Zemin, Area.Kat1, Area.Kat2 };
        public static bool InArea(Area a, Zone o) => a switch
        {
            Area.Bahce => o.Outdoor, Area.Zemin => o.floor == 0, Area.Kat1 => o.floor == 1, Area.Kat2 => o.floor == 2, Area.Kantin => o.kind == ZoneKind.Kantin, Area.Avlu => o.name == "Avlu", Area.Basket => o.name == "Basket Sahası", Area.Hol => o.name == "Giriş Holü",
            Area.Siniflar => o.kind == ZoneKind.Sinif, Area.Atolyeler => o.kind == ZoneKind.Atolye, Area.Koridorlar => o.kind is ZoneKind.Koridor or ZoneKind.Merdiven, Area.Spor => o.kind == ZoneKind.Spor, Area.Konferans => o.kind == ZoneKind.Konferans, _ => true
        };
        public static readonly string[] DutyName = { "Her iş", "Yer temizliği", "Kutu boşaltma" };
        public static readonly string[] FirstNames = { "Ayşe", "Mehmet", "Fatma", "Hasan", "Zeynep", "Ali", "Emine", "Murat", "Hatice", "Osman", "Elif", "Kemal", "Sevgi", "Yusuf", "Gül", "İbrahim" };
        public static readonly string[] LastNames = { "Yılmaz", "Kaya", "Demir", "Şahin", "Çelik", "Aydın", "Arslan", "Doğan", "Koç", "Kurt", "Özkan", "Polat" };

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        public static string TL(float v) => (v < 0 ? "-" : "") + Mathf.Abs(Mathf.RoundToInt(v)).ToString("#,0", new System.Globalization.CultureInfo("tr-TR")) + " ₺";
        public static string Clock(float m) => ((int)m / 60 % 24).ToString("00") + ":" + ((int)m % 60).ToString("00");
    }
}

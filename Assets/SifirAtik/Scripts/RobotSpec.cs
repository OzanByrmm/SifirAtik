using UnityEngine;

namespace SifirAtik
{
    /// <summary>Robot tasarımı: gövde, toplama ağzı ve pil. Kayıtta tek sayı olarak durur.</summary>
    public struct RobotSpec
    {
        public int body, mouth, bat;
        public static readonly RobotSpec Default = new() { body = 1, mouth = 0, bat = 1 };
        /// <summary>0 eski kayıtlar içindir ve standart robotu verir.</summary>
        public int Code => 1 + body * 9 + mouth * 3 + bat;
        public static RobotSpec From(int c) => c <= 0 ? Default : new RobotSpec { body = (c - 1) / 9, mouth = (c - 1) / 3 % 3, bat = (c - 1) % 3 };
        public static readonly string[] Part = { "Gövde", "Ağız", "Pil" };
        public static readonly string[][] Name = { new[] { "Hafif", "Standart", "Ağır" }, new[] { "Fırça", "Geniş fırça", "Kıskaç" }, new[] { "Küçük", "Standart", "Büyük" } };
        public static readonly string[][] Note =
        {
            new[] { "Hızlı ama az taşır", "Dengeli", "Yavaş ama çok taşır" }, new[] { "Çöpü tek tek toplar", "Yanındaki çöpleri de alır", "Dolu kutuları 3 kat hızlı boşaltır" }, new[] { "Ucuz, sık şarj olur", "Dengeli", "Uzun gider, biraz yavaşlatır" }
        };
        static readonly int[][] Extra = { new[] { -1000, 0, 2000 }, new[] { 0, 1500, 1000 }, new[] { -500, 0, 1200 } };
        public int this[int p] { get => p == 0 ? body : p == 1 ? mouth : bat; set { if (p == 0) body = value; else if (p == 1) mouth = value; else bat = value; } }
        public int ExtraCost => Extra[0][body] + Extra[1][mouth] + Extra[2][bat];
        public int Cap => body == 0 ? 20 : body == 1 ? 30 : 55;
        public float Speed => (body == 0 ? 1.25f : body == 1 ? 1 : .8f) * (mouth == 1 ? .92f : 1) * (bat == 2 ? .93f : 1);
        public float Charge => bat == 0 ? .65f : bat == 1 ? 1 : 1.8f;
        /// <summary>Kıskaç, Robot Kol araştırması ister.</summary>
        public static bool Unlocked(int part, int i) => part != 1 || i != 2 || Game.I.Has(Tech.RobotKol);
        public string Title => $"{Name[0][body]} gövde, {Name[1][mouth].ToLower(new System.Globalization.CultureInfo("tr-TR"))}, {Name[2][bat].ToLower(new System.Globalization.CultureInfo("tr-TR"))} pil";
    }
}

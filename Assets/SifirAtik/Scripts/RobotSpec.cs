using System.Globalization;
using SifirAtik.Contracts;
using UnityEngine;

namespace SifirAtik
{
    /// <summary>FRC robotunun tasarımı: şasi, ağız, batarya ve sensör. Kayıtta tek sayı olarak durur; sayılar RobotPartSO dosyalarından gelir.</summary>
    public struct RobotSpec
    {
        public int body, mouth, bat, sensor; public const int Slots = 4;
        public static readonly RobotSpec Default = new() { body = 1, mouth = 0, bat = 1 };
        /// <summary>0 eski kayıtlar içindir ve standart robotu verir. Sensör sona eklendi: eski kodlar aynı robotu verir.</summary>
        public int Code => 1 + sensor * 27 + body * 9 + mouth * 3 + bat;
        public static RobotSpec From(int c) => c <= 0 ? Default : new RobotSpec { sensor = Mathf.Min(2, (c - 1) / 27), body = (c - 1) / 9 % 3, mouth = (c - 1) / 3 % 3, bat = (c - 1) % 3 };
        public static readonly string[] SlotName = { "Şasi", "Ağız", "Batarya", "Sensör" };
        static RobotPartSO[,] table; static RobotPartSO blank;
        public static RobotPartSO Part(int slot, int i)
        {
            if (table == null || !table[0, 0]) { table = new RobotPartSO[Slots, 3]; foreach (var p in Catalog.Parts) if ((int)p.slot < Slots && p.order % 10 < 3) table[(int)p.slot, p.order % 10] = p; }
            var r = table[slot, i]; if (r) return r; if (!blank) { blank = ScriptableObject.CreateInstance<RobotPartSO>(); blank.title = "Parça yok"; blank.description = ""; } return blank;
        }
        RobotPartSO P(int s) => Part(s, this[s]);
        public int this[int p] { get => p switch { 0 => body, 1 => mouth, 2 => bat, _ => sensor }; set { if (p == 0) body = value; else if (p == 1) mouth = value; else if (p == 2) bat = value; else sensor = value; } }
        public int ExtraCost => P(0).cost + P(1).cost + P(2).cost + P(3).cost;
        public int Cap => Mathf.Max(5, P(0).capacity);
        public float Speed => P(0).speed * P(1).speed * P(2).speed * P(3).speed;
        public float Charge => P(0).energy * P(1).energy * P(2).energy * P(3).energy;
        /// <summary>Yıpranma hızı: 1 standart robot.</summary>
        public float Wear => P(0).wear * P(1).wear * P(2).wear * P(3).wear;
        /// <summary>Topladığını türüne ayırma oranına eklenir.</summary>
        public float Sort => P(3).sort;
        public static bool Unlocked(int slot, int i) { int t = Part(slot, i).tech; return t < 0 || t >= Tech.All.Length || Game.I.Has(t); }
        public static string Need(int slot, int i) => Tech.All[Part(slot, i).tech].name + " araştırması gerekli";
        static readonly CultureInfo Tr = new("tr-TR");
        public string Title => $"{P(0).title} şasi, {P(1).title.ToLower(Tr)}, {P(2).title.ToLower(Tr)} batarya";
    }
}

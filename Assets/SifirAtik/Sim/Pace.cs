using UnityEngine;

namespace SifirAtik
{
    /// <summary>Oyunun temposu: 100 günlük yıla yayılan bütün denge ayarları burada durur.</summary>
    public static class Pace
    {
        /// <summary>Öğrenme hızı ve her gece unutulan pay.</summary>
        public const float Learn = .35f, Forget = .016f;
        /// <summary>Yıl boyunca okul kalabalıklaşır: son gün çöp bu oranda fazladır.</summary>
        public const float WasteGrowth = .5f;
        /// <summary>Araştırma ağacında soldan sağa her sütunun ücret ve süre çarpanı.</summary>
        static readonly float[] cost = { 1, 1.7f, 3, 4.5f }, time = { 1, 1.7f, 2.8f, 4 };
        static int Column(int t) => Tech.All[t].pos.x < 300 ? 0 : Tech.All[t].pos.x < 650 ? 1 : Tech.All[t].pos.x < 1000 ? 2 : 3;
        public static int Cost(int t) => Mathf.RoundToInt(Tech.All[t].cost * cost[Column(t)] / 500) * 500;
        public static float Minutes(int t) => Tech.All[t].minutes * time[Column(t)];
        public static float Waste(int yearDay) => 1 + WasteGrowth * Mathf.Clamp01((yearDay - 5) / 95f);
        /// <summary>İtibar yükseldikçe artması zorlaşır; düşüş hep aynıdır.</summary>
        public static float Rep(float gain, float now) => gain <= 0 ? gain : gain * Mathf.Lerp(1.2f, .15f, now / 100);
    }
}

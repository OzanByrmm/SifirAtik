using System;
using UnityEngine;

namespace SifirAtik
{
    /// <summary>Oyun boyunca biriken sayılar. İpuçları ve istatistik bunları okur.</summary>
    [Serializable] public class Stats { public int picked, robotPicked, emptied, clean, dirty, full, hand, wrong, cleanDays; public float bestNet, bestClean, storage; }

    /// <summary>Araştırmayı oyuna bağlayan kısım: ipuçları, takım seviyesi ve sonu gelmeyen Ar-Ge.</summary>
    public partial class Game
    {
        /// <summary>Tür başına ayrılmış toplam kg.</summary>
        public readonly float[] kg = new float[Data.WasteCount]; [NonSerialized] public Stats stat = new();
        /// <summary>Bulunan ipuçları: araştırmanın süresini kısaltır.</summary>
        public readonly bool[] hint = new bool[Tech.All.Length]; public const float HintCut = .6f;
        /// <summary>Dal başına tamamlanan sonsuz Ar-Ge sayısı.</summary>
        public readonly int[] ard = new int[5];
        public int Ard(int t) => ard[t - Tech.Endless];

        public int Cost(int t) => !Tech.IsEndless(t) ? Tech.All[t].cost : Mathf.RoundToInt(Tech.All[t].cost * Mathf.Pow(1.35f, Ard(t)) / 500) * 500;
        public float Minutes(int team, int t)
        {
            float m = Tech.All[t].minutes * (Tech.Expert(team, Tech.All[t].branch) ? .75f : 1) * (1 - .05f * (teams[team].Level - 1)); if (Tech.IsEndless(t)) return m * (1 + .1f * Ard(t));
            return hint[t] ? m * HintCut : m;
        }
        /// <summary>Oyuncunun oynarken yerine getirdiği küçük hedef: yazı, şu anki değer, gereken değer.</summary>
        public (string text, float cur, float need) Hint(int t)
        {
            int Units(Predicate<Bin> p) => bins.FindAll(b => b.kind == BinKind.GeriDonusum && p(b)).Count;
            return t switch
            {
                Tech.Robot => ("Depoda 15 kg metal ayır", kg[3], 15), Tech.Goruntu => ("Robotlar 150 çöp toplasın", stat.robotPicked, 150), Tech.Batarya => ("50 kg pil ve e-atık ayır", kg[5], 50), Tech.Motor => ("2 robot üret", robotsBuilt, 2),
                Tech.RobotKol => ("60 kutu boşalt", stat.emptied, 60), Tech.Sensor => ("Bir kutu ağzına kadar dolsun", stat.full, 1), Tech.Bant => ("800 kg atığı elde ayır", stat.hand, 800), Tech.Etiket => ("Kutularda 25 yanlış atık çıksın", stat.wrong, 25),
                Tech.Elci => ("2 eğitim ver", trainingsDone, 2), Tech.Radyo => ("2 Sıfır Atık afişi as", posters, 2), Tech.Yaris => ("Sınıf liginde bir hafta tamamla", leagueWeeks, 1), Tech.Depozito => ("400 kg plastik ayır", kg[1], 400),
                Tech.Kultur => ("Okul bilincini %60 yap", Mathf.Round(Awareness * 100), 60), Tech.Cekcek => ("Yerden 700 çöp toplat", stat.picked, 700), Tech.Rota => ("2 çalışana bölge ver", collectors.FindAll(c => c.area != Area.Tumu).Count, 2),
                Tech.Sikistirma => ("6 geri dönüşüm ünitesi koy", Units(_ => true), 6), Tech.Istasyon => ("1. ve 2. kata geri dönüşüm ünitesi koy", Mathf.Min(1, Units(b => map.zones[b.zone].floor == 1)) + Mathf.Min(1, Units(b => map.zones[b.zone].floor == 2)), 2),
                Tech.SifirTasma => ("5 günü %90 temizlikle bitir", stat.cleanDays, 5), Tech.Yikama => ("Bir parti kirli çıksın", stat.dirty, 1), Tech.Balya => ("Depoyu %90 doldur", Mathf.Floor(stat.storage * 100), 90), Tech.Fabrika => ("8 temiz parti çıkar", stat.clean, 8),
                Tech.Kooperatif => ("30.000 ₺ satış yap", totalSales, 30000), Tech.Optik => ("4.000 kg atık geri kazan", recycledKg, 4000), Tech.Suru => ("5 robotun olsun", Robots, 5), Tech.Kompost => ("40 kg organik atık ayır", kg[4], 40), Tech.Bahce => ("250 kg organik atık ayır", kg[4], 250),
                Tech.Gunes => ("Bir günü 3.000 ₺ kârla bitir", Mathf.Max(0, stat.bestNet), 3000), Tech.Onarim => ("100 kg pil ve e-atık ayır", kg[5], 100), Tech.Sergi => ("Okul bilincini %50 yap", Mathf.Round(Awareness * 100), 50), Tech.Kampus => ("Gümüş belgeyi al", cert, 2), Tech.Palet => ("Robotlar 60 çöp toplasın", stat.robotPicked, 60), _ => ("", 0, 1)
            };
        }
        /// <summary>Yeni ipucu bulunduysa haber verir; araştırma sürüyorsa kalan süre hemen kısalır.</summary>
        void CheckHints()
        {
            stat.storage = Mathf.Max(stat.storage, (float)StorageUsed / storageCap);
            for (int i = 0; i < Tech.All.Length; i++)
            {
                if (hint[i] || tech[i] || Tech.IsEndless(i)) continue; var h = Hint(i); if (h.cur < h.need) continue; hint[i] = true; version++;
                var t = Array.Find(teams, x => x.project == i); if (t != null) t.need = t.progress + (t.need - t.progress) * HintCut;
                if (State(i) is TechState.Acik or TechState.Sirada or TechState.Suruyor) Toast($"İpucu bulundu: {Tech.All[i].name} %40 daha kısa sürecek.");
            }
        }
        /// <summary>Takımı deneyimlendirir; her seviye işleri %5 hızlandırır.</summary>
        void Gain(Team t, int xp) { int l = t.Level; t.xp += xp; if (t.Level > l) Toast($"{t.name} {t.Level}. seviyeye çıktı."); }

        // Sonsuz Ar-Ge'nin etkileri tek yerde
        public float TrainBoost => 1 + .08f * ard[0]; public float WorkerBoost => 1 + .04f * ard[1]; public float PriceBoost => 1 + .04f * ard[2]; public float RobotBoost => 1 + .05f * ard[3]; public float GreenIncome => 250 * ard[4];
        /// <summary>Kabaca eşdeğeri: 1 ton geri dönüşen kâğıt 17 ağaç.</summary>
        public float Trees => kg[0] * .017f;
    }
}

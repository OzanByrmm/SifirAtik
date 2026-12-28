using UnityEngine;

namespace SifirAtik
{
    public class Bin : MonoBehaviour
    {
        public BinKind kind; public int zone;
        public int[] sorted = new int[Data.WasteCount], mixed = new int[Data.WasteCount];
        public Collector claimed; public int right, wrong;
        Renderer[] rends; Transform marker; Material markMat; bool shown = true;

        public int Count { get { int s = 0; for (int i = 0; i < Data.WasteCount; i++) s += sorted[i] + mixed[i]; return s; } }
        public int Cap => Mathf.RoundToInt(Data.BinCap[(int)kind] * (Game.I.Has(Tech.Sensor) ? 1.5f : 1) * (Game.I.Has(Tech.Sikistirma) ? 1.6f : 1));
        public float Fill => (float)Count / Cap;
        /// <summary>Kutudaki yanlış atık oranı. Yıkama istasyonu 8 puan düşürür. Karışık çöp kutusunda anlamı yoktur.</summary>
        public float Dirt { get { if (kind == BinKind.Cop || Count == 0) return 0; int m = 0; foreach (int x in mixed) m += x; return Mathf.Max(0, (float)m / Count - (Game.I.Has(Tech.Yikama) ? .08f : 0)); } }
        public Waste WorstWaste { get { int w = 0; for (int i = 1; i < mixed.Length; i++) if (mixed[i] > mixed[w]) w = i; return (Waste)w; } }
        public static float BatchPrice(float dirt) => dirt <= Data.CleanBatch ? Game.I.Has(Tech.Fabrika) ? 1.5f : Data.CleanBonus : dirt <= Data.NormalBatch ? 1 : Data.DirtyPenalty;
        public static string DirtText(float d) => d <= Data.CleanBatch ? "temiz" : d <= Data.NormalBatch ? "normal" : d <= Data.RejectBatch ? "kirli, yarı fiyat" : "alıcı almaz";
        public bool Full => Count >= Cap;

        public static Bin Create(BinKind k, int zone, Vector3 p, float yaw)
        {
            var g = new GameObject(Data.BinName[(int)k]); g.transform.SetParent(Game.I.transform); g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
            var b = g.AddComponent<Bin>(); b.kind = k; b.zone = zone; Art.Bin(g.transform, k);
            var m = Art.Make("isaret", g.transform, x => { x.Ball(new Vector3(0, .3f, 0), new Vector3(.14f, .2f, .14f), Color.red, .3f); x.Ball(Vector3.zero, new Vector3(.12f, .1f, .12f), Color.red, .3f); });
            b.marker = m.transform; b.marker.localPosition = new Vector3(0, k == BinKind.GeriDonusum ? 2.2f : 1.5f, 0);
            Game.I.bins.Add(b); return b;
        }
        public Vector3 UsePoint() => Game.I.map.zones[zone].Clamp(transform.position + transform.forward * .8f + transform.right * Random.Range(-.6f, .6f), .3f);
        /// <summary>knows: öğrenci doğru bölmeyi biliyor. Bilmeyen, geri dönüşüm ünitesinde yanlış bölmeyi seçip partiyi kirletebilir.</summary>
        public bool Put(Waste w, bool knows)
        {
            if (Count + 1 == Cap) Game.I.stat.full++;
            if (Data.Accepts(kind, w) && kind != BinKind.Cop && (knows || Random.value > Data.WrongSlot)) { sorted[(int)w]++; right++; Game.I.rightToday++; return true; }
            else { mixed[(int)w]++; if (w != Waste.Genel) { wrong++; Game.I.wrongToday++; Game.I.stat.wrong++; } else Game.I.rightToday++; }
            return false;
        }
        /// <summary>Rüzgârın savurduğu tek parça; kutu boşsa -1.</summary>
        public int TakeOne() { for (int i = 0, s = Random.Range(0, Data.WasteCount); i < Data.WasteCount; i++) { int k = (s + i) % Data.WasteCount; if (mixed[k] > 0) { mixed[k]--; return k; } if (sorted[k] > 0) { sorted[k]--; return k; } } return -1; }
        void Update()
        {
            bool vis = Game.I.map.Visible(zone);
            if (rends == null || vis != shown) { shown = vis; rends ??= GetComponentsInChildren<Renderer>(); foreach (var r in rends) r.enabled = vis; }
            float f = Fill; marker.localScale = f > .75f ? Vector3.one * (1 + Mathf.Sin(Time.unscaledTime * 6) * .15f) * (Full ? 1.5f : .8f) : Vector3.zero;
        }
    }

    public class Litter { public Waste type; public int zone; public Vector3 pos; public GameObject go; public Agent claimed; public bool gone, flying; }
}

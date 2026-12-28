using UnityEngine;

namespace SifirAtik
{
    /// <summary>Atık merkezindeki yığınları stok miktarına göre büyütür.</summary>
    public class StockPiles : MonoBehaviour
    {
        public Material lit; readonly Transform[] pile = new Transform[Data.WasteCount]; Transform mixed; float t;
        void Start()
        {
            for (int i = 0; i < Data.WasteCount; i++) { pile[i] = Pile(Data.WasteColor[i], i); pile[i].position = Game.I.map.stockSpots[i]; }
            mixed = Pile(Data.Hex("4A4F55"), 9); mixed.position = Game.I.map.dropSpot + new Vector3(0, 0, 4.2f);
        }
        Transform Pile(Color c, int seed) => Art.Make("yigin" + seed, transform, k =>
        {
            var r = new System.Random(seed); float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            for (int i = 0; i < 26; i++) { float a = R(0, 6.28f), d = R(0, 1); k.Box(new Vector3(Mathf.Cos(a) * d * 1.1f, (1 - d) * .9f + .15f, Mathf.Sin(a) * d * 1.3f), Vector3.one * R(.3f, .55f), Color.Lerp(c, Color.white, i % 3 * .15f), .3f, Quaternion.Euler(R(0, 90), R(0, 90), R(0, 90))); }
        }).transform;
        void Update()
        {
            if ((t -= Time.deltaTime) > 0) return; t = .3f; var g = Game.I;
            static Vector3 S(int kg) => kg == 0 ? Vector3.zero : new Vector3(1, 1, 1) * Mathf.Clamp(.35f + Mathf.Sqrt(kg) * .07f, .35f, 1.15f);
            for (int i = 0; i < pile.Length; i++) pile[i].localScale = S(g.stock[i]); mixed.localScale = S(g.MixedTotal);
        }
    }
}

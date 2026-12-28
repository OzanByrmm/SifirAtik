using UnityEngine;

namespace SifirAtik
{
    /// <summary>Araştırmaların okulda gözle görünen karşılığı: paneller, sebze yatakları, kompost, pres.</summary>
    public class Upgrades : MonoBehaviour
    {
        readonly GameObject[] built = new GameObject[Tech.All.Length]; int seen = -1;
        void Update()
        {
            var g = Game.I; if (seen == g.version) return; seen = g.version;
            foreach (int t in new[] { Tech.Kompost, Tech.Bahce, Tech.Gunes, Tech.Balya, Tech.Yikama })
            {
                if (g.Has(t) && !built[t]) built[t] = Make(t); else if (!g.Has(t) && built[t]) Destroy(built[t]);
            }
        }
        GameObject Make(int t)
        {
            var parent = t == Tech.Gunes ? Game.I.map.facade[2].transform : transform; Color wood = Data.Hex("A87B4C"), soil = Data.Hex("5B4330"), steel = Data.Hex("AEB7BE"), dark = Data.Hex("33383E");
            return Art.Make("yukseltme" + t, parent, k =>
            {
                switch (t)
                {
                    case Tech.Kompost:
                        for (int i = 0; i < 3; i++) { float x = -49 + i * 2.6f; k.Box(x, .55f, -46, 2.2f, 1.1f, 2, wood); k.Box(x, 1.12f, -46, 1.9f, .12f, 1.7f, i == 2 ? Data.Hex("7DA24B") : soil); for (int j = 0; j < 3; j++) k.Box(x, .25f + j * .33f, -44.98f, 2.24f, .06f, .05f, dark); }
                        break;
                    case Tech.Bahce:
                        for (int i = 0; i < 4; i++)
                        {
                            float x = -39 + i * 4.2f; k.Box(x, .22f, -46, 3, .44f, 6, wood); k.Box(x, .45f, -46, 2.7f, .06f, 5.7f, soil);
                            for (int r = 0; r < 3; r++) for (int j = 0; j < 7; j++) { var p = new Vector3(x - .85f + r * .85f, .62f, -48.4f + j * .8f); k.Ball(p, new Vector3(.27f, .24f, .27f), Data.Hex(i % 2 == 0 ? "6FA93C" : "3F8A46"), 0, 7, 5); if (i % 2 == 1) k.Ball(p + new Vector3(.12f, .16f, -.12f), Vector3.one * .1f, Data.Hex(i == 1 ? "D8392B" : "F2A31B"), .4f, 6, 4); }
                        }
                        break;
                    case Tech.Gunes:
                        var tilt = Quaternion.Euler(-24, 0, 0);
                        foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 9; i++) for (int j = 0; j < 2; j++)
                                {
                                    var c = new Vector3(s * (31.5f + j * 7), 13.1f, -21.5f + i * 5); k.Box(c, new Vector3(5.8f, .12f, 3), Data.Hex("1C3C66"), .9f, tilt); k.Box(c + tilt * new Vector3(0, .07f, 0), new Vector3(5.8f, .03f, .06f), steel, .5f, tilt);
                                    for (int q = -1; q <= 1; q++) k.Box(c + tilt * new Vector3(q * 1.45f, .07f, 0), new Vector3(.06f, .03f, 3), steel, .5f, tilt); foreach (float x in new[] { -2.4f, 2.4f }) k.Box(c + new Vector3(x, -.6f, 0), new Vector3(.12f, 1.2f, .12f), steel, .5f);
                                }
                        break;
                    case Tech.Balya:
                        k.Box(73.2f, 1.1f, -3.4f, 2.6f, 2.2f, 2, Data.Hex("2E7D4F"), .4f); k.Box(73.2f, 2.5f, -3.4f, 1.1f, .9f, 1.1f, steel, .6f); k.Box(73.2f, .6f, -4.6f, 2, .9f, .6f, dark);
                        for (int i = 0; i < 3; i++) k.Box(70.6f, .45f + i / 2 * .85f, -4.2f + i % 2 * 1.2f, 1.3f, .8f, 1, Data.WasteColor[i], .1f);
                        break;
                    case Tech.Yikama:
                        k.Box(54.4f, .55f, -4.3f, 2.6f, 1.1f, 1.2f, steel, .7f); k.Box(54.4f, 1.12f, -4.3f, 2.2f, .06f, .9f, Data.Hex("4FB4DC"), .95f); foreach (float x in new[] { -.6f, .6f }) k.Cyl(new Vector3(54.4f + x, 1.1f, -4.8f), .05f, .05f, .7f, dark, .5f, 7);
                        break;
                }
            });
        }
    }
}

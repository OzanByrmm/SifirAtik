using System;
using System.Collections.Generic;
using UnityEngine;

namespace SifirAtik
{
    /// <summary>Sınıflar arası lig: beş günde bir, atığını en doğru ayıran sınıf ödül alır.</summary>
    public partial class Game
    {
        public const int Week = 5; public readonly int[] lgRight = new int[21], lgAll = new int[21];
        [NonSerialized] public int leagueWeeks, champion = -1; bool leagueDue;
        List<int> classes; List<int> Classes => classes ??= map.All(ZoneKind.Sinif);
        public string ClassName(int c) => map.zones[Classes[c]].name; public int ClassZone(int c) => Classes[c];
        /// <summary>Az atık atan sınıf tek doğruyla birinci olmasın diye herkes 10 orta halli atışla başlar.</summary>
        public float Score(int c) => (lgRight[c] + 4f) / (lgAll[c] + 10f);
        public void LeagueThrow(int c, bool right) { if (c >= lgAll.Length) return; lgAll[c]++; if (right) lgRight[c]++; }
        public List<int> Ranking() { var l = new List<int>(); for (int i = 0; i < lgAll.Length; i++) l.Add(i); l.Sort((a, b) => Score(b).CompareTo(Score(a))); return l; }
        public int LeagueLeft => Week - (day - 1) % Week;
        /// <summary>Yeni hafta sabahı kazanan belli olur; ödül penceresi gün başlayınca açılır.</summary>
        void LeagueMorning() { if ((day - 1) % Week != 0 || day == 1) return; int sum = 0; foreach (int x in lgAll) sum += x; if (sum < 40) return; champion = Ranking()[0]; leagueWeeks++; leagueDue = true; }
        void LeagueReset() { Array.Clear(lgRight, 0, lgRight.Length); Array.Clear(lgAll, 0, lgAll.Length); }
    }

    /// <summary>Kazanan sınıfın önünde duran kupa.</summary>
    public class LeagueCup : MonoBehaviour
    {
        int seen = -1; GameObject cup;
        void Update()
        {
            int c = Game.I.champion; if (c == seen) return; seen = c; if (cup) Destroy(cup); if (c < 0) return; var o = Game.I.map.zones[Game.I.ClassZone(c)];
            cup = Art.Make("kupa", Game.I.map.interior[o.floor].transform, k =>
            {
                Color gold = Data.Hex("F2B632"), dark = Data.Hex("4A3524"); k.Box(0, .3f, 0, .8f, .6f, .8f, dark, .2f); k.Box(0, .32f, -.41f, .5f, .2f, .02f, gold, .7f); k.Cyl(new Vector3(0, .6f, 0), .28f, .2f, .1f, gold, .8f, 14); k.Cyl(new Vector3(0, .7f, 0), .07f, .07f, .3f, gold, .8f, 10); k.Cyl(new Vector3(0, 1f, 0), .16f, .42f, .62f, gold, .8f, 16);
                foreach (int s in new[] { -1, 1 }) { k.Box(s * .52f, 1.45f, 0, .3f, .07f, .08f, gold, .8f); k.Box(s * .64f, 1.28f, 0, .07f, .38f, .08f, gold, .8f); k.Box(s * .48f, 1.12f, 0, .34f, .07f, .08f, gold, .8f); }
            });
            cup.transform.position = new Vector3((o.x0 + o.x1) / 2, o.Y, o.z1 - 1.3f);
        }
    }
}

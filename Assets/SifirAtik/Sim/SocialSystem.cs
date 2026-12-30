using System;
using System.Collections.Generic;
using SifirAtik.Contracts;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SifirAtik
{
    /// <summary>Öğrenci ve belediye paylaşımları. Okulda olan bitene göre kendiliğinden yazılır.</summary>
    public sealed class SocialSystem : ISimSystem, ISnapshot
    {
        [Serializable] public class Post { public string who, text; public int day, minute, zone, likes; public bool official; }
        [Serializable] class State { public List<Post> feed = new(); public List<string> k = new(); public List<int> v = new(); public int seen; }
        readonly Game g; public readonly List<Post> feed = new(); readonly Dictionary<string, int> last = new(); int lastAt = -999; public string Id => "paylasim"; public string Key => Id; public int Order => 30;
        /// <summary>Oyuncunun daha görmediği paylaşım sayısı.</summary>
        public int Unread; public int Version { get; private set; }
        public SocialSystem(Game game)
        {
            g = game; g.bus.Subscribe<SocialTrigger>(t => Say(t.Id, t.Zone, t.Subject, true)); g.bus.Subscribe<RobotBroke>(r => Say("robot_ariza", r.Zone, r.Name, true));
            g.bus.Subscribe<HazardChanged>(h => { if (h.Active && !h.Hidden) Say("hava_" + h.Id, -1, "", false); });
        }
        int Now => g.day * 1440 + (int)g.minute;
        /// <summary>force: arada bekleme süresine bakmaz (yarışma sonucu gibi haberler).</summary>
        public bool Say(string trigger, int zone = -1, string subject = "", bool force = false)
        {
            if (!force && Now - lastAt < 100) return false; int sum = 0; SocialPostSO pick = null; int r;
            foreach (var p in Catalog.Posts) if (Fits(p, trigger, force)) sum += Mathf.Max(1, p.weight); if (sum == 0) return false; r = Random.Range(0, sum);
            foreach (var p in Catalog.Posts) if (Fits(p, trigger, force)) { r -= Mathf.Max(1, p.weight); if (r < 0) { pick = p; break; } }
            string yer = zone >= 0 ? g.map.zones[zone].name : "Okul", s = pick.variants[Random.Range(0, pick.variants.Length)].Replace("{yer}", yer).Replace("{konu}", subject); last[pick.id] = Now; lastAt = Now;
            feed.Insert(0, new Post { who = pick.account, text = s, day = g.day, minute = (int)g.minute, zone = zone, official = pick.official, likes = Mathf.RoundToInt(Random.Range(8, 60) * (.5f + g.itibar / 60)) }); if (feed.Count > 30) feed.RemoveAt(30); Unread++; Version++; g.Rep(pick.reputation); return true;
        }
        bool Fits(SocialPostSO p, string trigger, bool force) => p.trigger == trigger && p.variants.Length > 0 && (force || !last.TryGetValue(p.id, out int t) || Now - t > p.cooldownDays * 1440);
        public void DayStart(int day) { if (g.Holiday) Say("tatil", -1, g.Special.title, true); }
        public void Tick(int day, int minute)
        {
            if (minute % 45 != 0 || g.night || g.Holiday || minute < 510) return; var o = g.odor;
            if (o.Get(o.Worst) > 45 && Random.value < .7f) { Say("koku", o.Worst); return; }
            if (g.Clean < 65 && g.litter.Count > 0) { Say("kirli", g.litter[Random.Range(0, g.litter.Count)].zone); return; }
            float r = Random.value; if (g.moral < 40 && r < .5f) Say("mutsuz"); else if (g.moral > 74 && r < .3f) Say("mutlu"); else if (g.Clean > 93 && r < .3f) Say("temiz"); else if (g.itibar > 65 && r < .4f) Say("itibar"); else if (r > .82f) Say("gunluk");
        }
        public string Capture() { var s = new State { feed = feed, seen = Unread }; foreach (var x in last) { s.k.Add(x.Key); s.v.Add(x.Value); } return JsonUtility.ToJson(s); }
        public void Restore(string json) { ResetState(); var s = JsonUtility.FromJson<State>(json); if (s == null) return; feed.AddRange(s.feed); Unread = s.seen; for (int i = 0; i < s.k.Count && i < s.v.Count; i++) last[s.k[i]] = s.v[i]; Version++; }
        public void ResetState() { feed.Clear(); last.Clear(); Unread = 0; lastAt = -999; Version++; }
    }
}

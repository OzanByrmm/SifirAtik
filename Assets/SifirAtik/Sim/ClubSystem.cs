using System;
using System.Collections.Generic;
using SifirAtik.Contracts;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SifirAtik
{
    public enum Ask { Acik, Tam, Yarim, Red, Basarili, Basarisiz }

    /// <summary>Kulüpler: bütçe talepleri, rütbe, günlük katkı, çatışma ve pasifleşme.</summary>
    public sealed class ClubSystem : ISimSystem, ISnapshot
    {
        [Serializable] public class Club { public string id; public int xp, members, last; public float active = 55; public bool passive; }
        [Serializable] public class Request { public string club, goal; public int cost, due, result; public Ask state; public bool Waiting => state is Ask.Tam or Ask.Yarim; }
        [Serializable] class State { public List<Club> clubs = new(); public List<Request> asks = new(); }
        readonly Game g; public readonly List<Club> clubs = new(); public readonly List<Request> asks = new(); public string Id => "kulupler"; public string Key => Id; public int Order => 20;
        public ClubSystem(Game game) { g = game; ResetState(); g.bus.Subscribe<HazardChanged>(AfterStorm); }
        public static ClubSO Def(Club c) => Catalog.Club(c.id); public static ClubGoalSO Def(Request r) => Catalog.Goal(r.club, r.goal);
        public Club Find(string id) => clubs.Find(c => c.id == id);
        public int Rank(Club c) { var d = Def(c); int r = 0; for (int i = 0; i < d.rankXp.Length; i++) if (c.xp >= d.rankXp[i]) r = i; return r; }
        public static readonly string[] RankName = { "Yeni", "Gelişen", "Güçlü", "Efsane" };
        public int Open { get { int n = 0; for (int i = 0; i < asks.Count; i++) if (asks[i].state == Ask.Acik) n++; return n; } }
        /// <summary>Aktif kulüplerin bu türdeki toplam katkısı.</summary>
        public float Perk(ClubPerk p) { float s = 0; for (int i = 0; i < clubs.Count; i++) { var c = clubs[i]; var d = Def(c); if (!c.passive && d.perk == p) s += d.perkPower * (1 + .5f * Rank(c)) * Mathf.Clamp01(c.active / 60); } return s; }

        public float Chance(Request r, bool full)
        {
            var c = Find(r.club); var d = Def(r); float p = d.baseChance + Rank(c) * .07f + (c.active - 50) / 250 + (g.moral - 60) / 400 - (full ? 0 : .22f);
            if (d.needsRobot) p += g.collectors.Exists(x => x.robot && x.state != Collector.S.Arizali) ? .12f : -.12f; return Mathf.Clamp(p, .05f, .95f);
        }
        public int Price(Request r, bool full) => full ? r.cost : r.cost / 2;
        public bool Support(Request r, bool full)
        {
            if (r.state != Ask.Acik) return false; var d = Def(r); var c = Find(r.club);
            if (!g.gate.CanRun(d.travel ? ActionKind.Organize | ActionKind.Travel : ActionKind.Organize, out var why)) { g.Toast(why, true); return false; }
            if (!g.Pay(Price(r, full), "Kulüpler")) return false; r.state = full ? Ask.Tam : Ask.Yarim; c.last = g.day; c.active = Mathf.Min(100, c.active + (full ? 18 : 8)); g.Mood(full ? 1 : 0);
            foreach (var o in Def(c).rivals)
            {   // Aynı günlerde bütçe bekleyen rakip kulüp küser
                var rc = o ? Find(o.id) : null; if (rc == null) continue; rc.active = Mathf.Max(0, rc.active - 5); if (asks.Exists(x => x.club == rc.id && x.state == Ask.Acik)) { rc.active = Mathf.Max(0, rc.active - 10); g.Toast($"{o.title} bütçe önce sana gitti diye kırıldı.", true); }
            }
            g.version++; return true;
        }
        public void Reject(Request r, bool late = false)
        {
            if (r.state != Ask.Acik) return; r.state = Ask.Red; var c = Find(r.club); c.active = Mathf.Max(0, c.active - 18); g.Mood(-1.5f); g.Toast(late ? $"{Def(c).title}: {Def(r).title} için süre doldu." : $"{Def(c).title} bu kez bütçe alamadı.", true); g.version++;
        }
        /// <summary>Pasif kulübü yeniden toplar.</summary>
        public const int WakeCost = 400;
        public void Wake(Club c) { if (!c.passive || !g.Pay(WakeCost, "Kulüpler")) return; c.passive = false; c.active = 45; c.last = g.day; g.Toast($"{Def(c).title} yeniden toplandı."); g.version++; }

        public Request Raise(ClubSO club, ClubGoalSO goal, int due, int result)
        {
            var r = new Request { club = club.id, goal = goal.id, cost = goal.cost, due = due, result = result }; asks.Add(r); g.bus.Publish(new ClubRequestOpened(club.id, goal.id, goal.cost, due)); g.Toast($"{club.title} bütçe istiyor: {goal.title}"); g.version++; return r;
        }
        public void DayStart(int day)
        {
            int y = g.YearDay; bool shut = !g.gate.CanRun(ActionKind.Organize, out _); asks.RemoveAll(r => r.state >= Ask.Red && r.result < day - 5);
            foreach (var r in asks) if (r.state == Ask.Acik && shut) { r.due++; r.result = Mathf.Max(r.result, r.due); } // kilit günleri başvuru süresinden sayılmaz
            for (int i = asks.Count - 1; i >= 0; i--) { var r = asks[i]; if (r.state == Ask.Acik && r.due < day) Reject(r, true); else if (r.Waiting && r.result <= day) Finish(r); }
            foreach (var c in clubs)
            {
                var d = Def(c); if (c.passive) continue; c.active = Mathf.Clamp(c.active - .9f + (g.moral - 55) * .02f, 0, 100);
                if (day - c.last > d.passiveAfterDays && c.active < 32) { c.passive = true; g.Toast($"{d.title} ilgisizlikten dağıldı.", true); g.bus.Publish(new SocialTrigger("kulup_pasif", -1, d.title)); continue; }
                c.members = Mathf.RoundToInt(d.startMembers * (.6f + c.active / 125) + Rank(c) * 4);
                foreach (var o in d.goals) if (o && o.openDay == y && Rank(c) >= o.minRank && !asks.Exists(x => x.goal == o.id && x.state < Ask.Red)) Raise(d, o, day + o.dueDay - o.openDay, day + o.resultDay - o.openDay);
            }
            float h = Perk(ClubPerk.Aliskanlik); if (h > 0) foreach (var s in g.students) s.Learn(h * .3f, h); g.Rep(Perk(ClubPerk.Itibar));
        }
        void Finish(Request r)
        {
            var c = Find(r.club); var d = Def(c); var o = Def(r); bool ok = Random.value < Chance(r, r.state == Ask.Tam); r.state = ok ? Ask.Basarili : Ask.Basarisiz; var e = ok ? o.success : o.failure; int rank = Rank(c);
            if (e.money != 0) g.Money(e.money, "Kulüpler"); g.Rep(e.reputation); g.Mood(e.morale); c.xp += e.xp; c.active = Mathf.Clamp(c.active + (ok ? 12 : -8), 0, 100); if (ok) g.yearWins++;
            if (e.waste != 1 || e.research != 1) g.AddEffect(o.title, e.days, e.waste, 1, e.research); g.Toast($"{d.title}, {o.title}: {(ok ? "başardı!" : "bu kez olmadı.")} {e.text}", !ok); if (Rank(c) > rank) g.Toast($"{d.title} artık {RankName[Rank(c)].ToLower(new System.Globalization.CultureInfo("tr-TR"))} bir kulüp.");
            g.bus.Publish(new ClubResult(r.club, r.goal, ok)); g.bus.Publish(new SocialTrigger(ok ? "kulup_basari" : "kulup_kayip", Zone(d), o.title)); g.version++;
        }
        public int Zone(ClubSO d) => string.IsNullOrEmpty(d.zoneName) ? -1 : g.map.zones.FindIndex(z => z.name == d.zoneName);
        /// <summary>Hazırlığı süren gösteri ya da turnuva varsa öğrenciler oraya toplanır.</summary>
        public int BusyZone { get { for (int i = 0; i < asks.Count; i++) if (asks[i].Waiting) { int z = Zone(Catalog.Club(asks[i].club)); if (z >= 0) return z; } return -1; } }

        public void Tick(int day, int minute)
        {
            if (g.night) return; if (minute == (g.Holiday ? 11 * 60 : 14 * 60)) Scouts(g.Holiday ? 2 : 1);
        }
        int Scouts(float k)
        {
            float p = Perk(ClubPerk.BahceTemizligi) * k; int n = 0; for (int i = g.litter.Count - 1; i >= 0 && n < p; i--) { var l = g.litter[i]; if (l.flying || l.claimed || !g.map.zones[l.zone].Outdoor || g.StorageLeft <= 0) continue; g.mixed[(int)l.type]++; g.RemoveLitter(l); n++; }
            if (n >= 6) g.Toast($"İzciler bahçeden {n} çöp topladı."); if (g.Holiday && p > 0) g.Mood(1); return n;
        }
        void AfterStorm(HazardChanged h) { if (h.Active || h.Hidden) return; var d = Array.Find(Catalog.Hazards, x => x.id == h.Id); if (d && d.severe && !g.night) Scouts(3); }

        public string Capture() => JsonUtility.ToJson(new State { clubs = clubs, asks = asks });
        public void Restore(string json)
        {
            ResetState(); var s = JsonUtility.FromJson<State>(json); if (s == null) return; foreach (var c in s.clubs) { int i = clubs.FindIndex(x => x.id == c.id); if (i >= 0) clubs[i] = c; }
            foreach (var r in s.asks) if (Def(r)) asks.Add(r); // tanımı silinmiş hedef atlanır
        }
        public void ResetState() { clubs.Clear(); asks.Clear(); foreach (var d in Catalog.Clubs) clubs.Add(new Club { id = d.id, members = d.startMembers, last = 1 }); }
    }
}

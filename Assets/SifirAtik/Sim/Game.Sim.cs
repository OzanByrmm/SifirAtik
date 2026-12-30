using System;
using System.Collections.Generic;
using SifirAtik.Contracts;
using UnityEngine;

namespace SifirAtik
{
    /// <summary>Yeni sistemlerin oyuna bağlandığı yer: saat, olay yolu, kilitler, moral ve itibar.</summary>
    public partial class Game
    {
        public readonly SimClock clock = new(); public readonly EventBus bus = new(); public readonly SimRunner sim = new(); public ActionGate gate; public OdorField odor; public ClubSystem clubs; public SocialSystem social; public Quake quake; readonly List<ISnapshot> parts = new();
        public float minute { get => clock.Time; set => clock.Time = value; } public int day { get => clock.Day; set => clock.Day = value; }
        /// <summary>Pencere, olay ya da menü açıkken zaman durur.</summary>
        public bool blocked { get => clock.Held("pencere"); set { if (value) clock.Hold("pencere", HoldMode.Pause); else clock.Release("pencere"); } }
        /// <summary>Öğrencilerin morali ve okulun dışarıdaki itibarı, 0-100.</summary>
        [NonSerialized] public float moral = 60, itibar = 40; public void Mood(float v) => moral = Mathf.Clamp(moral + v, 0, 100); public void Rep(float v) => itibar = Mathf.Clamp(itibar + Pace.Rep(v, itibar), 0, 100);
        /// <summary>Geri dönüşü olmayan kararlar: kantin (1 cam şişe, 2 otomat), sözleşme (1 belediye, 2 serbest).</summary>
        public readonly int[] policy = new int[2]; [NonSerialized] public int yearWins; [NonSerialized] public float yearKg, yearSales;
        /// <summary>Deneme anahtarları; yalnızca yönetici paneli açar.</summary>
        [NonSerialized] public bool god, wasteOff, eventsOff; int wasteZone = -1; public int WasteZone => wasteZone < 0 ? wasteZone = map.Find(ZoneKind.AtikMerkezi) : wasteZone;
        public float LearnBoost => .82f + moral / 333; public float BudgetBoost => .85f + itibar / 267;

        void BuildSim()
        {
            gate = new ActionGate(() => money < 0 && !god); odor = new OdorField(this); clubs = new ClubSystem(this); social = new SocialSystem(this); quake = new Quake(this);
            foreach (ISimSystem s in new ISimSystem[] { odor, clubs, social, quake }) { sim.Add(s); parts.Add((ISnapshot)s); }
        }
        void ResetSim() { moral = 60; itibar = 40; yearWins = 0; yearKg = yearSales = 0; Array.Clear(policy, 0, policy.Length); gate.Clear(); foreach (var p in parts) p.ResetState(); sim.Jump((int)minute); }
        /// <summary>Moral hedefe yavaşça yaklaşır: temizlik, koku ve kulüpler belirler.</summary>
        void TickMood(float dt)
        {
            float t = 54 + (Clean - 75) * .35f - Mathf.Max(0, odor.Average - 12) * .7f + clubs.Perk(ClubPerk.Moral) + (Has(Tech.Vizyon) ? 6 : 0); moral = Mathf.MoveTowards(moral, Mathf.Clamp(t, 0, 100), dt * .02f);
        }
        void MoodEvening(float clean)
        {
            Rep((clean - 80) * .03f - Mathf.Max(0, odor.Average - 20) * .08f); if (policy[0] == 2) Money(250, "İçecek otomatı");
        }
        /// <summary>Deneme paneli: saati ileri alır ya da takvimde bir güne atlar (0: ertesi gün).</summary>
        public bool JumpTime(float m) { if (night || dayOver || quake.Active || m < minute) return false; minute = m; sim.Jump((int)m); return true; }
        public void JumpDay(int yearDay)
        {
            if (night || quake.Active || gameOver) return; if (yearDay > 0) { int d = (Year - 1) * YearLen + yearDay; if (d <= day) d += YearLen; day = d - 1; nextPlan.Clear(); } UI.I.CloseAll(); blocked = false; NextDay();
        }
        public float PolicyWaste => policy[0] == 1 ? .92f : policy[0] == 2 ? 1.08f : 1;

        // --- Kayıt yuvaları ---
        /// <summary>Senaryo ve deneme oyunları kendi dosyasında durur, asıl kayda dokunmaz.</summary>
        public static string Slot; public static bool Sandbox => Slot == "sandbox.json";
        public void PlayScenario(ScenarioSO s)
        {
            if (!s || !s.snapshot) return; Slot = "senaryo.json"; var d = JsonUtility.FromJson<SaveData>(s.snapshot.text); if (d == null) { Toast("Senaryo açılamadı.", true); return; } Apply(d); SetSpeed(1); Toast($"Senaryo: {s.title}. Asıl kaydın değişmez.");
        }
        [Serializable] class Ext { public string k, j; }
        void SaveExt(SaveData d)
        {
            foreach (var p in parts) d.ext.Add(new Ext { k = p.Key, j = p.Capture() }); d.moral = moral; d.itibar = itibar; d.policy = policy; d.yearWins = yearWins; d.yearKg = yearKg; d.yearSales = yearSales; foreach (var h in hazardLast) { d.hazK.Add(h.Key); d.hazD.Add(h.Value); }
        }
        void LoadExt(SaveData d)
        {
            ResetSim(); hazardLast.Clear(); if (d.ver < 4) return; moral = d.moral; itibar = d.itibar; Fill(d.policy, policy); yearWins = d.yearWins; yearKg = d.yearKg; yearSales = d.yearSales; for (int i = 0; i < d.hazK.Count && i < d.hazD.Count; i++) hazardLast[d.hazK[i]] = d.hazD[i];
            foreach (var p in parts) { var e = d.ext.Find(x => x.k == p.Key); if (e == null) continue; try { p.Restore(e.j); } catch (Exception x) { Debug.LogWarning($"{p.Key} bölümü okunamadı: {x.Message}"); p.ResetState(); } }
        }
    }
}

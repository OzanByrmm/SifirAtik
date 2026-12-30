using System;
using System.Collections.Generic;
using SifirAtik.Contracts;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SifirAtik
{
    /// <summary>Gizli olay: yıllarca hiç gelmeyebilir. Kısa ve hasarsızdır; öğrenciler "çök, kapan, tutun" yapar. Listelerde ve istatistikte görünmez.</summary>
    public sealed class Quake : ISimSystem, ISnapshot
    {
        [Serializable] class State { public bool badge; public int last; }
        public const float Length = 9; readonly Game g; float left; int last = -999; public bool Badge { get; private set; } public bool Active => left > 0; public string Id => "gizli"; public string Key => Id; public int Order => 90;
        public static bool ShakeOn => PlayerPrefs.GetInt("sarsinti", 1) == 1;
        /// <summary>Kameranın o anki sarsıntı gücü, 0-1.</summary>
        public float Power => left <= 0 ? 0 : Mathf.Min(1, (Length - left) * 1.5f) * Mathf.Clamp01((left - 2) / 4);
        public Quake(Game game) => g = game;
        public void DayStart(int day) { }
        /// <summary>Okul günü başına yaklaşık 700'de 1; yılda en çok bir kez.</summary>
        public void Tick(int day, int minute) { if (g.night || g.Holiday || g.eventsOff || minute < 540 || minute > 900 || day < 6 || day - last < Game.YearLen) return; if (Random.value < 1f / (700 * 360)) Trigger(); }
        public void Trigger()
        {
            if (Active || g.night || g.dayOver) return; left = Length; last = g.day; g.clock.Hold(ActionGate.Deprem, HoldMode.Slow); g.gate.Lock(ActionGate.Deprem, ActionKind.All, "Herkes güvende olana kadar bekle"); Agent.Duck = true; Sfx.Alarm(); g.bus.Publish(new HazardChanged("deprem", true, true)); g.version++;
        }
        public void Update(float dt)
        {
            if (left <= 0) return; left -= dt; if (left > 0) return; left = 0; End(); var l = new List<Bin>(g.bins); int n = 0;
            foreach (var b in l) { if (n >= 14 || b.Count == 0 || Random.value < .4f) continue; int w = b.TakeOne(); if (w < 0) continue; n++; g.AddLitter((Waste)w, b.zone, g.map.zones[b.zone].Clamp(b.transform.position + new Vector3(Random.Range(-1.2f, 1.2f), 0, Random.Range(-1.2f, 1.2f)), .3f)); g.odor.Add(b.zone, 5); }
            g.Toast("Kimseye bir şey olmadı. Tatbikatlar işe yaradı."); if (!Badge) { Badge = true; g.Toast("Gizli rozet: Soğukkanlı Okul"); } g.Mood(3); g.bus.Publish(new HazardChanged("deprem", false, true)); g.bus.Publish(new SocialTrigger("gizli_sarsinti")); g.version++;
        }
        void End() { Agent.Duck = false; g.clock.Release(ActionGate.Deprem); g.gate.Unlock(ActionGate.Deprem); }
        public string Capture() => JsonUtility.ToJson(new State { badge = Badge, last = last });
        public void Restore(string json) { ResetState(); var s = JsonUtility.FromJson<State>(json); if (s == null) return; Badge = s.badge; last = s.last; }
        public void ResetState() { if (left > 0) End(); left = 0; Badge = false; last = -999; Agent.Duck = false; }
    }
}

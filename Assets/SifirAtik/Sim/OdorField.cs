using System;
using System.Collections.Generic;
using SifirAtik.Contracts;
using UnityEngine;

namespace SifirAtik
{
    /// <summary>Bölge başına 0-100 koku. Çöp ve taşan kutu üretir, kapılardan komşuya yayılır, açık havada dağılır.</summary>
    public sealed class OdorField : IOdorField, ISimSystem, ISnapshot
    {
        [Serializable] class State { public float[] v; }
        readonly SchoolMap map; readonly Game g; readonly float[] v, src, flow; public string Id => "koku"; public string Key => Id; public int Order => 10;
        public OdorField(Game game) { g = game; map = game.map; int n = map.zones.Count; v = new float[n]; src = new float[n]; flow = new float[n]; }
        public float Get(int zone) => zone >= 0 && zone < v.Length ? v[zone] : 0;
        public void Add(int zone, float amount) { if (zone >= 0 && zone < v.Length) v[zone] = Mathf.Clamp(v[zone] + amount, 0, 100); }
        /// <summary>Öğrencilerin bulunduğu yerlerin ortalaması ve en kötü bölge.</summary>
        public float Average { get; private set; } public int Worst { get; private set; }
        /// <summary>Sıcak hava kokuyu artırır, soğuk azaltır.</summary>
        float Heat => g.hava == Hava.SicakDalga ? 1.8f : g.Season == 3 ? 1.3f : g.Season == 1 ? .6f : 1;
        public void DayStart(int day) { }
        public void Tick(int day, int minute)
        {
            Array.Clear(src, 0, src.Length); Array.Clear(flow, 0, flow.Length); var lit = g.litter; var bins = g.bins;
            for (int i = 0; i < lit.Count; i++) src[lit[i].zone] += lit[i].type == Waste.Organik ? .10f : .025f;
            for (int i = 0; i < bins.Count; i++) { float f = bins[i].Fill; if (f > .75f) src[bins[i].zone] += f >= 1 ? .55f : .15f; src[bins[i].zone] += (bins[i].sorted[4] + bins[i].mixed[4]) * .006f; }
            src[g.WasteZone] += Mathf.Min(1.2f, g.MixedTotal * .004f); float heat = Heat, wet = g.wet, wind = Mathf.Clamp01(Weather.Wind.magnitude / 14), spread = .006f * (1 + wet * 1.6f) * (1 - wind * .3f);
            for (int i = 0; i < map.portals.Count; i++) { var p = map.portals[i]; float d = (v[p.a] - v[p.b]) * spread; flow[p.a] -= d; flow[p.b] += d; }
            float sum = 0; int n = 0, w = 0;
            for (int i = 0; i < v.Length; i++)
            {
                var z = map.zones[i]; float fade = z.Outdoor ? .022f + wind * .05f : .011f; if (z.kind is ZoneKind.Bahce && z.x1 - z.x0 > 60) src[i] *= .5f;
                v[i] = Mathf.Clamp(v[i] + src[i] * heat + flow[i] - v[i] * fade, 0, 100); if (z.kind is ZoneKind.AtikMerkezi or ZoneKind.Kaldirim) continue; sum += v[i]; n++; if (v[i] > v[w] || w == g.WasteZone) w = i;
            }
            Average = n > 0 ? sum / n : 0; Worst = w;
        }
        public string Capture() => JsonUtility.ToJson(new State { v = v });
        public void Restore(string json) { ResetState(); var s = JsonUtility.FromJson<State>(json); if (s?.v != null) Array.Copy(s.v, v, Mathf.Min(s.v.Length, v.Length)); }
        public void ResetState() { Array.Clear(v, 0, v.Length); Average = 0; }
    }
}

using System.Collections;
using UnityEngine;

namespace SifirAtik
{
    public class Student : Agent
    {
        public int classNo, seatNo, index; public bool attending;
        /// <summary>Bilgi: hangi kutu olduğunu bilmek. Alışkanlık: üşenmeden kutuya yürümek.</summary>
        public float know, habit;
        public float awareness => (know + habit) / 2;
        public void Learn(float k, float h) { float b = Game.I.LearnBoost * Pace.Learn; k *= b; h *= b; know = Mathf.Clamp01(know + (1 - know) * k); habit = Mathf.Clamp01(habit + (1 - habit) * h); }
        int homeZone, shopZone;

        public void Init(int i, int cls, int seatIdx, int home, int shop, float aware)
        {
            index = i; classNo = cls; seatNo = seatIdx; homeZone = home; shopZone = shop; know = Mathf.Clamp01(aware + Random.Range(-.08f, .08f)); habit = Mathf.Clamp01(aware * 2 - know);
            rig = Art.Person(transform, 0, i); speed = Random.Range(4.1f, 5.2f);
            Hide();
        }
        void Hide() { var k = Map.zones[Map.Find(ZoneKind.Kaldirim)]; Place(Map.Find(ZoneKind.Kaldirim), new Vector3(index % 2 == 0 ? k.x0 + 1 : k.x1 - 1, 0, Random.Range(k.z0 + 1, k.z1 - 1))); }

        public void OnPhase(Data.Phase p)
        {
            if (attending && !p.exit) return; // seminerdeki öğrenci zille kalkmaz
            attending = false; StopAllCoroutines();
            if (p.exit) StartCoroutine(Leave());
            else if (p.isBreak) StartCoroutine(Break(p.lunch));
            else if (p.lesson) StartCoroutine(Lesson(p.no));
            else StartCoroutine(Enter());
        }
        public void Attend(float minutes, Seat s, int hall) { StopAllCoroutines(); attending = true; StartCoroutine(Seminar(minutes, s, hall)); }

        IEnumerator Walk() { yield return null; while (!Arrived) yield return null; }
        IEnumerator Enter() { Hide(); yield return new WaitForSeconds(Random.Range(0, 16f)); yield return Lesson(0); }
        IEnumerator Lesson(int no)
        {
            // Her gün iki ders sınıfta, iki ders atölyede
            bool shop = (no + classNo) % 2 == 1; int z = shop ? shopZone : homeZone;
            yield return new WaitForSeconds(Random.Range(0, 3f));
            GoSeat(z, Map.zones[z].seats[seatNo % Map.zones[z].seats.Count]); yield return Walk();
            if (Random.value < .3f * Game.I.WasteRate)
            {
                yield return new WaitForSeconds(Random.Range(5, 30f));
                float r = Random.value;
                var w = shop ? (r < .3f ? Waste.Pil : r < .65f ? Waste.Metal : r < .85f ? Waste.Plastik : Waste.Genel)
                             : (r < .7f ? Waste.Kagit : r < .85f ? Waste.Plastik : Waste.Genel);
                yield return Throw(w);
                GoSeat(z, Map.zones[z].seats[seatNo % Map.zones[z].seats.Count]);
            }
        }
        IEnumerator Break(bool lunch)
        {
            yield return new WaitForSeconds(Random.Range(0, 4f));
            if (Random.value < (lunch ? .85f : .5f))
            {
                int c = Map.Find(ZoneKind.Kantin); var cz = Map.zones[c];
                Go(c, new Vector3(Random.Range(cz.x0 + 2, cz.x1 - 2), 0, cz.z1 - 3.1f - Random.value), 0); yield return Walk();
                yield return new WaitForSeconds(Random.Range(1.5f, 4));
                int n = lunch ? Random.Range(1, 3) : 1;
                if (Random.value < .45f && cz.seats.Count > 0) { GoSeat(c, cz.seats[Random.Range(0, cz.seats.Count)]); } else Wander();
                yield return Walk(); yield return new WaitForSeconds(Random.Range(4, lunch ? 14f : 8));
                for (n = Game.I.WasteCount(n); n > 0; n--) yield return Throw(RandomFood());
            }
            else if (Random.value < .3f * Game.I.WasteRate) { Wander(); yield return Walk(); yield return new WaitForSeconds(3); yield return Throw(Random.value < .5f ? Waste.Kagit : RandomFood()); }
            while (true) { Wander(); yield return Walk(); yield return new WaitForSeconds(Random.Range(4, 14f)); }
        }
        IEnumerator Leave()
        {
            yield return new WaitForSeconds(Random.Range(0, 12f));
            int k = Map.Find(ZoneKind.Kaldirim); var z = Map.zones[k];
            Go(k, new Vector3(index % 2 == 0 ? z.x0 + 1 : z.x1 - 1, 0, Random.Range(z.z0 + 1, z.z1 - 1)));
        }
        IEnumerator Seminar(float minutes, Seat s, int hall)
        {
            GoSeat(hall, s); yield return Walk(); yield return new WaitForSeconds(minutes); attending = false;
            var p = Game.I.CurrentPhase; if (p.lesson) yield return Lesson(p.no); else if (p.isBreak) yield return Break(p.lunch); else yield return Leave();
        }

        void Wander()
        {
            float r = Random.value; int z;
            bool cold = !Game.I.Inside && !Game.I.snowPlay && Game.I.Season == 1 && Random.value < .6f;
            if (Random.value < .12f && Game.I.clubs.BusyZone is >= 0 and var bz) { Go(bz, Map.zones[bz].RandomPoint(1.2f), Random.Range(0, 360f)); return; }
            if (Game.I.Inside || cold) r = Game.I.indoor == 2 && r < .6f ? -1 : .72f + Random.value * .28f; // yağmurda kimse, kışın çoğu bahçeye çıkmaz
            if (r < 0) z = Map.Find(ZoneKind.Spor); else
            if (r < .5f) z = Map.zones.FindIndex(a => a.name == "Avlu");
            else if (r < .62f) z = Map.zones.FindIndex(a => a.name == "Basket Sahası");
            else if (r < .72f) z = Map.zones.FindIndex(a => a.name == "Bahçe");
            else if (r < .8f) z = Map.zones.FindIndex(a => a.name == "Giriş Holü");
            else { var l = Map.All(ZoneKind.Koridor); z = l[Random.Range(0, l.Count)]; }
            Go(z, Map.zones[z].RandomPoint(1.2f), Random.Range(0, 360f));
        }
        static Waste RandomFood()
        {
            int s = Game.I.SeasonWaste(); if (s >= 0) return (Waste)s; float r = Random.value;
            return r < .34f ? Waste.Plastik : r < .54f ? Waste.Metal : r < .78f ? Waste.Organik : r < .86f ? Waste.Cam : r < .94f ? Waste.Kagit : Waste.Genel;
        }

        /// <summary>Oyunun kalbi: alışkanlık öğrenciyi kutuya yürütür, bilgi doğru kutuyu seçtirir. Alışkanlığı olup bilgisi olmayan öğrenci partiyi kirletir.</summary>
        IEnumerator Throw(Waste w)
        {
            var g = Game.I; bool deposit = g.Has(Tech.Depozito) && (w == Waste.Plastik || w == Waste.Cam || w == Waste.Metal);
            float range = (12 + 30 * habit) * (g.Has(Tech.Istasyon) ? 1.5f : 1) * (deposit ? 2 : 1); Bin right = null, any = null, trash = null; float dr = range, da = range, dt = range;
            foreach (var b in Game.I.bins)
            {
                if (b.Full || Map.zones[b.zone].floor != Map.zones[zone].floor && !(Map.zones[b.zone].floor <= 0 && Map.zones[zone].floor <= 0)) continue;
                float d = Vector3.Distance(b.transform.position, transform.position);
                if (Data.Accepts(b.kind, w) && d < dr) { dr = d; right = b; }
                if (b.kind == BinKind.Cop && d < dt) { dt = d; trash = b; }
                if (d < da) { da = d; any = b; }
            }
            Bin target = null; bool knows = false;
            if (deposit || Random.value < .4f + .6f * habit + (g.moral - 60) * .0015f)
            {   // Doğru kutu uzaktaysa bilen öğrenci çöp kutusunu seçer, bilmeyen en yakındakini kirletir
                knows = Random.value < .25f + .75f * know + (g.Has(Tech.Etiket) ? .15f : 0);
                target = knows ? right ? right : trash ? trash : any : any;
            }
            if (target)
            {
                Go(target.zone, target.UsePoint()); yield return Walk();
                if (target && !target.Full) { int r0 = g.rightToday; bool sorted = target.Put(w, knows); g.LeagueThrow(classNo, g.rightToday > r0); if (sorted) habit = Mathf.Clamp01(habit + (1 - habit) * Pace.Learn * (g.Has(Tech.Yaris) ? .009f : .003f)); yield return new WaitForSeconds(.5f); yield break; }
            }
            g.LeagueThrow(classNo, false); var z = Map.zones[zone]; var p = transform.position + new Vector3(Random.Range(-.7f, .7f), 0, Random.Range(-.7f, .7f));
            Game.I.AddLitter(w, zone, z.Clamp(p, .3f));
        }
    }
}

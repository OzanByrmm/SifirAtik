using System.Collections.Generic;
using UnityEngine;

namespace SifirAtik
{
    /// <summary>Temizlik görevlisi veya temizlik robotu.</summary>
    public class Collector : Agent
    {
        public enum S { Bos, CopeGidiyor, Topluyor, KutuyaGidiyor, Bosaltiyor, MerkezeGidiyor, Sarj, Bakim, Arizali }
        public string title; public bool robot; public int team; public float salary, skill = 1; public Area area; public Duty duty;
        public S state; public float battery = 1; public int collected; public bool away, temp; public RobotSpec spec;
        /// <summary>Robotun yıpranması 0-1. 0,55'ten sonra her an bozulabilir.</summary>
        public float wear; public const float Risky = .55f; public const int CareCost = 250, FixCost = 700; float wearTick;
        public readonly List<object> orders = new();
        readonly int[] mixed = new int[Data.WasteCount], sorted = new int[Data.WasteCount]; readonly float[] value = new float[Data.WasteCount]; // value: ayrılmış atığın kg x fiyat çarpanı toplamı
        Litter litter; Bin bin; public float timer; GameObject bag;
        public int Load { get { int s = 0; for (int i = 0; i < Data.WasteCount; i++) s += mixed[i] + sorted[i]; return s; } }
        public int Cap => robot ? spec.Cap : Mathf.RoundToInt(28 * skill * (Game.I.Has(Tech.Cekcek) ? 1.6f : 1) * (Game.I.Has(Tech.Saha) ? 1.25f : 1));
        protected override bool Working => state == S.Topluyor || state == S.Bosaltiyor;

        public void Init(string t, bool isRobot, int tm, float sal, float sk, Vector3 p, int z, int look)
        {
            title = t; robot = isRobot; team = tm; salary = sal; skill = sk; Place(z, p);
            if (robot) { spec = RobotSpec.From(look); Art.Robot(transform, team, spec); }
            else { rig = Art.Person(transform, 1, look); bag = Art.Bag(transform); bag.transform.localPosition = new Vector3(.45f, .1f, -.1f); bag.transform.localScale = Vector3.zero; }
        }
        public string StateText => away ? robot ? "Kirada, yarın dönecek" : "İzinli, yarın dönecek" : !robot && Game.I.night ? "Evinde, sabah gelecek" : robot && state == S.Bos && !CanWork(area) ? "Merdiven çıkamıyor" : state switch
        {
            S.Bos => !robot && Game.I.bags <= 0 ? "Çöp poşeti bekliyor!" : !Arrived ? "Bölgesine gidiyor" : area == Area.Tumu ? "Görev bekliyor" : "Bölgesinde bekliyor", S.CopeGidiyor => "Çöpe gidiyor", S.Topluyor => "Topluyor",
            S.KutuyaGidiyor => "Kutuya gidiyor", S.Bosaltiyor => "Kutuyu boşaltıyor", S.MerkezeGidiyor => "Atık merkezine taşıyor", S.Arizali => "Arızalı, tamir bekliyor", S.Bakim => Arrived ? "Atölyede bakımda" : "Atölyeye gidiyor", _ => "Şarj oluyor"
        };
        /// <summary>Merdiven Paleti araştırılmadan robot zemin katta ve bahçede kalır.</summary>
        public bool CanReach(int z) => !robot || Map.zones[z].floor <= 0 || Game.I.Has(Tech.Palet);
        /// <summary>Bu bölgede gidebileceği en az bir yer var mı?</summary>
        public bool CanWork(Area a) { if (!robot || Game.I.Has(Tech.Palet)) return true; for (int i = 0; i < Map.zones.Count; i++) if (Data.InArea(a, Map.zones[i]) && CanReach(i)) return true; return false; }
        public void Order(object o) { orders.Remove(o); orders.Add(o); if (state == S.Bos || state == S.CopeGidiyor || state == S.KutuyaGidiyor) { Release(); state = S.Bos; timer = 0; } }
        void Release() { if (litter != null && litter.claimed == this) litter.claimed = null; litter = null; if (bin && bin.claimed == this) bin.claimed = null; bin = null; }
        void OnDestroy() => Release();
        /// <summary>Bugün işe gelmez: elindekini depoya bırakır, sabah Return ile döner.</summary>
        public void SendHome()
        {
            GoHome(); away = true;
        }
        /// <summary>Gece ya da izin: elindekini bırakır ve görünmez olur.</summary>
        public void GoHome()
        {
            DropInto(Game.I); Release(); orders.Clear(); if (state is not (S.Arizali or S.Bakim)) state = S.Bos; timer = 0; posted = false; if (Interaction.I && ReferenceEquals(Interaction.I.selected, this)) Interaction.I.Select(null);
            Place(Map.Find(ZoneKind.AtikMerkezi), Map.dropSpot + new Vector3(-2, 0, 0)); gameObject.SetActive(false);
        }
        /// <summary>Arıza: olduğu yerde durur. toShop: tamir ödendi, atölyeye gider.</summary>
        public void Break(bool toShop) { if (!robot) return; Release(); orders.Clear(); if (toShop) { state = S.Bakim; timer = 90; int lab = Map.All(ZoneKind.RobotLab)[team]; Go(lab, Map.zones[lab].Center - Vector3.forward * 4); return; } state = S.Arizali; Go(zone, transform.position); Game.I.version++; }
        public bool NeedsCare => robot && !away && (state == S.Arizali || state != S.Bakim && wear > .3f);
        public int CarePrice => Mathf.RoundToInt((state == S.Arizali ? FixCost : CareCost) * (Game.I.Has(Tech.Onarim) ? .5f : 1) * (1 - Mathf.Min(.5f, Game.I.clubs.Perk(Contracts.ClubPerk.RobotBakimi))));
        /// <summary>Bakım ya da tamir: robot atölyeye gider, 90 dakika sonra yenilenmiş döner.</summary>
        public bool Service() { if (!NeedsCare || !Game.I.Pay(CarePrice, "Robot tamiri")) return false; DropInto(Game.I); Break(true); Game.I.version++; return true; }
        /// <summary>Yıpranma her oyun dakikasında bir işler; soğuk ve zorlu parçalar hızlandırır.</summary>
        void TickWear()
        {
            wearTick += Time.deltaTime; if (wearTick < 1) return; wearTick -= 1; if (state is S.Bos or S.Sarj) return; var g = Game.I;
            wear = Mathf.Min(1, wear + .00034f * spec.Wear * (g.Has(Tech.OnBakim) ? .5f : 1) * (g.hava == Hava.SiddetliDon ? 2 : 1)); if (wear < Risky) return;
            if (g.Has(Tech.OnBakim) && g.money > CarePrice + 1000 && state != S.MerkezeGidiyor) { Service(); return; }
            if (Random.value < (wear - Risky) * .012f) { DropInto(g); Break(false); g.Toast($"{title} arızalandı. Robotik panelinden tamir ettir.", true); g.bus.Publish(new Contracts.RobotBroke(title, zone)); }
        }
        public void Return() { away = false; gameObject.SetActive(true); }

        protected override void Update()
        {
            speed = robot ? (Game.I.Has(Tech.Motor) ? 7.5f : 5f) * spec.Speed * Game.I.RobotBoost * (Game.I.Has(Tech.Otomasyon) ? 1.2f : 1) * (Game.I.Has(Tech.Filo) ? 1.25f : 1) * (wear > Risky ? .8f : 1) : (4.4f + 1.5f * skill) * (Game.I.Has(Tech.Rota) ? 1.25f : 1) * Game.I.WorkerBoost * (Game.I.Has(Tech.Saha) ? 1.2f : 1) * (Game.I.Has(Tech.Usta) ? 1.15f : 1) * (Game.I.hava == Hava.Don && Map.zones[zone].Outdoor ? .85f : 1);
            base.Update(); timer -= Time.deltaTime;
            if (bag) bag.transform.localScale = Vector3.one * (Load == 0 ? 0 : .7f + .6f * Mathf.Clamp01((float)Load / Cap));
            if (robot) TickWear(); if (robot && state is not (S.Sarj or S.Bakim or S.Arizali)) battery -= (Game.I.hava == Hava.SiddetliDon ? 1.6f : 1) * Time.deltaTime / (Game.I.Has(Tech.Batarya) ? 480 : 240) / spec.Charge;
            switch (state)
            {
                case S.Bos: if (timer <= 0) { timer = .5f; Think(); } break;
                case S.CopeGidiyor:
                    if (litter == null || litter.gone) { litter = null; state = S.Bos; timer = 0; }
                    else if (Arrived) { state = S.Topluyor; timer = robot ? Game.I.Has(Tech.Suru) ? .15f : .3f : .45f / skill; }
                    break;
                case S.Topluyor:
                    if (timer > 0) break;
                    if (litter != null && !litter.gone)
                    {
                        var at = litter.pos; int lz = litter.zone; PickUp(litter);
                        if (robot && spec.mouth == 1) for (int n = 0; n < 2 && Load < Cap; n++) { var x = Game.I.litter.Find(l => l.zone == lz && !l.flying && (l.claimed == null || l.claimed == this) && (l.pos - at).sqrMagnitude < 5); if (x == null) break; PickUp(x); }
                    }
                    litter = null; if (Load >= Cap) Deliver(); else { state = S.Bos; timer = 0; }
                    break;
                case S.KutuyaGidiyor:
                    if (!bin) { state = S.Bos; timer = 0; } else if (Arrived) { state = S.Bosaltiyor; timer = (Game.I.Has(Tech.SifirTasma) ? .5f : 2) / skill / (!robot && Game.I.Has(Tech.Vardiya) ? 2 : 1) / (robot && spec.mouth == 2 ? 3 : 1); }
                    break;
                case S.Bosaltiyor:
                    if (timer > 0) break;
                    if (bin)
                    {
                        float dirt = bin.Dirt; bool reject = dirt > Data.RejectBatch; float q = Bin.BatchPrice(dirt); Game.I.BatchReport(bin, dirt);
                        for (int i = 0; i < Data.WasteCount; i++)
                        {
                            mixed[i] += bin.mixed[i] + (reject ? bin.sorted[i] : 0); if (!reject) { sorted[i] += bin.sorted[i]; value[i] += bin.sorted[i] * q; }
                            collected += bin.mixed[i] + bin.sorted[i]; bin.mixed[i] = bin.sorted[i] = 0;
                        }
                        Release();
                    }
                    if (Load >= Cap) Deliver(); else { state = S.Bos; timer = 0; }
                    break;
                case S.MerkezeGidiyor:
                    if (!Arrived) break;
                    if (Game.I.StorageLeft < Load) { if (timer <= 0) { timer = 6; Game.I.Toast("Atık deposu dolu! Sat veya depoyu büyüt.", true); } break; }
                    if (!robot && Load > 0) Game.I.UseBag();
                    DropInto(Game.I);
                    if (robot && battery < .35f) { state = S.Sarj; var c = Map.chargeSpots; Go(Map.Find(ZoneKind.AtikMerkezi), c[Mathf.Abs(GetInstanceID()) % c.Length], 0); }
                    else { state = S.Bos; timer = 0; }
                    break;
                case S.Sarj:
                    if (Arrived) battery += Time.deltaTime / (Game.I.Has(Tech.Filo) ? 20 : 40);
                    if (battery >= 1) { battery = 1; state = S.Bos; }
                    break;
                case S.Bakim:
                    if (!Arrived) { timer = 90; break; } if (timer > 0) break; wear = 0; battery = 1; state = S.Bos; timer = 0; Game.I.Toast($"{title} bakımdan çıktı."); Game.I.version++; break;
            }
        }
        void PickUp(Litter l)
        {
            if (robot && Random.value < (Game.I.Has(Tech.Goruntu) ? .7f : 0) + spec.Sort) { sorted[(int)l.type]++; value[(int)l.type]++; } else mixed[(int)l.type]++;
            collected++; Game.I.stat.picked++; if (robot) Game.I.stat.robotPicked++; Game.I.RemoveLitter(l);
        }
        /// <summary>Taşınan her şeyi depoya aktarır (teslimat ve kayıt aynı yolu kullanır).</summary>
        public void DropInto(Game g)
        {
            for (int i = 0; i < Data.WasteCount; i++)
            {
                int auto = g.Has(Tech.Optik) ? (mixed[i] + Random.Range(0, 2)) / 2 : 0; g.mixed[i] += mixed[i] - auto; if (auto > 0) g.AddStock(i, auto);
                if (sorted[i] > 0) g.AddStock(i, sorted[i], value[i] / sorted[i]); mixed[i] = sorted[i] = 0; value[i] = 0;
            }
        }
        void Deliver()
        {
            state = S.MerkezeGidiyor; timer = 0; posted = false;
            Go(Map.Find(ZoneKind.AtikMerkezi), Map.dropSpot + new Vector3(0, 0, Random.Range(-1.5f, 1.5f)), 90);
        }
        bool InArea(int z) => Data.InArea(area, Map.zones[z]) && CanReach(z);
        /// <summary>Yeni bölge ve iş: eldeki hedef bölge dışındaysa bırakılır, görevli hemen yeni yerine yürür.</summary>
        public void Assign(Area a, Duty d) { area = a; duty = d; posted = false; if (state is S.Bos or S.CopeGidiyor or S.KutuyaGidiyor) { Release(); state = S.Bos; timer = 0; } }
        bool posted;
        /// <summary>İşi olmayan görevli bölgesine gidip orada bekler.</summary>
        void GoPost()
        {
            if (posted || !Arrived) return; posted = true; if (area == Area.Tumu || InArea(zone)) return;
            var l = new List<int>(); for (int i = 0; i < Map.zones.Count; i++) if (InArea(i) && Map.zones[i].kind is not (ZoneKind.Merdiven or ZoneKind.AtikMerkezi or ZoneKind.Kaldirim)) l.Add(i);
            if (l.Count == 0) return; int z = l[Random.Range(0, l.Count)]; var b = Game.I.bins.Find(x => x.zone == z); Go(z, b ? Map.zones[z].Clamp(b.UsePoint() + new Vector3((Game.I.collectors.IndexOf(this) % 5 - 2) * 1.1f, 0, 0), .8f) : Map.zones[z].RandomPoint(1.2f));
        }
        void Take(Litter l) { litter = l; l.claimed = this; state = S.CopeGidiyor; Go(l.zone, l.pos); }
        void Take(Bin b) { bin = b; b.claimed = this; state = S.KutuyaGidiyor; Go(b.zone, b.UsePoint(), b.transform.eulerAngles.y + 180); }

        void Think()
        {
            if (robot && battery < .15f) { Deliver(); return; }
            if (!robot && Game.I.bags <= 0) { Game.I.Toast("Çöp poşeti bitti! Satın Al panelinden poşet al.", true); return; }
            while (orders.Count > 0)
            {
                var o = orders[0]; orders.RemoveAt(0);
                if (o is Litter ol && !ol.gone) { Take(ol); return; }
                if (o is Bin ob && ob && ob.Count > 0) { Take(ob); return; }
            }
            bool canBin = !robot || Game.I.Has(Tech.RobotKol); float best = 1e9f; Litter bl = null; Bin bb = null; var me = transform.position; int mf = Mathf.Max(0, Map.zones[zone].floor);
            float Cost(Vector3 p, int z) => Vector3.Distance(p, me) + Mathf.Abs(Mathf.Max(0, Map.zones[z].floor) - mf) * 35;
            if (canBin && duty != Duty.YerTemizligi)
                foreach (var b in Game.I.bins)
                {
                    if (b.claimed || b.Fill < (duty == Duty.KutuBosaltma || Game.I.Has(Tech.SifirTasma) ? .3f : .6f) || !InArea(b.zone)) continue;
                    float c = Cost(b.transform.position, b.zone) - b.Fill * 60; if (c < best) { best = c; bb = b; bl = null; }
                }
            if (!(duty == Duty.KutuBosaltma && canBin))
                foreach (var l in Game.I.litter)
                {
                    if (l.claimed || l.flying || !InArea(l.zone)) continue;
                    float c = Cost(l.pos, l.zone); if (c < best) { best = c; bl = l; bb = null; }
                }
            if (bb) Take(bb); else if (bl != null) Take(bl);
            else if (Load > 0) Deliver();
            else { timer = 2; if (robot && battery < .6f) Deliver(); else GoPost(); }
        }
    }

    /// <summary>Atık merkezinde karışık çöpü türlerine ayıran çalışan.</summary>
    public class Sorter : Agent
    {
        public string title; public float salary, skill = 1; public int sortedCount; public float timer;
        bool busy; protected override bool Working => busy;
        public void Init(string t, float sal, float sk, int spot, int look)
        {
            title = t; salary = sal; skill = sk; rig = Art.Person(transform, 2, look); speed = 4;
            Place(Map.Find(ZoneKind.AtikMerkezi), Map.sortSpots[spot % Map.sortSpots.Length]); transform.rotation = Quaternion.Euler(0, 0, 0);
        }
        protected override void Update()
        {
            base.Update(); timer -= Time.deltaTime; if (timer > 0) return;
            busy = Game.I.SortOne(); if (busy) sortedCount++;
            timer = busy ? 2.2f / skill / (Game.I.Has(Tech.Bant) ? 2 : 1) : 1;
        }
    }

    /// <summary>Dışarıdan ücretle çağrılan eğitimci.</summary>
    public class Educator : Agent
    {
        public Data.Training training; bool teaching; float t; readonly List<Student> group = new();
        public string Status => teaching ? $"Eğitim sürüyor (%{Mathf.Clamp01(t / training.minutes) * 100:0})" : "Eğitimci yolda";
        protected override bool Working => teaching;
        public void Init(Data.Training tr)
        {
            training = tr; rig = Art.Person(transform, 3, Random.Range(0, 12)); speed = 6.5f;
            int k = Map.Find(ZoneKind.Kaldirim); Place(k, Map.zones[k].Center); Go(Map.Find(ZoneKind.Konferans), Map.stageSpot, 180);
            int hall = Map.Find(ZoneKind.Konferans), n = 0; var aw = new float[21]; foreach (var s in Game.I.students) aw[s.classNo] += s.awareness; var order = new List<int>(); for (int i = 0; i < 21; i++) order.Add(i); order.Sort((a, b) => aw[a].CompareTo(aw[b])); // en çok ihtiyacı olan 7 sınıf
            foreach (var s in Game.I.students)
            {
                if (order.IndexOf(s.classNo) >= 7 || n >= Map.zones[hall].seats.Count) continue;
                group.Add(s); s.Attend(tr.minutes + 25, Map.zones[hall].seats[n++], hall);
            }
        }
        protected override void Update()
        {
            base.Update();
            if (!Arrived) return;
            if (!teaching && t == 0) teaching = true;
            if (!teaching) { Game.I.educator = null; Destroy(gameObject); return; }
            float dt = Mathf.Min(Time.deltaTime, training.minutes - t); t += dt; float g = training.gain * dt / training.minutes * (Game.I.Has(Tech.Kultur) ? 1.5f : 1) * Game.I.TrainBoost;
            // Katılanlar çok, onlardan duyan diğerleri az öğrenir; bilinç arttıkça kazanım yavaşlar
            foreach (var s in Game.I.students) { float v = g * (group.Contains(s) ? 1.3f : .35f); s.Learn(v * 1.35f, v * .65f); }
            if (t >= training.minutes - .001f)
            {
                teaching = false; Game.I.Toast($"{training.name} bitti. Okul bilinci %{Game.I.Awareness * 100:0}"); Game.I.trainingsDone++;
                int k = Map.Find(ZoneKind.Kaldirim); Go(k, Map.zones[k].Center);
            }
        }
    }
}

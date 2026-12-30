using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SifirAtik
{
    /// <summary>Zaman, ekonomi, stok, araştırma ve kayıt.</summary>
    [DefaultExecutionOrder(-50)]
    public partial class Game : MonoBehaviour
    {
        public static Game I;
        public SchoolMap map; public Material litMaterial; public int studentCount = 126;

        // --- Durum ---
        [NonSerialized] public float money, saleTotal; [NonSerialized] public int phaseIdx, bags, storageCap, version, trainingsDone, cert, posters, redDays;
        [NonSerialized] public bool autoBags, dayOver, gameOver, won, yearDone; [NonSerialized] public float recycledKg, wasteMul = 1, priceMul = 1; public const string Plain = "Sıradan bir okul günü."; [NonSerialized] public string eventText = Plain;
        public readonly int[] mixed = new int[Data.WasteCount], stock = new int[Data.WasteCount]; public readonly float[] price = new float[Data.WasteCount], lastPrice = new float[Data.WasteCount];
        [NonSerialized] public int rightToday, wrongToday, litterToday, robotsBuilt; float cleanSum; int cleanN; [NonSerialized] public float lastClean = 100;
        public readonly List<Student> students = new(); public readonly List<Bin> bins = new(); public readonly List<Litter> litter = new();
        public readonly List<Collector> collectors = new(); public readonly List<Sorter> sorters = new(); [NonSerialized] public Educator educator;
        public readonly bool[] tech = new bool[Tech.All.Length]; public readonly List<int> queue = new();
        /// <summary>Ayrılmış stoğun ortalama fiyat çarpanı (temiz parti 1,2; kirli parti 0,5).</summary>
        public readonly float[] quality = new float[Data.WasteCount]; public readonly List<string> batchLog = new();
        [NonSerialized] public int profitDays; [NonSerialized] public bool demoDone; public event Action OnDemoDone;
        public class Team { public string name; public int project = -1, xp, spec; public bool building; public float progress, need; public int Level => xp < 4 ? 1 : xp < 10 ? 2 : xp < 18 ? 3 : xp < 28 ? 4 : 5; public bool Busy => project >= 0 || building; }
        public readonly Team[] teams = { new Team { name = "4972 Borusan Robotik" }, new Team { name = "7444 Ay Yıldız Robotik" } };
        [Serializable] public class Candidate { public string name; public bool sorter; public float skill, salary; public int look; }
        public readonly List<Candidate> candidates = new();
        public readonly Dictionary<string, float> ledger = new(); public Dictionary<string, float> lastLedger = new();
        public event Action<string, bool> OnToast; public event Action OnDayEnd;
        readonly Dictionary<string, float> toastTime = new(); Truck truck; float cleanTimer;

        public Data.Phase CurrentPhase => Data.Phases[phaseIdx];
        float Avg(Func<Student, float> f) { if (students.Count == 0) return 0; float s = 0; foreach (var x in students) s += f(x); return s / students.Count; }
        public float Know => Avg(s => s.know); public float Habit => Avg(s => s.habit);
        public float Awareness { get { if (students.Count == 0) return 0; float s = 0; foreach (var x in students) s += x.awareness; return s / students.Count; } }
        public float Clean { get { int full = 0; foreach (var b in bins) if (b.Full) full++; return Mathf.Clamp(100 - litter.Count * .4f - full, 0, 100); } }
        public bool Has(int t) => tech[t];
        public int Robots { get { int n = 0; foreach (var c in collectors) if (c.robot) n++; return n; } }
        public int MixedTotal { get { int s = 0; foreach (int x in mixed) s += x; return s; } }
        public int StockTotal { get { int s = 0; foreach (int x in stock) s += x; return s; } }
        public int StorageUsed => MixedTotal + (Has(Tech.Balya) ? (StockTotal + 1) / 2 : StockTotal);
        public int StorageLeft => storageCap - StorageUsed;
        public float Upkeep => Has(Tech.Gunes) ? 0 : Data.RobotUpkeep;
        public int RobotKg => Has(Tech.Onarim) ? (Data.RobotKg + 1) / 2 : Data.RobotKg; public int MaxRobots => (Has(Tech.Suru) ? 12 : 8) + (Has(Tech.Otomasyon) ? 3 : 0) - (Has(Tech.Saha) ? 4 : 0);
        public float Wages { get { float s = 0; foreach (var c in collectors) s += c.robot ? Upkeep : Wage(c.salary); foreach (var c in sorters) s += Wage(c.salary); return s; } }
        public float Wage(float w) => Has(Tech.Usta) ? w * .85f : w;
        public float Speed => dayOver || gameOver ? 0 : clock.Speed;
        /// <summary>Testler oyuncunun kaydına dokunmamak için bu adı değiştirir.</summary>
        public static string SaveFile = "sifiratik.json"; static string SavePath => Path.Combine(Application.persistentDataPath, Slot ?? SaveFile);
        public static bool HasSave => File.Exists(SavePath);

        void Awake()
        {
            I = this; Application.runInBackground = true; Art.Init(litMaterial);
        }
        void Start()
        {
            gameObject.AddComponent<Upgrades>(); gameObject.AddComponent<Weather>(); gameObject.AddComponent<SchoolLook>(); gameObject.AddComponent<Seasons>(); gameObject.AddComponent<LeagueCup>(); gameObject.AddComponent<DayNight>(); gameObject.AddComponent<Ambience>(); gameObject.AddComponent<MapOverlay>(); gameObject.AddComponent<FlagWave>(); BuildSim(); SpawnStudents(); NewState(); map.SetView(0);
        }
        void OnDestroy() { Time.timeScale = 1; Agent.Duck = false; }

        void NewState()
        {
            money = 15000; bags = 40; storageCap = 400; minute = Data.DayStart; phaseIdx = 0;
            for (int i = 0; i < Data.WasteCount; i++) { price[i] = lastPrice[i] = Data.BasePrice[i]; quality[i] = 1; }
            int kan = map.Find(ZoneKind.Kantin), avlu = map.zones.FindIndex(z => z.name == "Avlu"), hol = map.zones.FindIndex(z => z.name == "Giriş Holü");
            Bin.Create(BinKind.Cop, kan, new Vector3(-9, 0, 14.2f), 180); Bin.Create(BinKind.Cop, avlu, new Vector3(-12, 0, 6.8f), 180); Bin.Create(BinKind.Cop, hol, new Vector3(6.8f, 0, 20), -90);
            foreach (var k in new[] { ZoneKind.Sinif, ZoneKind.Koridor })
                foreach (int z in map.All(k))
                {   // Sınıflarda ve kat koridorlarında birer küçük kutu hazır gelir
                    var o = map.zones[z]; if (k == ZoneKind.Koridor && o.floor == 0) continue;
                    bool west = o.x0 < 0; bool outer = Mathf.Abs(o.x0 + o.x1) / 2 > 35;
                    if (k == ZoneKind.Koridor) Bin.Create(BinKind.Cop, z, new Vector3(o.x0 + .5f, o.Y, o.z0 + 1), 0);
                    else { bool doorAtMax = west == outer; Bin.Create(BinKind.Cop, z, new Vector3(doorAtMax ? o.x1 - .6f : o.x0 + .6f, o.Y, o.z0 + 7.1f), 180); }
                }
            AddCollector(new Candidate { name = "Hüseyin", skill = 1.05f, salary = 460, look = 1 }); AddCollector(new Candidate { name = "Ali dayı", skill = 1f, salary = 450, look = 12 });
            AddSorter(new Candidate { name = "Murat Demir", skill = 1, salary = 500, look = 5, sorter = true });
            Schedule(EvKulup); ResetSim(); CalendarMorning(); WeatherMorning(); NewDeals(); NewHalls(); NewCandidates(); SendPhase();
        }

        void SpawnStudents()
        {
            var cls = map.All(ZoneKind.Sinif); var shops = map.All(ZoneKind.Atolye);
            for (int i = 0; i < studentCount; i++)
            {
                int c = i % cls.Count; var g = new GameObject("Ogrenci " + i); g.transform.SetParent(transform);
                var s = g.AddComponent<Student>(); s.Init(i, c, i / cls.Count, cls[c], shops[c % shops.Count], Mathf.Clamp01(.2f + Random.Range(-.12f, .12f))); students.Add(s);
            }
            int t = 0;
            foreach (int z in map.All(ZoneKind.RobotLab))
            {
                for (int i = 0; i < 4; i++)
                {
                    var g = new GameObject("Takim uyesi"); g.transform.SetParent(map.interior[0].transform);
                    var o = map.zones[z]; g.transform.position = new Vector3(o.Center.x + (i % 2 == 0 ? -1.7f : 1.7f), 0, 17.2f + i / 2 * 1.8f); g.transform.rotation = Quaternion.Euler(0, i % 2 == 0 ? 90 : -90, 0);
                    var r = Art.Person(g.transform, 4 + t, i * 5 + t); r.armL.localRotation = Quaternion.Euler(-60, 0, 0); r.armR.localRotation = Quaternion.Euler(-45, 0, 0);
                }
                t++;
            }
        }

        // --- Zaman ---
        public void SetSpeed(float s) { clock.SetSpeed(s); version++; }
        void Update()
        {
            Time.timeScale = Speed; if (Speed == 0) return; quake.Update(Time.deltaTime); TickWeather(); sim.Step(day, (int)minute); TickMood(Time.deltaTime);
            if (night) { minute += Time.deltaTime * NightRate; if (minute >= Morning) NextDay(); return; }
            minute += Time.deltaTime; if (!Holiday) TickCraft();
            while (phaseIdx + 1 < Data.Phases.Length && minute >= Data.Phases[phaseIdx + 1].start) { phaseIdx++; SendPhase(); }
            if (minute > 8 * 60 + 30) for (int i = 0; i < teams.Length; i++) { Work(teams[i]); if (queue.Count > 0) FeedQueue(i); }
            cleanTimer -= Time.deltaTime; if (cleanTimer <= 0) { cleanTimer = 5; cleanSum += Clean; cleanN++; CheckCert(); CheckHints(); }
            if (autoBags && bags < 8) BuyBags(true);
            if (minute >= Data.DayEnd) EndDay(); else if (!Holiday && !eventsOff && !quake.Active) TickEvent();
        }
        void SendPhase()
        {
            if (Holiday) return; foreach (var s in students) s.OnPhase(CurrentPhase);
            if (minute > Data.DayStart + 1) Sfx.Bell();
        }
        /// <summary>Tatilde günü beklemeden bitirir.</summary>
        public void FinishDay() { if (!night && !dayOver && !gameOver && !quake.Active) EndDay(); }
        void EndDay()
        {
            dayOver = true; float c = cleanN > 0 ? cleanSum / cleanN : 100; lastClean = c; cleanSum = cleanN = 0;
            Money((800 + c * 12) * (Has(Tech.Kampus) ? 1.25f : 1) * BudgetBoost, "Okul bütçesi (temizlik ve itibar)"); MoodEvening(c);
            if (Has(Tech.Bahce)) Money(600, "Okul bahçesi"); if (Has(Tech.Gunes)) Money(400, "Güneş panelleri"); if (Has(Tech.Sergi)) Money(2000 * Awareness, "İleri dönüşüm sergisi"); if (ard[4] > 0) Money(GreenIncome, "Yeşil Ar-Ge"); if (Special is { money: > 0 } sp) Money(sp.money, sp.title); AdsEvening();
            foreach (var x in collectors) Money(-(x.robot ? Upkeep : Wage(x.salary)), x.robot ? "Robot bakımı" : "Maaşlar");
            foreach (var x in sorters) Money(-Wage(x.salary), "Maaşlar");
            lastLedger = new Dictionary<string, float>(ledger);
            // Pekiştirilmeyen alışkanlık bilgiden daha hızlı unutulur
            float forget = Has(Tech.Kultur) ? 0 : Mathf.Max(0, Pace.Forget - posters * .004f) * (Has(Tech.Radyo) ? .5f : 1);
            foreach (var s in students)
            {
                s.know *= 1 - forget * .5f; s.habit *= 1 - forget * 1.5f;
                if (Has(Tech.Elci)) s.Learn(.015f, .02f); if (Has(Tech.Bahce)) s.Learn(0, .008f);
            }
            float net = 0; foreach (var v in ledger.Values) net += v; if (net > 0) profitDays++; stat.bestNet = Mathf.Max(stat.bestNet, net); stat.bestClean = Mathf.Max(stat.bestClean, c); if (c >= 90) stat.cleanDays++; CheckHints();
            redDays = money < 0 ? redDays + 1 : 0; if (redDays >= 3 && !god) gameOver = true; yearDone = YearDay == YearLen;
            OnDayEnd?.Invoke(); version++; CheckDemo();
        }
        void CheckDemo() { if (demoDone || cert < Data.DemoCert || profitDays < Data.DemoProfitDays) return; demoDone = true; OnDemoDone?.Invoke(); }
        public void NextDay()
        {
            if (night) NightOut(); else { ledger.Clear(); UseHalls(); }
            day++; yearDone = false; if (YearDay == 1) { yearWins = 0; yearKg = recycledKg; yearSales = totalSales; } ShowStudents(!Holiday); minute = Data.DayStart; phaseIdx = 0; dayOver = false; rightToday = wrongToday = litterToday = 0; saleTotal = 0;
            batchLog.Clear(); CalendarMorning(); LeagueMorning();
            for (int i = 0; i < Data.WasteCount; i++)
            {
                lastPrice[i] = price[i]; float b = Data.BasePrice[i];
                price[i] = b < 0 ? b : Mathf.Round(Mathf.Clamp(Mathf.Lerp(price[i] / b, 1, .4f) + Random.Range(-.18f, .18f), .6f, 1.5f) * priceMul * b * 10) / 10;
            }
            NewDayEvents(); sim.DayStart(day, (int)minute); bus.Publish(new Contracts.DayStarted(day)); NewDeals(); NewHalls(); NewCandidates(); SendPhase(); Save(); if (eventText != Plain) Toast(eventText); version++;
        }

        // --- Para ---
        public void Money(float v, string cat) { money += v; ledger.TryGetValue(cat, out var o); ledger[cat] = o + v; }
        public bool Pay(float cost, string cat)
        {
            if (god) { version++; return true; } if (cost > 0 && !gate.CanRun(Contracts.ActionKind.Spend, out var why)) { Toast(why, true); return false; }
            if (money < cost) { Toast($"Yeterli para yok ({Data.TL(cost)} gerekli).", true); return false; }
            Money(-cost, cat); version++; return true;
        }
        public void Toast(string s, bool warn = false)
        {
            if (toastTime.TryGetValue(s, out var t) && Time.unscaledTime - t < 12) return;
            toastTime[s] = Time.unscaledTime; OnToast?.Invoke(s, warn);
        }

        // --- Çöp & stok ---
        readonly Dictionary<Waste, Stack<GameObject>> pool = new();
        public void AddLitter(Waste w, int zone, Vector3 p)
        {
            if (litter.Count > 500) return;
            if (!pool.TryGetValue(w, out var st)) pool[w] = st = new();
            var g = st.Count > 0 ? st.Pop() : Art.Litter(transform, w); g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, Random.Range(0, 360f), 0)); g.transform.localScale = Vector3.one * 1.7f;
            litter.Add(new Litter { type = w, zone = zone, pos = p, go = g }); g.SetActive(map.Visible(zone)); litterToday++;
        }
        public void RemoveLitter(Litter l) { l.gone = true; litter.Remove(l); l.go.SetActive(false); pool[l.type].Push(l.go); }
        void OnEnable() { if (map) map.ViewChanged += ShowLitter; }
        void OnDisable() { if (map) map.ViewChanged -= ShowLitter; }
        void ShowLitter() { foreach (var l in litter) l.go.SetActive(map.Visible(l.zone)); }
        public void AddStock(int i, int n, float q = 1) { if (n <= 0) return; quality[i] = (quality[i] * stock[i] + q * n) / (stock[i] + n); stock[i] += n; kg[i] += n; if (i != (int)Waste.Genel) recycledKg += n; }
        /// <summary>Stoktaki atığın bugün alıcıdan alacağı kg fiyatı: piyasa, parti temizliği ve araştırmalar birlikte.</summary>
        public float UnitPrice(int i)
        {
            float p = price[i]; if (i == (int)Waste.Genel) return Has(Tech.Kooperatif) ? 0 : p;
            if (Has(Tech.Kooperatif)) p = Mathf.Max(p, Data.BasePrice[i]); if (stock[i] > 0) p *= quality[i];
            if (i == (int)Waste.Organik && Has(Tech.Kompost)) p *= 3; if (i == (int)Waste.Pil && Has(Tech.Onarim)) p *= 1.5f;
            if (i is (int)Waste.Plastik or (int)Waste.Cam or (int)Waste.Metal && Has(Tech.Depozito)) p *= .9f; p *= Mul(e => e.price) * PriceBoost; if (policy[1] == 1) p = Mathf.Max(p, Data.BasePrice[i] * 1.05f); else if (policy[1] == 2) p *= 1.08f; return p;
        }
        /// <summary>Boşaltılan kutunun neden ucuzladığını oyuncuya söyler.</summary>
        public void BatchReport(Bin b, float dirt)
        {
            stat.emptied++; if (b.kind == BinKind.Cop) return; if (dirt <= Data.CleanBatch) stat.clean++; else if (dirt > Data.NormalBatch) stat.dirty++; string where = map.zones[b.zone].name, res = Bin.DirtText(dirt);
            string line = $"{Data.Clock(minute)}  {where}: %{dirt * 100:0} yanlış atık" + (dirt > 0 ? $", en çok {Data.WasteName[(int)b.WorstWaste]}" : "") + $" ({res})";
            batchLog.Insert(0, line); if (batchLog.Count > 5) batchLog.RemoveAt(5);
            if (dirt > Data.NormalBatch) Toast($"{where}: %{dirt * 100:0} yanlış atık, " + (dirt > Data.RejectBatch ? "yeniden ayrılacak" : "yarı fiyata gidecek"), true); version++;
        }
        public bool SortOne()
        {
            int t = MixedTotal; if (t == 0) return false; int r = Random.Range(0, t);
            for (int i = 0; i < mixed.Length; i++) { if (r < mixed[i]) { mixed[i]--; AddStock(i, 1); stat.hand++; return true; } r -= mixed[i]; }
            return false;
        }
        public void Sell(int i) // -1: hepsi
        {
            float sum = 0; int kg = 0;
            for (int k = 0; k < Data.WasteCount; k++) if (i < 0 || k == i) { sum += stock[k] * UnitPrice(k); kg += stock[k]; stock[k] = 0; quality[k] = 1; }
            if (kg == 0) { Toast("Satılacak ayrıştırılmış atık yok.", true); return; }
            Money(sum, sum >= 0 ? "Geri dönüşüm satışı" : "Genel atık bertarafı"); saleTotal += Mathf.Max(0, sum); totalSales += Mathf.Max(0, sum);
            Toast(sum >= 0 ? $"{kg} kg atık {Data.TL(sum)} karşılığında satıldı." : $"{kg} kg genel atık bertarafa gönderildi."); version++;
            CallTruck();
            Sfx.Play(true);
        }
        [NonSerialized] public float totalSales; [NonSerialized] public int loads;
        public void UseBag() { bags = Mathf.Max(0, bags - 1); if (bags == 5 && !autoBags) Toast("Çöp poşeti azaldı (5 kaldı).", true); }
        public void BuyBags(bool auto = false) { if (auto && money < 150) return; if (Pay(150, "Çöp poşeti")) bags += 20; }
        public void BuyStorage() { if (Pay(4000, "Yatırım")) storageCap += 300; }
        public void BuyPosters() { if (posters < 3 && Pay(1500, "Yatırım")) { posters++; foreach (var s in students) s.Learn(.04f, .06f); Toast("Sıfır Atık afişleri asıldı."); } }

        // --- Personel ---
        void NewCandidates()
        {
            candidates.Clear();
            for (int i = 0; i < 4; i++)
            {
                float s = Mathf.Round(Random.Range(.8f, 1.5f) * 20) / 20; bool so = i == 3;
                candidates.Add(new Candidate { name = Data.FirstNames[Random.Range(0, Data.FirstNames.Length)] + " " + Data.LastNames[Random.Range(0, Data.LastNames.Length)], skill = s, sorter = so, salary = Mathf.Round((so ? 520 : 460) * Mathf.Pow(s, 1.2f) / 10) * 10, look = Random.Range(0, 12) });
            }
        }
        public void Hire(Candidate c)
        {
            if (c.sorter && sorters.Count >= map.sortSpots.Length) { Toast("Ayrıştırma bandında boş yer yok.", true); return; }
            if (!Pay(c.salary * (Has(Tech.Otomasyon) ? 3 : 1), "İşe alım")) return;
            candidates.Remove(c); if (c.sorter) AddSorter(c); else AddCollector(c); Toast($"{c.name} işe başladı"); if (night) NightIn(); version++;
        }
        Collector AddCollector(Candidate c)
        {
            var a = new GameObject(c.name).AddComponent<Collector>(); a.transform.SetParent(transform);
            a.Init(c.name, false, 0, c.salary, c.skill, map.dropSpot + new Vector3(-2 - collectors.Count % 4, 0, collectors.Count % 3 - 1), map.Find(ZoneKind.AtikMerkezi), c.look); looks[a] = c.look; collectors.Add(a); return a;
        }
        void AddSorter(Candidate c)
        {
            int spot = 0; while (sorters.Exists(x => x.transform.position == map.sortSpots[spot])) spot++;
            var a = new GameObject(c.name).AddComponent<Sorter>(); a.transform.SetParent(transform); a.Init(c.name, c.salary, c.skill, spot, c.look); looks[a] = c.look; sorters.Add(a);
        }
        readonly Dictionary<Agent, int> looks = new();
        public void Fire(Agent a)
        {
            if (a is Collector c) { if (c.robot) return; collectors.Remove(c); } else if (a is Sorter s) sorters.Remove(s);
            Destroy(a.gameObject); version++;
        }

        // --- Eğitim, araştırma, robot ---
        public void CallTraining(int i)
        {
            if (Holiday) { Toast("Bugün tatil, öğrenciler okulda değil.", true); return; }
            if (educator) { Toast("Şu anda zaten bir eğitim var.", true); return; }
            if (minute < 8 * 60 + 40 || minute > 15 * 60 + 15) { Toast("Eğitimci yalnızca 08:40 - 15:15 arasında çağrılabilir.", true); return; }
            if (!Pay(TrainingCost(i), "Eğitim")) return;
            educator = new GameObject("Eğitimci").AddComponent<Educator>(); educator.Init(Data.Trainings[i]); Toast("Eğitimci yola çıktı, 7 sınıf konferans salonuna gidiyor.");
        }
        bool Working(int t) => Array.Exists(teams, x => x.project == t);
        bool Met(Tech.Node n, Func<int, bool> ok) => Array.TrueForAll(n.all, x => ok(x)) && (n.any.Length == 0 || Array.Exists(n.any, x => ok(x)));
        public TechState State(int t)
        {
            var n = Tech.All[t]; if (tech[t]) return TechState.Tamam; if (Working(t)) return TechState.Suruyor;
            if (n.excl >= 0 && (tech[n.excl] || Working(n.excl))) return TechState.Kapandi; if (queue.Contains(t)) return TechState.Sirada;
            return Met(n, x => tech[x]) ? TechState.Acik : TechState.Kilitli;
        }
        public bool Research(int team, int t)
        {
            if (teams[team].Busy || State(t) is not (TechState.Acik or TechState.Sirada) || !Met(Tech.All[t], x => tech[x])) return false;
            if (!Pay(Cost(t), "Ar-Ge")) return false;
            queue.Remove(t); teams[team].project = t; teams[team].progress = 0; teams[team].need = Minutes(team, t); CleanQueue(); version++; return true;
        }
        /// <summary>Önkoşulu tamam, sürüyor ya da sırada olan her araştırma sıraya girebilir. Para, iş başlarken ödenir.</summary>
        public bool CanQueue(int t)
        {
            var n = Tech.All[t]; if (State(t) is not (TechState.Acik or TechState.Kilitli) || queue.Count >= 5 || n.excl >= 0 && queue.Contains(n.excl)) return false;
            return Met(n, x => tech[x] || Working(x) || queue.Contains(x));
        }
        public void Enqueue(int t) { if (CanQueue(t)) { queue.Add(t); version++; } }
        public void Dequeue(int t) { if (queue.Remove(t)) { CleanQueue(); version++; } }
        void CleanQueue()
        {   // Çıkan ya da kapanan araştırmaya bağlı kalanlar da sıradan düşer
            for (int i = 0; i < queue.Count; i++)
            {
                var n = Tech.All[queue[i]]; int at = i;
                if (tech[queue[i]] || n.excl >= 0 && (tech[n.excl] || Working(n.excl)) || !Met(n, x => tech[x] || Working(x) || queue.IndexOf(x) is var k && k >= 0 && k < at)) { queue.RemoveAt(i); i = -1; }
            }
        }
        void FeedQueue(int team)
        {
            if (teams[team].Busy) return;
            foreach (int t in queue) if (Met(Tech.All[t], x => tech[x]) && money >= Cost(t)) { if (Research(team, t)) Toast($"{teams[team].name} sıradaki işe başladı: {Tech.All[t].name}"); return; }
        }
        public int RobotPrice(RobotSpec s) => Mathf.RoundToInt((Data.RobotCost + s.ExtraCost) * (Has(Tech.Onarim) ? .5f : 1));
        public void BuildRobot(int team, RobotSpec spec)
        {
            if (teams[team].Busy) return; int inWork = 0; foreach (var x in teams) if (x.building) inWork++;
            if (Robots + inWork >= MaxRobots) { Toast("Robot sınırına ulaşıldı.", true); return; }
            if (stock[3] < RobotKg || stock[1] < RobotKg) { Toast($"Depoda {RobotKg} kg metal ve {RobotKg} kg plastik olmalı.", true); return; }
            if (!Pay(RobotPrice(spec), "Robot üretimi")) return; teams[team].spec = spec.Code;
            stock[3] -= RobotKg; stock[1] -= RobotKg; teams[team].building = true; teams[team].progress = 0; teams[team].need = Data.RobotMinutes * (1 - .05f * (teams[team].Level - 1)); version++;
        }
        void Work(Team t)
        {
            if (!t.Busy) return; t.progress += Time.deltaTime * Mul(e => e.work) * (1 + clubs.Perk(Contracts.ClubPerk.Arastirma)); if (t.progress < t.need) return;
            if (t.building) { t.building = false; AddRobot(Array.IndexOf(teams, t), t.spec); Gain(t, 1); Toast($"{t.name} yeni bir temizlik robotu üretti!"); }
            else { int p = t.project; if (Tech.IsEndless(p)) ard[p - Tech.Endless]++; else tech[p] = true; Toast($"Araştırma tamamlandı: {Tech.All[p].name}"); t.project = -1; Gain(t, 2); }
            t.progress = 0; version++; Sfx.Play(true);
        }
        public Collector AddRobot(int team, int spec = 0)
        {
            robotsBuilt++; var a = new GameObject("Robot").AddComponent<Collector>(); a.transform.SetParent(transform); int lab = map.All(ZoneKind.RobotLab)[team];
            a.Init((team == 0 ? "BR-" : "AY-") + robotsBuilt.ToString("00"), true, team, 0, 1, map.zones[lab].Center - Vector3.forward * 4, lab, spec); collectors.Add(a); return a;
        }
        void CheckCert()
        {
            if (cert >= Data.Certs.Length) return; var c = Data.Certs[cert];
            if (recycledKg < c.kg || Awareness < c.aware || Robots < c.robots || Clean < c.clean) return;
            cert++; Money(c.reward, "Belge ödülü"); Toast($"TEBRİKLER! Sıfır Atık Belgesi: {c.name} (+{Data.TL(c.reward)})"); Sfx.Play(true); version++;
            if (cert == Data.Certs.Length) won = true;
        }

        public bool PlaceBin(BinKind k, int zone, Vector3 p, float yaw)
        {
            if (!gate.CanRun(Contracts.ActionKind.Build, out var why)) { Toast(why, true); return false; }
            if (!Pay(Data.BinCost[(int)k], "Kutu alımı")) return false;
            Bin.Create(k, zone, p, yaw); binsPlaced++; Sfx.Play(false); return true;
        }
        [NonSerialized] public int binsPlaced;
        public void RemoveBin(Bin b)
        {
            if (b.Count > 0) { Toast("Önce kutunun boşaltılması gerekir.", true); return; }
            Money(Data.BinCost[(int)b.kind] * .5f, "Kutu iadesi"); bins.Remove(b); Destroy(b.gameObject); version++;
        }

        // --- Kayıt ---
        [Serializable] class SBin { public int k, z; public Vector3 p; public float yaw; public int[] s, m; }
        [Serializable] class SWork { public string n; public bool robot, sorter, away, temp; public int spec, team, area, duty, look; public float sal, skill, wear; public int fix; }
        [Serializable] class SLit { public int w, z; public Vector3 p; }
        [Serializable]
        class SaveData
        {
            public float money, recycled, sales; public int day, bags, cap, cert, posters, trainings, built, placed, red; public bool auto; public string ev; public float wm, pm;
            public int ver, profit, right, wrong, litterN; public float minute, cleanSum; public int cleanN; public bool demo; public float[] know, habit, qual; public List<int> queue = new(); public List<SLit> lit = new(); public List<string> lk = new(); public List<float> lv = new();
            public int[] mixed, stock, proj; public float[] price, aware, prog, need; public bool[] tech, build; public List<SBin> bins = new(); public List<SWork> work = new();
            public int evId = -1, indoor; public float evMin; public bool forced; public List<Effect> eff = new(); public List<Later> later = new(); public List<int> recent = new();
            public float[] kg; public Stats stat = new(); public bool[] hint; public int[] ard, xp, spec, lgR, lgA; public int weeks, champ = -1; public bool lgDue, yearDue;
            public bool night, ads, snowPlay, loose; public List<WxPart> wx = new(), wxNext = new(); public float snow, wet; public int skyDay; public List<Deal> deals = new(); public int craft = -1, craftNow = -1, crafted, dealsDone; public float craftTime; public int[] hallPay, hallGuest; public bool[] hallOn;
            public List<Ext> ext = new(); public float moral, itibar, yearKg, yearSales; public int[] policy; public int yearWins; public List<string> hazK = new(); public List<int> hazD = new();
        }
        /// <summary>Her an kaydedilebilir. Çalışanların taşıdığı atık depoya yazılır, süren eğitimin ücreti geri verilir.</summary>
        public void Save()
        {
            if (gameOver) return; if (dayOver) { Toast("Önce günün raporunu kapat.", true); return; }
            foreach (var c in collectors) c.DropInto(this);
            var d = new SaveData { money = money, recycled = recycledKg, sales = totalSales, day = day, bags = bags, cap = storageCap, cert = cert, posters = posters, trainings = trainingsDone, built = robotsBuilt, placed = binsPlaced, red = redDays, auto = autoBags, ev = eventText, wm = wasteMul, pm = priceMul, mixed = mixed, stock = stock, price = price, tech = tech, ver = 4, profit = profitDays, right = rightToday, wrong = wrongToday, litterN = litterToday, minute = minute, cleanSum = cleanSum, cleanN = cleanN, demo = demoDone, qual = quality, queue = queue, evId = evId, evMin = evMinute, indoor = indoor, forced = forced, eff = effects, later = later, recent = recent, kg = kg, stat = stat, hint = hint, ard = ard, lgR = lgRight, lgA = lgAll, weeks = leagueWeeks, champ = champion, lgDue = leagueDue, yearDue = yearDue, night = night, ads = ads, snowPlay = snowPlay, loose = loose, wx = plan, wxNext = nextPlan, snow = snow, wet = wet, skyDay = skyDay, deals = deals, craft = craft, craftNow = craftNow, crafted = crafted, dealsDone = dealsDone, craftTime = craftTime, hallPay = hallPay, hallGuest = hallGuest, hallOn = hallOn };
            if (educator) d.money += TrainingCost(Array.IndexOf(Data.Trainings, educator.training)); foreach (var l in litter) d.lit.Add(new SLit { w = (int)l.type, z = l.zone, p = l.pos }); foreach (var e in ledger) { d.lk.Add(e.Key); d.lv.Add(e.Value); }
            d.know = students.ConvertAll(s => s.know).ToArray(); d.habit = students.ConvertAll(s => s.habit).ToArray();
            d.aware = students.ConvertAll(s => s.awareness).ToArray(); d.proj = Array.ConvertAll(teams, t => t.project); d.prog = Array.ConvertAll(teams, t => t.progress); d.need = Array.ConvertAll(teams, t => t.need); d.build = Array.ConvertAll(teams, t => t.building); d.xp = Array.ConvertAll(teams, t => t.xp); d.spec = Array.ConvertAll(teams, t => t.spec);
            foreach (var b in bins) d.bins.Add(new SBin { k = (int)b.kind, z = b.zone, p = b.transform.position, yaw = b.transform.eulerAngles.y, s = b.sorted, m = b.mixed });
            foreach (var c in collectors) d.work.Add(new SWork { n = c.title, robot = c.robot, spec = c.robot ? c.spec.Code : 0, away = c.away, temp = c.temp, team = c.team, area = (int)c.area, duty = (int)c.duty, sal = c.salary, skill = c.skill, wear = c.wear, fix = c.state == Collector.S.Arizali ? 1 : c.state == Collector.S.Bakim ? 2 : 0, look = looks.TryGetValue(c, out var l) ? l : 0 });
            foreach (var c in sorters) d.work.Add(new SWork { n = c.title, sorter = true, sal = c.salary, skill = c.skill, look = looks[c] });
            SaveExt(d); try { SaveStore.Write(SavePath, JsonUtility.ToJson(d)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.LogWarning(e.Message); Toast("Oyun kaydedilemedi: dosyaya yazılamıyor.", true); }
        }
        /// <summary>Sürüm 1 kayıtları (yalnızca gün başı) da açılır.</summary>
        public void Load()
        {
            if (!HasSave) { Toast("Kayıt bulunamadı.", true); return; }
            var d = SaveStore.Read<SaveData>(SavePath); if (d == null || d.day < 1) { Toast("Kayıt dosyası bozuk, açılamadı.", true); return; } Apply(d);
        }
        void Apply(SaveData d)
        {
            if (night) NightOut(); ShowStudents(true); yearDone = false; LoadExt(d);
            if (d.ver < 3) { int no = 0; foreach (var w in d.work) { if (w.robot || w.sorter) continue; if (no == 0 && w.n == "Hasan Yılmaz") w.n = "Hüseyin"; if (no == 1 && w.n == "Emine Kaya") { w.n = "Ali dayı"; w.look = 12; } if (++no > 1) break; } } // ilk iki görevlinin eski adları
            foreach (var b in bins) Destroy(b.gameObject); bins.Clear(); foreach (var c in collectors) Destroy(c.gameObject); collectors.Clear(); foreach (var c in sorters) Destroy(c.gameObject); sorters.Clear();
            while (litter.Count > 0) RemoveLitter(litter[0]); ClearWeather(); if (educator) Destroy(educator.gameObject); educator = null; looks.Clear(); ledger.Clear();
            money = d.money; recycledKg = d.recycled; totalSales = d.sales; day = d.day; bags = d.bags; storageCap = d.cap; cert = d.cert; posters = d.posters; trainingsDone = d.trainings; binsPlaced = d.placed; redDays = d.red; autoBags = d.auto; eventText = d.ev; wasteMul = d.wm; priceMul = d.pm;
            Array.Copy(d.mixed, mixed, mixed.Length); Array.Copy(d.stock, stock, stock.Length); Array.Copy(d.price, price, price.Length); Array.Copy(d.price, lastPrice, price.Length); Array.Clear(tech, 0, tech.Length); Array.Copy(d.tech, tech, Mathf.Min(d.tech.Length, tech.Length));
            bool v2 = d.ver >= 2; profitDays = d.profit; demoDone = d.demo; cleanSum = d.cleanSum; cleanN = d.cleanN; batchLog.Clear(); queue.Clear(); if (v2) queue.AddRange(d.queue);
            for (int i = 0; i < quality.Length; i++) quality[i] = v2 ? d.qual[i] : 1; for (int i = 0; i < d.lk.Count; i++) ledger[d.lk[i]] = d.lv[i];
            foreach (var s in students) s.attending = false;
            evId = d.evId; evMinute = d.evMin; indoor = d.indoor; forced = d.forced; blocked = false; effects.Clear(); effects.AddRange(d.eff); later.Clear(); later.AddRange(d.later); recent.Clear(); recent.AddRange(d.recent);
            for (int i = 0; i < students.Count && i < d.aware.Length; i++) { students[i].know = v2 ? d.know[i] : d.aware[i]; students[i].habit = v2 ? d.habit[i] : d.aware[i]; }
            for (int i = 0; i < 2; i++) { teams[i].project = d.proj[i]; teams[i].progress = d.prog[i]; teams[i].need = d.need[i]; teams[i].building = d.build[i]; teams[i].xp = Get(d.xp, i); teams[i].spec = Get(d.spec, i); }
            Fill(d.kg, kg); Fill(d.hint, hint); Fill(d.ard, ard); Fill(d.lgR, lgRight); Fill(d.lgA, lgAll); stat = d.stat ?? new(); leagueWeeks = d.weeks; champion = d.champ; leagueDue = d.lgDue; yearDue = d.yearDue;
            ads = d.ads; craft = d.craft; craftNow = d.craftNow; crafted = d.crafted; craftTime = d.craftTime; dealsDone = d.dealsDone; deals.Clear(); if (d.deals != null) deals.AddRange(d.deals); Fill(d.hallPay, hallPay); Fill(d.hallGuest, hallGuest); Fill(d.hallOn, hallOn); if (d.ver < 3) { NewDeals(); NewHalls(); }
            foreach (var b in d.bins) { var x = Bin.Create((BinKind)b.k, b.z, b.p, b.yaw); x.sorted = b.s; x.mixed = b.m; }
            foreach (var w in d.work)
            {
                if (w.robot) { var r = AddRobot(w.team, w.spec); r.title = r.name = w.n; r.area = (Area)w.area; r.duty = (Duty)w.duty; r.wear = w.wear; if (w.away) r.SendHome(); else if (w.fix > 0) r.Break(w.fix == 2); }
                else { var c = new Candidate { name = w.n, skill = w.skill, salary = w.sal, look = w.look }; if (w.sorter) AddSorter(c); else { var a = AddCollector(c); a.area = (Area)w.area; a.duty = (Duty)w.duty; a.temp = w.temp; if (w.away) a.SendHome(); } }
            }
            robotsBuilt = d.built; dayOver = gameOver = false; minute = v2 ? Mathf.Max(d.minute, Data.DayStart) : Data.DayStart; phaseIdx = 0; while (phaseIdx + 1 < Data.Phases.Length && minute >= Data.Phases[phaseIdx + 1].start) phaseIdx++;
            sim.Jump((int)minute); LockCalendar(); LoadWeather(d); foreach (var l in d.lit) AddLitter((Waste)l.w, l.z, l.p); rightToday = d.right; wrongToday = d.wrong; litterToday = d.litterN;
            NewCandidates(); ShowStudents(!Holiday); SendPhase(); if (d.night) { night = true; NightIn(); } loads++; Toast($"Kayıt yüklendi: {DateText(day)}, {Data.Clock(minute)}"); version++;
        }
        void LoadWeather(SaveData d)
        {   // Hava bilgisi olmayan eski kayıt: yağmur olayı sürüyorsa yağmurla, yoksa yeni bir planla açılır
            plan.Clear(); nextPlan.Clear(); if (d.wx is { Count: > 0 }) plan.AddRange(d.wx); else if (d.indoor > 0) plan.Add(new WxPart { k = (int)Hava.Yagmur }); else DrawPlan(plan, day); if (d.ver < 4) nextPlan.Clear();
            if (d.ver >= 4 && d.wxNext is { Count: > 0 }) nextPlan.AddRange(d.wxNext); else DrawPlan(nextPlan, day + 1); snow = d.snow; wet = d.wet; snowPlay = d.snowPlay; loose = d.loose; skyDay = d.skyDay; warned = false; hava = PlanAt(minute); version++;
        }
        static int Get(int[] a, int i) => a != null && i < a.Length ? a[i] : 0;
        /// <summary>Eski kayıtta olmayan ya da daha kısa olan diziyi sıfırla tamamlar.</summary>
        static void Fill<T>(T[] from, T[] to) { Array.Clear(to, 0, to.Length); if (from != null) Array.Copy(from, to, Mathf.Min(from.Length, to.Length)); }
        public void Restart() { Slot = null; Time.timeScale = 1; UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex); }
    }

    /// <summary>Satışta gelip atığı alan kamyon.</summary>
    public class Truck : MonoBehaviour
    {
        Vector3[] p; int i = 1; float wait;
        public void Init(Vector3[] path) { p = path; transform.position = p[0]; Art.Truck(transform); }
        void Update()
        {
            if (wait > 0) { wait -= Time.deltaTime; return; }
            var d = p[i] - transform.position; float s = 16 * Time.deltaTime;
            if (d.magnitude <= s) { transform.position = p[i]; if (i == 2) wait = 8; if (++i >= p.Length) Destroy(gameObject); return; }
            transform.position += d.normalized * s; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 6);
        }
    }

    /// <summary>Dosyasız, kısa sentez sesler.</summary>
    public static class Sfx
    {
        static AudioSource src; static AudioClip coin, click, bell, alarm;
        static AudioClip Tone(float f0, float f1, float len)
        {
            int n = (int)(44100 * len); var d = new float[n];
            for (int i = 0; i < n; i++) { float t = i / 44100f, f = i < n / 3 ? f0 : f1; d[i] = Mathf.Sin(t * f * 6.283f) * Mathf.Exp(-t * 9) * .22f; }
            var c = AudioClip.Create("ses", n, 1, 44100, false); c.SetData(d, 0); return c;
        }
        /// <summary>Okul zili: iki kısa metalik vuruş dizisi.</summary>
        public static void Bell()
        {
            Ready(); if (!bell)
            {
                const int n = 44100 * 2; var d = new float[n];
                for (int i = 0; i < n; i++) { float t = i / 44100f, hit = t % .085f; d[i] = (Mathf.Sin(t * 1870 * 6.283f) + .6f * Mathf.Sin(t * 2790 * 6.283f) + .3f * Mathf.Sin(t * 4310 * 6.283f)) * Mathf.Exp(-hit * 26) * .05f * Mathf.Clamp01((1.7f - t) * 4); }
                bell = AudioClip.Create("zil", n, 1, 44100, false); bell.SetData(d, 0);
            }
            src.PlayOneShot(bell);
        }
        /// <summary>Tahliye alarmı: iki tonlu, kısık.</summary>
        public static void Alarm()
        {
            Ready(); if (!alarm) { const int n = 44100 * 6; var d = new float[n]; float ph = 0; for (int i = 0; i < n; i++) { float t = i / 44100f; ph += (t % 1 < .5f ? 720 : 560) / 44100f * 6.283f; d[i] = Mathf.Sin(ph) * .07f * Mathf.Clamp01((6 - t) * 2); } alarm = AudioClip.Create("alarm", n, 1, 44100, false); alarm.SetData(d, 0); }
            src.PlayOneShot(alarm);
        }
        static void Ready() { if (!src) { src = new GameObject("Ses").AddComponent<AudioSource>(); coin = Tone(880, 1320, .5f); click = Tone(420, 520, .15f); } }
        public static void Play(bool good)
        {
            Ready(); src.PlayOneShot(good ? coin : click);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using SifirAtik.Contracts;
using UnityEngine;

namespace SifirAtik
{
    /// <summary>Oyunun tek saati. Kritik olaylar Hold ile zamanı tutar, bırakınca oyuncunun hızı geri gelir.</summary>
    public sealed class SimClock : ISimulationClock
    {
        public static readonly float[] Speeds = { 0, 1, 2, 4, 8 };
        public float Time = Data.DayStart; float chosen = 1; readonly Dictionary<string, HoldMode> holds = new();
        public int Day { get; set; } = 1; public int Minute => (int)Time; public float Chosen => chosen;
        public float Speed { get { float s = chosen; foreach (var h in holds) { if (h.Value == HoldMode.Pause) return 0; s = Mathf.Min(s, 1); } return s; } }
        public void SetSpeed(float speed) => chosen = Mathf.Max(0, speed);
        public void Hold(string owner, HoldMode mode) => holds[owner] = mode;
        public void Release(string owner) => holds.Remove(owner);
        public bool Held(string owner) => holds.ContainsKey(owner);
        public void ReleaseAll() => holds.Clear();
    }

    /// <summary>Sistemler birbirini çağırmaz, haberleri buradan yayar. struct mesaj kullandığı için çöp üretmez.</summary>
    public sealed class EventBus : IEventBus
    {
        readonly Dictionary<Type, Delegate> map = new();
        public void Subscribe<T>(Action<T> handler) where T : struct { if (handler == null) return; map.TryGetValue(typeof(T), out var d); map[typeof(T)] = Delegate.Combine(d, handler); }
        public void Unsubscribe<T>(Action<T> handler) where T : struct { if (map.TryGetValue(typeof(T), out var d)) map[typeof(T)] = Delegate.Remove(d, handler); }
        public void Publish<T>(T message) where T : struct { if (map.TryGetValue(typeof(T), out var d)) ((Action<T>)d)?.Invoke(message); }
    }

    /// <summary>Kilitler toplanır; ekranda en öncelikli kilidin sebebi yazar.</summary>
    public sealed class ActionGate : IActionGate
    {
        public const string Deprem = "deprem", Hava = "hava", Takvim = "takvim"; static readonly string[] Order = { Deprem, Hava, Takvim };
        readonly Dictionary<string, (ActionKind kinds, string why)> locks = new(); readonly Func<bool> broke;
        public ActionGate(Func<bool> noMoney) => broke = noMoney;
        public void Lock(string owner, ActionKind kinds, string reason) => locks[owner] = (kinds, reason);
        public void Unlock(string owner) => locks.Remove(owner);
        public void Clear() => locks.Clear();
        public bool CanRun(ActionKind kind, out string reason)
        {
            foreach (var o in Order) if (locks.TryGetValue(o, out var l) && (l.kinds & kind) != 0) { reason = l.why; return false; }
            foreach (var l in locks) if ((l.Value.kinds & kind) != 0) { reason = l.Value.why; return false; }
            if ((kind & (ActionKind.Spend | ActionKind.Travel)) != 0 && broke != null && broke()) { reason = "Bütçe ekside, önce satış yap"; return false; }
            reason = ""; return true;
        }
    }

    /// <summary>Dakikaları atlamadan tek tek işler; 8x hızda da kısa olaylar kaçmaz.</summary>
    public sealed class SimRunner
    {
        readonly List<ISimSystem> systems = new(); int ticked = -1; public IReadOnlyList<ISimSystem> Systems => systems;
        public void Add(ISimSystem s) { systems.Add(s); systems.Sort((a, b) => a.Order.CompareTo(b.Order)); }
        public void Jump(int minute) => ticked = minute;
        public void Step(int day, int minute)
        {
            if (ticked < 0 || minute < ticked || minute - ticked > 180) ticked = minute;
            while (ticked < minute) { ticked++; for (int i = 0; i < systems.Count; i++) systems[i].Tick(day, ticked); }
        }
        public void DayStart(int day, int minute) { ticked = minute; for (int i = 0; i < systems.Count; i++) systems[i].DayStart(day); }
    }

    /// <summary>Kaydı önce yan dosyaya yazar; yarım kalan yazma eldeki kaydı bozmaz.</summary>
    public static class SaveStore
    {
        public static void Write(string path, string json)
        {
            string tmp = path + ".tmp"; File.WriteAllText(tmp, json); if (File.Exists(path)) { File.Copy(path, path + ".bak", true); File.Delete(path); } File.Move(tmp, path);
        }
        /// <summary>Asıl dosya okunamazsa yedeğini dener; ikisi de olmazsa null.</summary>
        public static T Read<T>(string path) where T : class
        {
            foreach (var p in new[] { path, path + ".bak" })
            {
                if (!File.Exists(p)) continue;
                try { var d = JsonUtility.FromJson<T>(File.ReadAllText(p)); if (d != null) return d; } catch (Exception e) { Debug.LogWarning($"Kayıt okunamadı ({Path.GetFileName(p)}): {e.Message}"); }
            }
            return null;
        }
    }

    /// <summary>Resources/Tanimlar altındaki bütün tanım dosyaları.</summary>
    public static class Catalog
    {
        static T[] Load<T>() where T : DefinitionSO { var l = Resources.LoadAll<T>("Tanimlar"); Array.Sort(l, (a, b) => a.order != b.order ? a.order.CompareTo(b.order) : string.CompareOrdinal(a.id, b.id)); return l; }
        static ClubSO[] clubs; static HazardSO[] hazards; static CalendarEventSO[] days; static SocialPostSO[] posts; static RobotPartSO[] parts; static ScenarioSO[] scenes;
        public static ClubSO[] Clubs => clubs ??= Load<ClubSO>(); public static HazardSO[] Hazards => hazards ??= Load<HazardSO>(); public static CalendarEventSO[] Days => days ??= Load<CalendarEventSO>();
        public static SocialPostSO[] Posts => posts ??= Load<SocialPostSO>(); public static RobotPartSO[] Parts => parts ??= Load<RobotPartSO>(); public static ScenarioSO[] Scenarios => scenes ??= Load<ScenarioSO>();
        public static HazardSO Sky(Hava h) { foreach (var x in Hazards) if (x.skyId == (int)h) return x; return null; }
        public static ClubSO Club(string id) => Array.Find(Clubs, x => x.id == id);
        public static ClubGoalSO Goal(string club, string goal) { var c = Club(club); return c ? c.goals.Find(x => x && x.id == goal) : null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { clubs = null; hazards = null; days = null; posts = null; parts = null; scenes = null; }
    }
}

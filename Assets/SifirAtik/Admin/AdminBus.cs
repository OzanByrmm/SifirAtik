#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.IO;
using SifirAtik.Contracts;
using UnityEngine;

namespace SifirAtik
{
    /// <summary>Komutları sistemlere dağıtır. İlk komutta oyun ayrı deneme dosyasına geçer, asıl kayda bir daha yazılmaz.</summary>
    public sealed class AdminBus : IAdminCommandBus
    {
        readonly List<IAdminTestable> systems = new(); public IReadOnlyList<IAdminTestable> Systems => systems;
        public void Register(IAdminTestable s) { if (s != null && !systems.Contains(s)) systems.Add(s); }
        public bool Send(in AdminCommand c, out string message)
        {
            if (Game.Slot == null) { Game.Slot = "sandbox.json"; Game.I.Toast("Deneme oyununa geçildi. Asıl kaydın değişmez."); }
            foreach (var s in systems) if (s.Run(c, out message)) { Game.I.version++; return true; } message = "Bilinmeyen komut: " + c.Id; return false;
        }
    }

    /// <summary>Oyunun bütün deneme komutları.</summary>
    public sealed class GameAdmin : IAdminTestable
    {
        readonly Game g; public GameAdmin(Game game) => g = game; static readonly System.Globalization.CultureInfo Num = System.Globalization.CultureInfo.InvariantCulture;
        static AdminOption O(string group, string label, string id, string arg = "", float v = 0) => new(group, label, new AdminCommand(id, arg, v));
        public IEnumerable<AdminOption> Options()
        {
            yield return O("Genel", "Sınırsız para", "god.toggle"); yield return O("Genel", "Çöp üretimi", "waste.bypass"); yield return O("Genel", "Rastgele olaylar", "event.isolate"); yield return O("Genel", "+10.000 ₺", "money.add", "", 10000);
            yield return O("Zaman", "10:00", "time.set", "", 600); yield return O("Zaman", "12:00", "time.set", "", 720); yield return O("Zaman", "16:30", "time.set", "", 990); yield return O("Zaman", "Ertesi gün", "date.jump", "", 0);
            foreach (var d in Catalog.Days) yield return O("Güne git", $"{d.day}. {d.title}", "date.jump", "", d.day);
            yield return O("Hava", "Açık", "weather.stop"); foreach (var h in Catalog.Hazards) if (!h.hidden) yield return O("Hava", h.title, "weather.start", h.id);
            yield return O("Hava", "Kuru zemin", "wind.set", "wet", 0); yield return O("Hava", "Islak zemin", "wind.set", "wet", 1);
            yield return O("Gizli", "Gizli Easter Egg: Deprem", "secret.quake"); yield return O("Koku", "Kantine koku", "odor.add", "Kantin", 60); yield return O("Koku", "Kokuyu sıfırla", "odor.clear");
            foreach (var c in Catalog.Clubs) yield return O("Bütçe isteği", c.title.Replace(" Kulübü", ""), "club.request", c.id); foreach (var c in Catalog.Clubs) yield return O("Kulüp +30 puan", c.title.Replace(" Kulübü", ""), "club.xp", c.id, 30);
            yield return O("Sosyal", "Gündelik", "social.post", "gunluk"); yield return O("Sosyal", "Koku şikâyeti", "social.post", "koku"); yield return O("Sosyal", "Belediye övgüsü", "social.post", "temiz");
            yield return O("Robot", "Robot ekle", "robot.spawn"); yield return O("Robot", "Robotu boz", "robot.break"); yield return O("Araştırma", "Hepsini aç", "tech.all");
            yield return O("Deneme kaydı", "Kaydet", "scenario.save"); yield return O("Deneme kaydı", "Yükle", "scenario.load"); yield return O("Deneme kaydı", "Asıl oyuna dön", "scenario.reset");
        }
        /// <summary>Açık/kapalı komutların şu anki durumu; değilse null.</summary>
        public bool? On(string id) => id switch { "god.toggle" => g.god, "waste.bypass" => !g.wasteOff, "event.isolate" => !g.eventsOff, _ => null };
        public bool Run(in AdminCommand c, out string m)
        {
            m = ""; string arg = c.Arg;
            switch (c.Id)
            {
                case "god.toggle": g.god = !g.god; m = g.god ? "Harcamalar bedava" : "Harcamalar normal"; return true;
                case "waste.bypass": g.wasteOff = !g.wasteOff; m = g.wasteOff ? "Yeni çöp çıkmayacak" : "Çöp üretimi açık"; return true;
                case "event.isolate": g.eventsOff = !g.eventsOff; m = g.eventsOff ? "Olaylar kapalı" : "Olaylar açık"; return true;
                case "money.add": g.Money(c.Value, "Deneme"); return true;
                case "time.set": m = g.JumpTime(c.Value) ? "" : "Saat yalnızca gündüz ve ileriye alınır"; return true;
                case "date.jump": g.JumpDay((int)c.Value); return true;
                case "weather.start": var h = System.Array.Find(Catalog.Hazards, x => x.id == arg); if (h) g.ForceWeather((Hava)h.skyId); return true;
                case "weather.stop": g.ForceWeather(Hava.Acik); return true;
                case "wind.set": g.wet = c.Value; return true;
                case "secret.quake": if (g.night || g.dayOver) m = "Gündüz denenmeli"; else g.quake.Trigger(); return true;
                case "odor.add": g.odor.Add(g.map.zones.FindIndex(z => z.name == arg), c.Value); UI.I.SetMap(MapMode.Koku); return true;
                case "odor.clear": g.odor.ResetState(); return true;
                case "club.request": var d = Catalog.Club(arg); if (g.clubs.asks.Exists(x => x.club == arg && x.state == Ask.Acik)) m = "Zaten bekleyen isteği var"; else g.clubs.Raise(d, d.goals[Random.Range(0, d.goals.Count)], g.day + 3, g.day + 4); return true;
                case "club.xp": g.clubs.Find(arg).xp += (int)c.Value; return true;
                case "social.post": g.social.Say(arg, arg == "koku" ? g.map.Find(ZoneKind.Kantin) : -1, "", true); return true;
                case "robot.spawn": if (g.Robots >= g.MaxRobots) m = "Robot sınırı dolu"; else g.AddRobot(g.Robots % 2); return true;
                case "robot.break": var r = g.collectors.Find(x => x.robot && !x.away && x.state != Collector.S.Arizali); if (r) { r.Break(false); g.bus.Publish(new RobotBroke(r.title, r.zone)); } else m = "Çalışan robot yok"; return true;
                case "tech.all": for (int i = 0; i < Tech.All.Length; i++) if (!Tech.IsEndless(i) && (Tech.All[i].excl < 0 || !g.tech[Tech.All[i].excl])) g.tech[i] = true; return true;
                case "scenario.save": g.Save(); m = "Deneme kaydedildi"; return true;
                case "scenario.load": if (Game.HasSave) g.Load(); else m = "Deneme kaydı yok"; return true;
                case "scenario.reset": g.god = g.wasteOff = g.eventsOff = false; UI.I.LeaveSlot(); return true;
            }
            return false;
        }
    }
}
#endif

using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SifirAtik
{
    [Serializable] public class Deal { public string who; public int waste, kg, pay, due; }

    /// <summary>Atık satışı dışındaki gelirler: siparişler, atölye ürünleri, akşam kirası, robot kirası ve reklam.</summary>
    public partial class Game
    {
        // ---------- Siparişler ----------
        static readonly string[] Buyer = { "Defter fabrikası", "Plastik boru atölyesi", "Cam ustası", "Dökümhane", "Belediye serası", "Pil geri kazanım tesisi" };
        public readonly List<Deal> deals = new();
        void NewDeals()
        {
            deals.RemoveAll(d => d.due < day); if (deals.Count == 0) AddDeal(); if (deals.Count < 3 && Random.value < .6f) AddDeal();
        }
        void AddDeal()
        {
            int w = 0; for (int t = 0; t < 12; t++) { w = Random.value < .12f ? (int)Waste.Pil : Random.Range(0, 5); if (!deals.Exists(d => d.waste == w)) break; }
            float n = Random.Range(30, 75) + Mathf.Min(day, 25) * 4; if (w == (int)Waste.Pil) n *= .3f; int kilo = Mathf.Max(10, Mathf.RoundToInt(n / 10) * 10);
            deals.Add(new Deal { who = Buyer[w], waste = w, kg = kilo, pay = Mathf.RoundToInt(kilo * Data.BasePrice[w] * Random.Range(1.5f, 1.9f) * PriceBoost / 10) * 10, due = day + Random.Range(2, 5) });
        }
        public void Deliver(Deal d)
        {
            if (!deals.Contains(d)) return; if (stock[d.waste] < d.kg) { Toast("Depoda bu sipariş için yeterli atık yok.", true); return; }
            stock[d.waste] -= d.kg; if (stock[d.waste] == 0) quality[d.waste] = 1; deals.Remove(d); Money(d.pay, "Siparişler"); saleTotal += d.pay; totalSales += d.pay; dealsDone++;
            Toast($"{d.who} siparişini aldı: +{Data.TL(d.pay)}"); CallTruck(); Sfx.Play(true); version++;
        }
        [NonSerialized] public int dealsDone;
        void CallTruck() { if (truck) return; truck = new GameObject("Geri dönüşüm kamyonu").AddComponent<Truck>(); truck.Init(map.truckPath); }

        // ---------- Atölye ----------
        public class Craft { public string name; public int waste, kg, pay, minutes; }
        /// <summary>Sıra numarası kayıtta kullanılır.</summary>
        public static readonly Craft[] Crafts =
        {
            new() { name = "Geri dönüşüm defteri", waste = 0, kg = 20, pay = 300, minutes = 90 }, new() { name = "Plastik saksı", waste = 1, kg = 20, pay = 460, minutes = 110 }, new() { name = "Cam fanus", waste = 2, kg = 20, pay = 260, minutes = 90 },
            new() { name = "Metal kalemlik", waste = 3, kg = 15, pay = 640, minutes = 130 }, new() { name = "Gübre torbası", waste = 4, kg = 20, pay = 220, minutes = 80 }
        };
        /// <summary>craft: seçilen ürün, craftNow: tezgâhtaki ürün; ikisi de yoksa -1.</summary>
        [NonSerialized] public int craft = -1, craftNow = -1, crafted; [NonSerialized] public float craftTime;
        public bool WorkshopOpen => !night && minute >= 8 * 60 + 40 && minute < 16 * 60 + 30;
        public int CraftPay(Craft c) => Mathf.RoundToInt(c.pay * PriceBoost);
        void TickCraft()
        {
            if (!WorkshopOpen) return;
            if (craftNow < 0) { if (craft < 0 || stock[Crafts[craft].waste] < Crafts[craft].kg) return; var n = Crafts[craft]; stock[n.waste] -= n.kg; if (stock[n.waste] == 0) quality[n.waste] = 1; craftNow = craft; craftTime = 0; }
            var c = Crafts[craftNow]; craftTime += Time.deltaTime; if (craftTime < c.minutes) return; Money(CraftPay(c), "Atölye ürünleri"); crafted++; craftNow = -1; craftTime = 0;
        }

        // ---------- Kiralama ve reklam ----------
        public static readonly string[] HallName = { "Spor salonu", "Konferans salonu" };
        static readonly string[][] Guest = { new[] { "Mahalle basketbol turnuvası", "Halk oyunları provası", "Voleybol kulübü antrenmanı" }, new[] { "Tiyatro topluluğu gecesi", "Belediye film gösterimi", "Müzik kursu dinletisi" } };
        /// <summary>Bu akşam için teklif (0 yok); kabul edilince salon gece kullanılır ve çöp kalır.</summary>
        public readonly int[] hallPay = new int[2], hallGuest = new int[2]; public readonly bool[] hallOn = new bool[2]; [NonSerialized] public bool ads;
        public const int AdPay = 300, RobotRent = 600; static readonly int[] HallLitter = { 30, 18 };
        public string HallGuest(int i) => Guest[i][hallGuest[i] % 3];
        void NewHalls() { for (int i = 0; i < 2; i++) { hallOn[i] = false; hallPay[i] = Random.value < .5f ? (i == 0 ? 800 : 500) + Random.Range(0, 5) * 100 : 0; hallGuest[i] = Random.Range(0, 3); } }
        public void RentHall(int i) { if (hallPay[i] == 0 || hallOn[i] || night) return; if (!gate.CanRun(Contracts.ActionKind.Organize, out var why)) { Toast(why, true); return; } hallOn[i] = true; Money(hallPay[i], "Kiralama"); Toast($"{HallName[i]} bu akşam için kiralandı: +{Data.TL(hallPay[i])}"); version++; }
        void UseHalls()
        {
            for (int i = 0; i < 2; i++) { if (!hallOn[i]) continue; hallOn[i] = false; hallPay[i] = 0; int z = map.Find(i == 0 ? ZoneKind.Spor : ZoneKind.Konferans); for (int n = 0; n < HallLitter[i]; n++) AddLitter((Waste)Random.Range(0, 5), z, map.zones[z].RandomPoint(1.5f)); }
        }
        public Collector RobotOut => collectors.Find(c => c.robot && c.away);
        public void RentRobot()
        {
            if (night || RobotOut) return; var r = collectors.Find(c => c.robot && !c.away); if (!r) return; r.SendHome(); Money(RobotRent, "Kiralama"); Toast($"{r.title} bugün belediye için çalışıyor: +{Data.TL(RobotRent)}"); version++;
        }
        public void ToggleAds() { ads = !ads; version++; }
        void AdsEvening() { if (!ads) return; Money(AdPay, "Reklam panosu"); foreach (var s in students) s.habit *= .985f; }
    }
}

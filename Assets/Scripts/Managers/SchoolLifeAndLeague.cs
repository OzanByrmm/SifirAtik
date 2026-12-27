using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ClassLeagueEntry
{
    public string className;
    public int floorIndex;
    public int seasonPoints;
    public int lastDayDelta;
    [System.NonSerialized] public WasteSourceZone linkedZone;
}

[System.Serializable]
public class CafeteriaMenuDef
{
    public string dishName;
    public string effectSummary;
    public float organicIntervalMult; // <1: daha çok yemekhane atığı, >1: daha az
    public float dailyMoraleDelta;
}

public class SchoolLifeAndLeague : MonoBehaviour
{
    public static SchoolLifeAndLeague Instance { get; private set; }

    public List<ClassLeagueEntry> LeagueStandings { get; private set; } = new List<ClassLeagueEntry>();
    public CafeteriaMenuDef CurrentMenu { get; private set; }

    private bool zonesBound = false;

    private static readonly string[] ClassNames = {
        "9-A", "9-B", "9-C",
        "10-A", "10-B", "10-C",
        "11-A", "11-B", "12-A"
    };

    private static readonly CafeteriaMenuDef[] MenuPool = {
        new CafeteriaMenuDef { dishName = "Tavuk Döner & Ayran", effectSummary = "Moral +4 • İsraf %30 Az", organicIntervalMult = 1.42f, dailyMoraleDelta = 4f },
        new CafeteriaMenuDef { dishName = "Köfte & Patates Püresi", effectSummary = "Moral +3 • İsraf %20 Az", organicIntervalMult = 1.25f, dailyMoraleDelta = 3f },
        new CafeteriaMenuDef { dishName = "Mantı & Çoban Salata", effectSummary = "Moral +5 • İsraf %35 Az", organicIntervalMult = 1.50f, dailyMoraleDelta = 5f },
        new CafeteriaMenuDef { dishName = "Kuru Fasulye & Pilav", effectSummary = "Moral +1 • Normal Atık", organicIntervalMult = 1.00f, dailyMoraleDelta = 1f },
        new CafeteriaMenuDef { dishName = "Mercimek Çorbası & Makarna", effectSummary = "Moral +1 • Hafif İsraf", organicIntervalMult = 0.90f, dailyMoraleDelta = 1f },
        new CafeteriaMenuDef { dishName = "Ispanak & Yoğurt", effectSummary = "Moral -2 • İsraf 1.4x!", organicIntervalMult = 0.72f, dailyMoraleDelta = -2f },
        new CafeteriaMenuDef { dishName = "Pırasa & Bulgur Pilavı", effectSummary = "Moral -3 • İsraf 1.7x!", organicIntervalMult = 0.58f, dailyMoraleDelta = -3f },
        new CafeteriaMenuDef { dishName = "Bamya & Şehriye Pilavı", effectSummary = "Moral -3 • İsraf 1.8x!", organicIntervalMult = 0.55f, dailyMoraleDelta = -3f }
    };

    void Awake()
    {
        Instance = this;
        RollDailyMenu();
    }

    void Start()
    {
        BindClassZonesIfNeeded();
    }

    public void BindClassZonesIfNeeded()
    {
        if (zonesBound || SchoolRTSManager.Instance == null) return;
        var zones = SchoolRTSManager.Instance.classroomZones;
        if (zones == null || zones.Count == 0) return;

        LeagueStandings.Clear();
        int count = Mathf.Min(ClassNames.Length, zones.Count);
        for (int i = 0; i < count; i++)
        {
            var z = zones[i];
            if (z != null) z.zoneName = $"Sinif_{ClassNames[i]}";
            LeagueStandings.Add(new ClassLeagueEntry
            {
                className = ClassNames[i],
                floorIndex = (z != null) ? z.floorIndex : (i / 3) + 1,
                seasonPoints = 0,
                lastDayDelta = 0,
                linkedZone = z
            });
        }
        zonesBound = true;
    }

    public void RollDailyMenu()
    {
        CurrentMenu = MenuPool[Random.Range(0, MenuPool.Length)];
    }

    public float GetCafeteriaMenuWasteIntervalMultiplier()
    {
        return (CurrentMenu != null) ? CurrentMenu.organicIntervalMult : 1f;
    }

    public void OnDayCompleted(int finishedDay)
    {
        BindClassZonesIfNeeded();

        // 1. Günün yemekhane menüsü moral etkisi
        if (CurrentMenu != null && CurrentMenu.dailyMoraleDelta != 0f)
        {
            SchoolCoreSystems.Instance?.ModifyMorale(CurrentMenu.dailyMoraleDelta);
        }

        // 2. Temiz Sınıf Ligi günlük puanlama
        for (int i = 0; i < LeagueStandings.Count; i++)
        {
            var entry = LeagueStandings[i];
            int wasteCount = 0;
            if (entry.linkedZone != null)
            {
                Vector3 zp = entry.linkedZone.transform.position;
                for (int wIdx = 0; wIdx < WasteItem.AllItems.Count; wIdx++)
                {
                    WasteItem w = WasteItem.AllItems[wIdx];
                    if (w == null || w.isPickedUp) continue;
                    if (Mathf.Abs(w.transform.position.y - zp.y) > 2.6f) continue;
                    if (Vector2.Distance(new Vector2(w.transform.position.x, w.transform.position.z), new Vector2(zp.x, zp.z)) <= 8.5f)
                        wasteCount++;
                }
            }

            int delta = (wasteCount == 0) ? 15 : (wasteCount <= 2 ? 10 : (wasteCount <= 5 ? 4 : -3));
            entry.lastDayDelta = delta;
            entry.seasonPoints = Mathf.Max(0, entry.seasonPoints + delta);
        }

        LeagueStandings.Sort((a, b) => b.seasonPoints.CompareTo(a.seasonPoints));

        // Her 4 günde bir lig şampiyonu kutlaması
        if (finishedDay % 4 == 0 && LeagueStandings.Count > 0)
        {
            var champ = LeagueStandings[0];
            RecyclingBin.SchoolBudget += 50;
            SchoolCoreSystems.Instance?.ModifyMorale(4f);
            if (SchoolRTSManager.Instance != null)
                SchoolRTSManager.Instance.studentEcoAwareness = Mathf.Clamp(SchoolRTSManager.Instance.studentEcoAwareness + 3f, 0f, 100f);

            SchoolCoreSystems.Instance?.ShowBanner($"TEMİZ SINIF LİGİ: {champ.className} zirvede! (+50 TL, +4 Moral, +3 Bilinç)");
            PrincipalDeskAndSocial.Instance?.AddSocialPost("@okul_itiraf",
                $"{champ.className} sınıfı Temiz Sınıf Ligi'nde yine 1. oldu, teneffüs müziğini onlar seçiyor!", champ.floorIndex, false, false);
        }

        // Ertesi sabah için yeni menü çek
        RollDailyMenu();
    }
}

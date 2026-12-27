using System.Collections.Generic;
using UnityEngine;

public enum SchoolSeason
{
    Alisma = 0,            // Gün 1–8: Eyl–Ekm
    KisKapaliKoridor = 1,  // Gün 9–16: Kas–Ara (Bahçe kapalı, iç mekan yoğun!)
    BaharEtkinlik = 2,     // Gün 17–24: Şub–Mar (Turnuva & Proje Sergisi)
    FinalViraji = 3        // Gün 25–32: Nis–May (Sınav Haftası & Yıl Sonu Müfettişi)
}

public enum InspectorTraitId
{
    DataAutomationLover = 0, // Sensör, robot ve ölçülebilir veriye hayran
    PeopleCultureLover = 1,  // Öğrenci bilinci, moral ve gönüllülük odaklı
    FiscalDisciplineHawk = 2,// Sıkı bütçe, temiz depo ve ekonomik verimlilik
    ZeroContamHunter = 3     // Sıfır kirli atık ve kusursuz ayrıştırma takıntılı
}

[System.Serializable]
public class ScheduledCalendarEvent
{
    public int day;
    public string title;
    public string prepHint;
    public int targetFloor;
    public bool resolved;
}

[System.Serializable]
public class InspectorTraitInfo
{
    public InspectorTraitId id;
    public string displayName;
    public string rumorHint;
    public string confirmedDesc;
    public string counterplayTip;
}

[System.Serializable]
public class YearEndReportData
{
    public int finalScore;
    public int baseCleanlinessScore;
    public int budgetAndEfficiencyScore;
    public int cultureAndMoraleScore;
    public int trait1Bonus;
    public int trait2Bonus;
    public string schoolTitle;
    public string inspectorVerdict;
    public bool passed;
}

public class SchoolCalendarAndInspector : MonoBehaviour
{
    public static SchoolCalendarAndInspector Instance { get; private set; }

    public const int TotalYearDays = 32;

    public List<ScheduledCalendarEvent> Milestones { get; private set; } = new List<ScheduledCalendarEvent>();

    public InspectorTraitId PrimaryTrait { get; private set; }
    public InspectorTraitId SecondaryTrait { get; private set; }

    public bool PrimaryTraitRumored { get; set; }
    public bool PrimaryTraitConfirmed { get; set; }
    public bool SecondaryTraitRumored { get; set; }
    public bool SecondaryTraitConfirmed { get; set; }

    public bool YearCompleted { get; private set; }
    public YearEndReportData LastYearEndReport { get; private set; }

    public int CurrentDay => (SchoolRTSManager.Instance != null) ? SchoolRTSManager.Instance.currentDay : 1;

    public SchoolSeason CurrentSeason
    {
        get
        {
            int idx = Mathf.Clamp((CurrentDay - 1) / 8, 0, 3);
            return (SchoolSeason)idx;
        }
    }

    public bool IsWinterCourtyardClosed => CurrentSeason == SchoolSeason.KisKapaliKoridor;
    public bool IsExamWeek => CurrentDay >= 27 && CurrentDay <= 30;

    void Awake()
    {
        Instance = this;
        RollInspectorTraits();
        BuildScheduledMilestones();
    }

    void RollInspectorTraits()
    {
        PrimaryTrait = (InspectorTraitId)Random.Range(0, 4);
        int second = Random.Range(0, 3);
        if (second >= (int)PrimaryTrait) second++;
        SecondaryTrait = (InspectorTraitId)second;

        PrimaryTraitRumored = false;
        PrimaryTraitConfirmed = false;
        SecondaryTraitRumored = false;
        SecondaryTraitConfirmed = false;
        YearCompleted = false;
        LastYearEndReport = null;
    }

    void BuildScheduledMilestones()
    {
        Milestones.Clear();
        Milestones.Add(new ScheduledCalendarEvent
        {
            day = 4,
            title = "İlçe Çevre Semineri",
            prepHint = "Zemin kata ekstra kutu + temiz koridor hazırla!",
            targetFloor = 0
        });
        Milestones.Add(new ScheduledCalendarEvent
        {
            day = 8,
            title = "Temiz Sınıf Ligi Haftası",
            prepHint = "Sınıf katlarında (1-3) yer çöpünü düşük tut!",
            targetFloor = 1
        });
        Milestones.Add(new ScheduledCalendarEvent
        {
            day = 12,
            title = "Kış Kar Fırtınası",
            prepHint = "Bahçe kapalı; tüm öğrenciler bina içinde toplanır!",
            targetFloor = 0
        });
        Milestones.Add(new ScheduledCalendarEvent
        {
            day = 16,
            title = "1. Dönem Karnesi & Kulis Raporu",
            prepHint = "İlk yarı notu + 1. Müfettiş özelliği kesinleşir.",
            targetFloor = -1
        });
        Milestones.Add(new ScheduledCalendarEvent
        {
            day = 20,
            title = "Okullar Arası Basketbol Turnuvası",
            prepHint = "Kantin ve bahçede 2.4x şişe/ambalaj akını!",
            targetFloor = 0
        });
        Milestones.Add(new ScheduledCalendarEvent
        {
            day = 24,
            title = "TÜBİTAK & Atölye Proje Sergisi",
            prepHint = "Atölyeler 1.8x hızlı, sınıflarda kağıt 2x!",
            targetFloor = 2
        });
        Milestones.Add(new ScheduledCalendarEvent
        {
            day = 28,
            title = "Yıl Sonu Sınav Haftası",
            prepHint = "Kağıt tüketimi artar; erken zil ağır moral kırar!",
            targetFloor = 3
        });
        Milestones.Add(new ScheduledCalendarEvent
        {
            day = 32,
            title = "Bakanlık Yıl Sonu Müfettiş Finali",
            prepHint = "Yıl boyu emeğinin büyük denetimi!",
            targetFloor = -1
        });
    }

    public void RestoreInspectorState(int primary, int secondary, bool pRumored, bool pConfirmed, bool sRumored, bool sConfirmed)
    {
        PrimaryTrait = (InspectorTraitId)Mathf.Clamp(primary, 0, 3);
        SecondaryTrait = (InspectorTraitId)Mathf.Clamp(secondary, 0, 3);
        PrimaryTraitRumored = pRumored;
        PrimaryTraitConfirmed = pConfirmed;
        SecondaryTraitRumored = sRumored;
        SecondaryTraitConfirmed = sConfirmed;
        YearCompleted = false;
    }

    public List<int> GetResolvedMilestoneDays()
    {
        var list = new List<int>();
        for (int i = 0; i < Milestones.Count; i++)
            if (Milestones[i].resolved) list.Add(Milestones[i].day);
        return list;
    }

    public void RestoreResolvedMilestones(List<int> resolvedDays)
    {
        for (int i = 0; i < Milestones.Count; i++)
            Milestones[i].resolved = resolvedDays != null && resolvedDays.Contains(Milestones[i].day);
    }

    public void TriggerBankruptcyGameOver()
    {
        if (YearCompleted) return;
        YearCompleted = true;
        LastYearEndReport = new YearEndReportData
        {
            finalScore = 0,
            baseCleanlinessScore = 0,
            budgetAndEfficiencyScore = 0,
            cultureAndMoraleScore = 0,
            trait1Bonus = 0,
            trait2Bonus = 0,
            schoolTitle = "İflas Eden Kampüs",
            inspectorVerdict = "3 gün üst üste ağır bütçe açığı nedeniyle müdürlük göreviniz sonlandırıldı.",
            passed = false
        };
        SchoolRTSManager.Instance?.SetGameSpeed(0f);
        CloudOverlayPanels.Instance?.ShowYearEndReportModal(LastYearEndReport);
    }

    public string GetSeasonShortTurkish()
    {
        switch (CurrentSeason)
        {
            case SchoolSeason.Alisma: return "Eyl-Ekm";
            case SchoolSeason.KisKapaliKoridor: return "Kas-Ara (Kış)";
            case SchoolSeason.BaharEtkinlik: return "Şub-Mar";
            default: return "Nis-May";
        }
    }

    public string GetUpcomingCalendarBanner(int day)
    {
        for (int i = 0; i < Milestones.Count; i++)
        {
            var m = Milestones[i];
            if (m.resolved) continue;
            int diff = m.day - day;
            if (diff == 0) return $"BUGÜN: {m.title}!";
            if (diff == 1) return $"YARIN: {m.title} — Hazırlan!";
            if (diff == 2) return $"T-2 Gün: {m.title}";
            if (diff > 2) return $"Sıradaki (G{m.day}): {m.title}";
        }
        return YearCompleted ? "Yıl Sonu Finali Tamamlandı" : "Sakin Okul Günü";
    }

    public static InspectorTraitInfo GetTraitInfo(InspectorTraitId id)
    {
        switch (id)
        {
            case InspectorTraitId.DataAutomationLover:
                return new InspectorTraitInfo
                {
                    id = id,
                    displayName = "Veri & Otomasyon Hayranı",
                    rumorHint = "Kulis: Müfettiş akıllı sensör ve robotik raporlarına bayılıyormuş.",
                    confirmedDesc = "Sensörlü kutular, 7444-Bot filosu ve gelişmiş atölyeler ekstra puan getirir.",
                    counterplayTip = "Robotsuz gidiyorsan bile birkaç Akıllı Sensör takarak açığı kapatabilirsin."
                };
            case InspectorTraitId.PeopleCultureLover:
                return new InspectorTraitInfo
                {
                    id = id,
                    displayName = "İnsan & Kültür Odaklı",
                    rumorHint = "Kulis: Müfettiş öğrencilerin gözüne ve okul iklimine bakıyormuş.",
                    confirmedDesc = "Yüksek Çevre Bilinci, Moral ve Çevre Kulübü katılımı ekstra puan getirir.",
                    counterplayTip = "Robot ağırlıklı olsan da seminer & müzikle morali %75+ tut."
                };
            case InspectorTraitId.FiscalDisciplineHawk:
                return new InspectorTraitInfo
                {
                    id = id,
                    displayName = "Mali Disiplin Şahini",
                    rumorHint = "Kulis: Müfettiş ilk iş bütçe defterini ve kârlılığı açıyormuş.",
                    confirmedDesc = "Sağlam kasa bakiyesi, düşük gerilim ve aktif üretim hattı bonus kazandırır.",
                    counterplayTip = "Son haftaya girerken depodaki temiz stokları satıp kasayı güçlendir."
                };
            default:
                return new InspectorTraitInfo
                {
                    id = id,
                    displayName = "Sıfır Kontaminasyon Avcısı",
                    rumorHint = "Kulis: Müfettiş yanlış kutuya atılmış tek bir çöpü affetmiyormuş.",
                    confirmedDesc = "Kirli atık stoğu sıfıra yakın ve yüksek akademik disiplin ekstra puan getirir.",
                    counterplayTip = "Final öncesi depodaki kirli stoğu mutlaka ayrıştır ya da bertaraf et."
                };
        }
    }

    public float GetSeasonWasteIntervalMultiplier(WasteSourceZone zone)
    {
        if (zone == null) return 1f;
        float mult = 1f;
        int day = CurrentDay;

        // Kışın bahçe kapalı olduğu için bina içi koridor/kantin/sınıf yoğunluğu artar
        if (IsWinterCourtyardClosed && !zone.zoneName.Contains("Bahce"))
        {
            mult *= 0.76f;
        }

        if (day == 20 && (zone.zoneName.Contains("Kantin") || zone.zoneName.Contains("Bahce")))
        {
            mult *= 0.42f;
        }
        else if (day == 24 && zone.zoneName.Contains("Sinif"))
        {
            mult *= 0.50f;
        }
        else if (IsExamWeek && zone.zoneName.Contains("Sinif"))
        {
            mult *= 0.58f;
        }

        return mult;
    }

    int CountGroundWasteOnFloor(int floorIdx)
    {
        float floorY = floorIdx * 5.5f;
        int c = 0;
        for (int i = 0; i < WasteItem.AllItems.Count; i++)
        {
            WasteItem w = WasteItem.AllItems[i];
            if (w != null && !w.isPickedUp && Mathf.Abs(w.transform.position.y - floorY) <= 2.6f)
                c++;
        }
        return c;
    }

    int CountFullBinsOnFloor(int floorIdx)
    {
        float floorY = floorIdx * 5.5f;
        int c = 0;
        for (int i = 0; i < RecyclingBin.AllBins.Count; i++)
        {
            RecyclingBin b = RecyclingBin.AllBins[i];
            if (b != null && !b.isGeneralDumpster && b.IsFull && Mathf.Abs(b.transform.position.y - floorY) <= 2.6f)
                c++;
        }
        return c;
    }

    int EvaluateSingleTraitBonus(InspectorTraitId trait)
    {
        float awareness = (SchoolRTSManager.Instance != null) ? SchoolRTSManager.Instance.studentEcoAwareness : 50f;
        float morale = (SchoolCoreSystems.Instance != null) ? SchoolCoreSystems.Instance.studentMorale : 75f;
        float academic = (SchoolCoreSystems.Instance != null) ? SchoolCoreSystems.Instance.academicSuccess : 80f;
        int dirtyStock = (WasteStorageDepot.Instance != null) ? WasteStorageDepot.Instance.contaminatedStockKg : 0;
        int sensorBins = 0;
        for (int i = 0; i < RecyclingBin.AllBins.Count; i++)
        {
            var b = RecyclingBin.AllBins[i];
            if (b != null && !b.isGeneralDumpster && b.hasSmartSensor) sensorBins++;
        }

        switch (trait)
        {
            case InspectorTraitId.DataAutomationLover:
                int techPts = sensorBins * 2 + CleanBotAgent.AllBots.Count * 5 + WorkshopStation.GetMaxAnyWorkshopLevel() * 2;
                return Mathf.Clamp(techPts - 4, -8, 12);

            case InspectorTraitId.PeopleCultureLover:
                int ecoUnits = (SchoolCoreSystems.Instance != null) ? SchoolCoreSystems.Instance.CountUnitsByRole(UnitRole.EcoClubStudent) : 0;
                float cultureMetric = (awareness * 0.45f + morale * 0.45f + ecoUnits * 8f) - 55f;
                return Mathf.Clamp(Mathf.RoundToInt(cultureMetric * 0.35f), -8, 12);

            case InspectorTraitId.FiscalDisciplineHawk:
                float tension = (SchoolDataHub.Instance != null) ? SchoolDataHub.Instance.State.campusTension : 10f;
                float moneyScore = (RecyclingBin.SchoolBudget >= 450) ? 10f : (RecyclingBin.SchoolBudget >= 250 ? 5f : (RecyclingBin.SchoolBudget < 0 ? -8f : 0f));
                if (tension > 60f) moneyScore -= 4f;
                return Mathf.Clamp(Mathf.RoundToInt(moneyScore), -8, 12);

            default:
                int contamScore = (dirtyStock == 0) ? 9 : (dirtyStock <= 5 ? 3 : -Mathf.Min(8, dirtyStock));
                if (academic >= 80f) contamScore += 3;
                return Mathf.Clamp(contamScore, -8, 12);
        }
    }

    public int CalculateLiveEstimatedScore(out YearEndReportData report)
    {
        int totalGround = 0;
        int fullBins = 0;
        for (int i = 0; i < WasteItem.AllItems.Count; i++)
            if (WasteItem.AllItems[i] != null && !WasteItem.AllItems[i].isPickedUp) totalGround++;
        for (int i = 0; i < RecyclingBin.AllBins.Count; i++)
            if (RecyclingBin.AllBins[i] != null && !RecyclingBin.AllBins[i].isGeneralDumpster && RecyclingBin.AllBins[i].IsFull) fullBins++;

        float awareness = (SchoolRTSManager.Instance != null) ? SchoolRTSManager.Instance.studentEcoAwareness : 50f;
        float morale = (SchoolCoreSystems.Instance != null) ? SchoolCoreSystems.Instance.studentMorale : 75f;
        float academic = (SchoolCoreSystems.Instance != null) ? SchoolCoreSystems.Instance.academicSuccess : 80f;
        float tension = (SchoolDataHub.Instance != null) ? SchoolDataHub.Instance.State.campusTension : 10f;

        // %76 çekirdek okul düzeni + 2 müfettiş özelliği (en fazla ±12'şer)
        int cleanBase = Mathf.Clamp(35 - totalGround * 2 - fullBins * 4 + Mathf.Min(10, RecyclingBin.TotalRecyclingScore / 45), 0, 35);
        int effBase = Mathf.Clamp(Mathf.RoundToInt((RecyclingBin.SchoolBudget / 35f) + (100f - tension) * 0.1f), 0, 20);
        int cultureBase = Mathf.Clamp(Mathf.RoundToInt((awareness * 0.10f) + (morale * 0.08f) + (academic * 0.07f)), 0, 25);

        int t1 = EvaluateSingleTraitBonus(PrimaryTrait);
        int t2 = EvaluateSingleTraitBonus(SecondaryTrait);
        int finalScore = Mathf.Clamp(cleanBase + effBase + cultureBase + t1 + t2, 0, 100);

        string title;
        if (finalScore < 45) title = "Kınama Alan Okul";
        else if (CleanBotAgent.AllBots.Count >= 2 || SchoolSkillTree.IsUnlocked(SkillId.CleanBotUnlock)) title = "Otonom Teknoloji Üssü";
        else if (SchoolSkillTree.IsUnlocked(SkillId.FactoryMassLine) || SchoolSkillTree.IsUnlocked(SkillId.IndustrialContract)) title = "Döngüsel Mikro-Fabrika";
        else if (awareness >= 72f) title = "Yeşil Bayraklı Kampüs";
        else if (SchoolCoreSystems.Instance != null && SchoolCoreSystems.Instance.CountUnitsByRole(UnitRole.Janitor) >= 3) title = "Emektar Ustalar Akademisi";
        else title = "Dengeli Devlet Lisesi";

        string verdict;
        if (finalScore >= 80) verdict = "Müfettiş ayakta alkışladı! Bakanlık Sıfır Atık Bayrağı okulun gönderinde!";
        else if (finalScore >= 60) verdict = "Denetim başarıyla geçildi. Birkaç pürüz dışında sistem örnek gösterildi.";
        else if (finalScore >= 45) verdict = "Koşullu geçer not. Gelecek dönem daha sıkı hazırlık şart.";
        else verdict = "Denetimden kaldınız. Rapor İlçe Milli Eğitim'e sunuldu.";

        report = new YearEndReportData
        {
            finalScore = finalScore,
            baseCleanlinessScore = cleanBase,
            budgetAndEfficiencyScore = effBase,
            cultureAndMoraleScore = cultureBase,
            trait1Bonus = t1,
            trait2Bonus = t2,
            schoolTitle = title,
            inspectorVerdict = verdict,
            passed = finalScore >= 60
        };
        return finalScore;
    }

    public void OnDayCompleted(int finishedDay)
    {
        if (YearCompleted) return;

        // Sızıntı & Kulis zamanlamaları
        if (finishedDay == 6 && !PrimaryTraitRumored)
        {
            PrimaryTraitRumored = true;
            var info = GetTraitInfo(PrimaryTrait);
            PrincipalDeskAndSocial.Instance?.AddSocialPost("İlçe Kulisi", info.rumorHint, -1, true, false);
        }

        if (finishedDay == 22 && !SecondaryTraitRumored)
        {
            SecondaryTraitRumored = true;
            var info = GetTraitInfo(SecondaryTrait);
            PrincipalDeskAndSocial.Instance?.AddSocialPost("İlçe Kulisi", info.rumorHint, -1, true, false);
        }

        if (finishedDay == 26 && !SecondaryTraitConfirmed)
        {
            SecondaryTraitConfirmed = true;
            var info = GetTraitInfo(SecondaryTrait);
            PrincipalDeskAndSocial.Instance?.AddSocialPost("İlçe Kulisi",
                $"Kesin Bilgi: 2. Müfettiş özelliği '{info.displayName}' olarak doğrulandı!", -1, true, false);
        }

        // Takvim dönüm noktalarını çöz
        for (int i = 0; i < Milestones.Count; i++)
        {
            var m = Milestones[i];
            if (m.resolved || m.day != finishedDay) continue;
            m.resolved = true;
            ResolveMilestone(m);
        }
    }

    void ResolveMilestone(ScheduledCalendarEvent m)
    {
        var core = SchoolCoreSystems.Instance;
        var desk = PrincipalDeskAndSocial.Instance;

        switch (m.day)
        {
            case 4: // İlçe Çevre Semineri
                if (CountGroundWasteOnFloor(0) <= 6 && CountFullBinsOnFloor(0) == 0)
                {
                    RecyclingBin.SchoolBudget += 160;
                    core?.ModifyAdminPower(10f);
                    core?.ModifyMorale(6f);
                    core?.ShowBanner("SEMİNER BAŞARILI! Konuklar pırıl pırıl zemin katı övdü (+160 TL, +10 İG).");
                    desk?.AddSocialPost("@okul_itiraf", "İlçe seminerinde bizim okul örnek gösterildi, müdür bey şov yaptı!", 0, false, false);
                }
                else
                {
                    core?.ModifyMorale(-8f);
                    core?.ModifyCampusTension(14f);
                    core?.ShowBanner("SEMİNER KRİZİ! Konuklar kirli zemin katı gördü (-8 Moral, +14 Gerilim).");
                    desk?.AddSocialPost("@okul_itiraf", "Konuklar kantin önünde taşan kutunun fotoğrafını çekti, rezil olduk!", 0, false, true);
                }
                break;

            case 8: // Temiz Sınıf Ligi Haftası
                int upperWaste = CountGroundWasteOnFloor(1) + CountGroundWasteOnFloor(2) + CountGroundWasteOnFloor(3);
                if (upperWaste <= 10)
                {
                    RecyclingBin.SchoolBudget += 120;
                    RecyclingBin.TotalRecyclingScore += 25;
                    core?.ModifyMorale(6f);
                    core?.ShowBanner("TEMİZ SINIF LİGİ ÖDÜLÜ! Üst katlar tertemiz (+120 TL, +25 P).");
                }
                else
                {
                    core?.ModifyCampusTension(10f);
                    desk?.AddSocialPost("@okul_itiraf", "Temiz Sınıf Ligi yalan oldu, 2. katta kağıt dağları var.", 2, false, true);
                }
                break;

            case 12: // Kış Kar Fırtınası
                desk?.AddSocialPost("@okul_itiraf", "Kar bastırdı kimse bahçeye çıkamıyor, koridorlar tıklım tıklım!", 0, false, false);
                core?.ShowBanner("KIŞ KAR FIRTINASI: Bahçe kapalı, koridor atık yoğunluğu arttı!");
                break;

            case 16: // 1. Dönem Karnesi & 1. Müfettiş Trait Kesinleşmesi
                PrimaryTraitConfirmed = true;
                int est = CalculateLiveEstimatedScore(out _);
                var pInfo = GetTraitInfo(PrimaryTrait);
                core?.ModifyAdminPower(12f);
                core?.ShowBanner($"1. DÖNEM KARNESİ: Tahmini Not ~{est}/100! 1. Müfettiş özelliği kesinleşti: {pInfo.displayName}");
                desk?.AddSocialPost("İlçe Kulisi",
                    $"1. Dönem Değerlendirmesi (~{est}/100). Müfettişin ana eğilimi netleşti: {pInfo.displayName}.", -1, true, false);
                break;

            case 20: // Basketbol Turnuvası
                if (CountFullBinsOnFloor(0) == 0)
                {
                    RecyclingBin.SchoolBudget += 180;
                    core?.ModifyMorale(8f);
                    core?.ShowBanner("TURNUVA HARİKA GEÇTİ! Kantin/bahçe kontrollüydü (+180 TL, +8 Moral).");
                }
                else
                {
                    core?.ModifyCampusTension(12f);
                    desk?.AddSocialPost("@okul_itiraf", "Turnuva bitti ama bahçe plastik şişe tarlasına döndü...", 0, false, true);
                }
                break;

            case 24: // TÜBİTAK & Proje Sergisi
                RecyclingBin.TotalRecyclingScore += 35;
                core?.ModifyAdminPower(8f);
                core?.ShowBanner("PROJE SERGİSİ TAMAMLANDI! Okul prestiji arttı (+35 P, +8 İG).");
                break;

            case 28: // Sınav Haftası
                if (SchoolRTSManager.Instance != null)
                    SchoolRTSManager.Instance.studentEcoAwareness = Mathf.Clamp(SchoolRTSManager.Instance.studentEcoAwareness + 4f, 0f, 100f);
                core?.ModifyMorale(-4f);
                desk?.AddSocialPost("@okul_itiraf", "Sınav haftası bitti ama koridorlarda fotokopi kağıtları uçuşuyor.", 3, false, false);
                break;

            case 32: // Yıl Sonu Müfettiş Finali!
                PrimaryTraitConfirmed = true;
                SecondaryTraitConfirmed = true;
                CalculateLiveEstimatedScore(out YearEndReportData finalRep);
                LastYearEndReport = finalRep;
                YearCompleted = true;
                SchoolRTSManager.Instance?.SetGameSpeed(0f);
                CloudOverlayPanels.Instance?.ShowYearEndReportModal(finalRep);
                break;
        }
    }
}

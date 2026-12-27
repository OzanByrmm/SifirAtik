using System.Collections.Generic;
using UnityEngine;

public enum JanitorTraitId
{
    MeticulousObsessive = 0, // Yanlış atık ayırmaz, ama yavaş yürür
    WorkshopKalfa = 1,       // Arızayı şak diye tamir eder, ama süpürmeyi sevmez
    CanteenFriend = 2,       // Öğrenci moralini artırır, ama biraz yavaş çalışır
    OldSchool = 3,           // Ucuza sağlam çalışır, ama aynı katta robot görünce verimi çöker
    SpeedyCareless = 4,      // Çok hızlı yürür, ama bazen kontaminasyon hatası yapar
    CheapSlacker = 5,        // Yarı maaşlı, ama seferberlik yokken kaytarır
    OvertimeLover = 6,       // Seferberlikte canavar gibi çalışır, ama maaşı biraz yüksek
    BurnedOut = 7            // Dinamik kazanılan negatif huy (yüksek gerilimde oluşur)
}

public enum TeacherTraitId
{
    StrictDisciplinarian = 0,
    LaxEasygoing = 1,
    ProjectObsessed = 2,
    EcoIdealist = 3
}

public enum StudentTraitType
{
    Standard = 0,
    EcoConscious = 1,
    Apathetic = 2,
    CanteenAddict = 3,
    SecretLitterer = 4
}

[System.Serializable]
public class JanitorTraitSpec
{
    public JanitorTraitId id;
    public string displayName;
    public string shortEffect;
    public float moveMult = 1f;
    public float workMult = 1f;
    public float repairMult = 1f;
    public int wageDelta = 0;
    public bool hatesRobots = false;
    public bool hatesSweeping = false;
    public float carelessContamChance = 0f;
    public float moraleAura = 0f;
}

[System.Serializable]
public class JanitorProfile
{
    public string fullName = "Ahmet Abi";
    public int level = 1;
    public float xp = 0f;
    public int daysWorked = 0;
    public int baseWage = 35;
    public JanitorTraitId primaryTrait = JanitorTraitId.MeticulousObsessive;
    public bool hasDynamicTrait = false;
    public JanitorTraitId dynamicTrait = JanitorTraitId.BurnedOut;

    public int GetEffectiveDailyWage()
    {
        var spec = SchoolTraitsAndStaff.GetTraitSpec(primaryTrait);
        int wage = baseWage + spec.wageDelta + (level - 1) * 4;
        if (hasDynamicTrait)
            wage += SchoolTraitsAndStaff.GetTraitSpec(dynamicTrait).wageDelta;

        float hubMult = (SchoolDataHub.Instance != null) ? SchoolDataHub.Instance.GetAggregateJanitorWageMultiplier() : 1f;
        return Mathf.Max(15, Mathf.RoundToInt(wage * hubMult));
    }

    public float GetMoveSpeedMultiplier(bool robotOnSameFloor)
    {
        float m = 1f + (level - 1) * 0.08f;
        var spec = SchoolTraitsAndStaff.GetTraitSpec(primaryTrait);
        m *= spec.moveMult;
        if (spec.hatesRobots && robotOnSameFloor) m *= 0.65f;

        if (hasDynamicTrait)
        {
            var dSpec = SchoolTraitsAndStaff.GetTraitSpec(dynamicTrait);
            m *= dSpec.moveMult;
            if (dSpec.hatesRobots && robotOnSameFloor) m *= 0.65f;
        }
        return Mathf.Max(0.45f, m);
    }

    public float GetWorkSpeedMultiplier(bool isSweeping, bool isRepairing, bool mobilizationActive)
    {
        float m = 1f + (level - 1) * 0.10f;
        var spec = SchoolTraitsAndStaff.GetTraitSpec(primaryTrait);
        m *= isRepairing ? spec.repairMult : spec.workMult;
        if (isSweeping && spec.hatesSweeping) m *= 0.68f;
        if (primaryTrait == JanitorTraitId.OvertimeLover && mobilizationActive) m *= 1.35f;
        if (primaryTrait == JanitorTraitId.CheapSlacker && !mobilizationActive) m *= 0.72f;

        if (hasDynamicTrait)
        {
            var dSpec = SchoolTraitsAndStaff.GetTraitSpec(dynamicTrait);
            m *= isRepairing ? dSpec.repairMult : dSpec.workMult;
            if (isSweeping && dSpec.hatesSweeping) m *= 0.68f;
        }
        return Mathf.Max(0.45f, m);
    }

    public int GetSeveranceCost()
    {
        if (daysWorked < 3) return 0;
        int sev = daysWorked * 12;
        if (SchoolProgressionTree.IsNodeUnlocked("H3")) sev *= 2;
        return sev;
    }

    public float GetMoraleLossOnFire()
    {
        if (daysWorked < 3) return 0f;
        float loss = Mathf.Min(12f, daysWorked * 1.5f);
        if (primaryTrait == JanitorTraitId.CanteenFriend) loss += 4f;
        return loss;
    }

    public void AddXp(float amount, Vector3 worldPos)
    {
        if (level >= 5) return;
        float xpMult = SchoolProgressionTree.IsNodeUnlocked("H1") ? 1.5f : 1f;
        xp += amount * xpMult;
        float needed = level * 100f;
        if (xp >= needed)
        {
            xp -= needed;
            level++;
            FloatingTextManager.Spawn(worldPos, $"{fullName} Sv.{level}!", new Color(0.99f, 0.94f, 0.72f), 2.0f);
        }
    }

    public string GetTraitsSummary()
    {
        var p = SchoolTraitsAndStaff.GetTraitSpec(primaryTrait);
        if (hasDynamicTrait)
        {
            var d = SchoolTraitsAndStaff.GetTraitSpec(dynamicTrait);
            return $"{p.displayName} • {d.displayName}";
        }
        return p.displayName;
    }
}

[System.Serializable]
public class JanitorCandidate
{
    public JanitorProfile profile;
    public int hireCost;
    public bool hired;
}

[System.Serializable]
public class FloorTeacherProfile
{
    public int floorIndex;
    public string teacherName;
    public string subject;
    public TeacherTraitId trait;
    public string traitLabel;
    public string effectSummary;
    public float wasteIntervalMult = 1f;
    public float awarenessDailyDelta = 0f;
    public float moraleDailyDelta = 0f;
    public float rdSpeedBonus = 0f;
}

public class SchoolTraitsAndStaff : MonoBehaviour
{
    public static SchoolTraitsAndStaff Instance { get; private set; }

    public List<JanitorCandidate> currentCandidates = new List<JanitorCandidate>();
    public FloorTeacherProfile[] floorTeachers = new FloorTeacherProfile[4];

    private int daysUntilCandidateRefresh = 3;

    private static readonly string[] JanitorNamePool = {
        "Ahmet Abi", "Kemal Usta", "Hüseyin Bey", "Fatma Abla", "Nuriye Hanım",
        "Mustafa Abi", "Sevim Teyze", "Erdal Usta", "Hasan Abi", "Zehra Hanım",
        "Metin Abi", "İsmail Usta", "Ayşe Abla", "Kadir Abi"
    };

    void Awake()
    {
        Instance = this;
        InitializeFloorTeachers();
        GenerateCandidatePool();
    }

    void InitializeFloorTeachers()
    {
        floorTeachers = new FloorTeacherProfile[]
        {
            new FloorTeacherProfile
            {
                floorIndex = 0,
                teacherName = "Serkan Hoca",
                subject = "Beden Eğitimi",
                trait = TeacherTraitId.LaxEasygoing,
                traitLabel = "Salla Pati / Sevilen",
                effectSummary = "Zemin kat: Öğrenci morali +1.5/gün, ama çöp biraz hızlı.",
                wasteIntervalMult = 0.90f,
                moraleDailyDelta = 1.5f
            },
            new FloorTeacherProfile
            {
                floorIndex = 1,
                teacherName = "Nermin Hoca",
                subject = "Matematik",
                trait = TeacherTraitId.StrictDisciplinarian,
                traitLabel = "Disiplin Delisi",
                effectSummary = "1. Kat: Çöp üretimi %24 düşer, ama moral -1.2/gün.",
                wasteIntervalMult = 1.32f,
                moraleDailyDelta = -1.2f
            },
            new FloorTeacherProfile
            {
                floorIndex = 2,
                teacherName = "Selin Hoca",
                subject = "Biyoloji",
                trait = TeacherTraitId.EcoIdealist,
                traitLabel = "Doğa İdealisti",
                effectSummary = "2. Kat: Çevre bilinci +1.8/gün, atık %10 daha az.",
                wasteIntervalMult = 1.11f,
                awarenessDailyDelta = 1.8f
            },
            new FloorTeacherProfile
            {
                floorIndex = 3,
                teacherName = "Murat Hoca",
                subject = "Robotik & Bilişim",
                trait = TeacherTraitId.ProjectObsessed,
                traitLabel = "Proje Hastası",
                effectSummary = "3. Kat: Ar-Ge & Atölye hızı +%18, ama kağıt çöpü biraz hızlı.",
                wasteIntervalMult = 0.84f,
                rdSpeedBonus = 0.18f
            }
        };
    }

    public static JanitorTraitSpec GetTraitSpec(JanitorTraitId id)
    {
        switch (id)
        {
            case JanitorTraitId.MeticulousObsessive:
                return new JanitorTraitSpec
                {
                    id = id, displayName = "Titiz Obsesif",
                    shortEffect = "Asla yanlış ayrıştırmaz • Yürüme -%22",
                    moveMult = 0.78f, workMult = 1.15f, repairMult = 1.0f, wageDelta = 5
                };
            case JanitorTraitId.WorkshopKalfa:
                return new JanitorTraitSpec
                {
                    id = id, displayName = "Atölye Kalfası",
                    shortEffect = "Tamir +%85 • Süpürmeyi sevmez (-%32)",
                    moveMult = 1.0f, workMult = 0.92f, repairMult = 1.85f, wageDelta = 8, hatesSweeping = true
                };
            case JanitorTraitId.CanteenFriend:
                return new JanitorTraitSpec
                {
                    id = id, displayName = "Kantin Dostu",
                    shortEffect = "Günlük +1.5 Moral • Biraz yavaş (-%12)",
                    moveMult = 0.92f, workMult = 0.88f, repairMult = 0.9f, wageDelta = 0, moraleAura = 1.5f
                };
            case JanitorTraitId.OldSchool:
                return new JanitorTraitSpec
                {
                    id = id, displayName = "Eski Kafa",
                    shortEffect = "Maaş -5 TL • Robotla aynı katta -%35",
                    moveMult = 1.05f, workMult = 1.10f, repairMult = 1.05f, wageDelta = -5, hatesRobots = true
                };
            case JanitorTraitId.SpeedyCareless:
                return new JanitorTraitSpec
                {
                    id = id, displayName = "Hızlı ama Dalgın",
                    shortEffect = "Yürüme +%28 • %10 kirli atık riski",
                    moveMult = 1.28f, workMult = 1.12f, repairMult = 0.9f, wageDelta = 0, carelessContamChance = 0.10f
                };
            case JanitorTraitId.CheapSlacker:
                return new JanitorTraitSpec
                {
                    id = id, displayName = "Ucuz / Kaytarıcı",
                    shortEffect = "Maaş -14 TL • Anonssuz %28 yavaş",
                    moveMult = 0.88f, workMult = 0.95f, repairMult = 0.85f, wageDelta = -14
                };
            case JanitorTraitId.OvertimeLover:
                return new JanitorTraitSpec
                {
                    id = id, displayName = "Seferberlik Kurdu",
                    shortEffect = "Seferberlikte +%35 • Maaş +6 TL",
                    moveMult = 1.02f, workMult = 1.0f, repairMult = 1.0f, wageDelta = 6
                };
            default:
                return new JanitorTraitSpec
                {
                    id = id, displayName = "Tükenmiş",
                    shortEffect = "Yüksek gerilim sonucu (-%20 hız)",
                    moveMult = 0.82f, workMult = 0.80f, repairMult = 0.85f, wageDelta = 0
                };
        }
    }

    public JanitorProfile CreateStarterJanitorProfile(int starterIndex)
    {
        if (starterIndex == 0)
        {
            return new JanitorProfile
            {
                fullName = "Ahmet Abi",
                level = 1,
                daysWorked = 2,
                baseWage = 35,
                primaryTrait = JanitorTraitId.MeticulousObsessive
            };
        }

        return new JanitorProfile
        {
            fullName = "Kemal Usta",
            level = 1,
            daysWorked = 1,
            baseWage = 35,
            primaryTrait = JanitorTraitId.OldSchool
        };
    }

    public void GenerateCandidatePool()
    {
        currentCandidates.Clear();
        List<int> usedNames = new List<int>();
        for (int i = 0; i < 3; i++)
        {
            int nIdx;
            int guard = 0;
            do { nIdx = Random.Range(0, JanitorNamePool.Length); guard++; }
            while (usedNames.Contains(nIdx) && guard < 20);
            usedNames.Add(nIdx);

            JanitorTraitId trait = (JanitorTraitId)Random.Range(0, 7);
            var spec = GetTraitSpec(trait);
            int hireCost = Mathf.Clamp(75 + spec.wageDelta * 2 + Random.Range(-10, 16), 50, 120);
            if (SchoolProgressionTree.IsNodeUnlocked("H1"))
                hireCost = Mathf.RoundToInt(hireCost * 0.8f);

            currentCandidates.Add(new JanitorCandidate
            {
                profile = new JanitorProfile
                {
                    fullName = JanitorNamePool[nIdx],
                    level = 1,
                    daysWorked = 0,
                    baseWage = 35,
                    primaryTrait = trait
                },
                hireCost = hireCost,
                hired = false
            });
        }
        daysUntilCandidateRefresh = 3;
    }

    public bool TryRefreshCandidatesForFee(int fee = 20)
    {
        if (RecyclingBin.SchoolBudget < fee) return false;
        RecyclingBin.SchoolBudget -= fee;
        GenerateCandidatePool();
        SchoolCoreSystems.Instance?.ShowBanner("Yeni hademe başvuruları (3 CV) masana ulaştı!");
        return true;
    }

    public bool TryHireCandidate(int index)
    {
        if (SchoolProgressionTree.IsNodeUnlocked("R4"))
        {
            SchoolCoreSystems.Instance?.ShowBanner("'İnsansız Koridorlar' aktif: yeni hademe işe alımı kapalı!");
            return false;
        }
        if (index < 0 || index >= currentCandidates.Count) return false;
        JanitorCandidate cand = currentCandidates[index];
        if (cand == null || cand.hired) return false;
        if (SchoolCoreSystems.Instance == null) return false;
        if (RecyclingBin.SchoolBudget < cand.hireCost) return false;

        SelectableUnit spawned = SchoolCoreSystems.Instance.SpawnUnitAndReturn(UnitRole.Janitor, cand.hireCost);
        if (spawned == null) return false;

        spawned.janitorProfile = cand.profile;
        cand.hired = true;
        SchoolCoreSystems.Instance.ShowBanner($"{cand.profile.fullName} ({GetTraitSpec(cand.profile.primaryTrait).displayName}) işe başladı!");
        return true;
    }

    public bool DismissSpecificJanitor(SelectableUnit unit)
    {
        if (unit == null || unit.unitRole != UnitRole.Janitor) return false;

        int severance = 0;
        float moraleLoss = 0f;
        string name = "Hademe";
        bool wasVeteran = false;

        if (unit.janitorProfile != null)
        {
            name = unit.janitorProfile.fullName;
            severance = unit.janitorProfile.GetSeveranceCost();
            moraleLoss = unit.janitorProfile.GetMoraleLossOnFire();
            wasVeteran = unit.janitorProfile.daysWorked >= 3;
        }

        if (severance > 0)
            RecyclingBin.SchoolBudget -= severance;
        if (moraleLoss > 0f)
            SchoolCoreSystems.Instance?.ModifyMorale(-moraleLoss);

        unit.DropCarriedWasteOnGround();
        Destroy(unit.gameObject);

        string msg = wasVeteran
            ? $"{name} işten çıkarıldı! (Tazminat: -{severance} TL, Moral: -{moraleLoss:F0})"
            : $"{name} deneme süresinde ayrıldı (Tazminat yok).";
        SchoolCoreSystems.Instance?.ShowBanner(msg);

        if (wasVeteran)
        {
            PrincipalDeskAndSocial.Instance?.AddSocialPost("@okul_itiraf",
                $"Emektar {name}'yı okuldan göndermişler, herkes üzgün...", -1, false, true);
        }
        return true;
    }

    public float GetTeacherWasteMultiplierForFloor(int floorIdx)
    {
        if (floorTeachers == null || floorIdx < 0 || floorIdx >= floorTeachers.Length) return 1f;
        return floorTeachers[floorIdx].wasteIntervalMult;
    }

    public float GetTeacherRdSpeedMultiplier()
    {
        float bonus = 0f;
        if (floorTeachers != null)
        {
            for (int i = 0; i < floorTeachers.Length; i++)
                bonus += floorTeachers[i].rdSpeedBonus;
        }
        return 1f + bonus;
    }

    public void OnDayCompleted()
    {
        float tension = (SchoolDataHub.Instance != null) ? SchoolDataHub.Instance.State.campusTension : 10f;

        // Hademe kıdem & aura & tükenmişlik kontrolü
        for (int i = 0; i < SelectableUnit.AllUnits.Count; i++)
        {
            SelectableUnit u = SelectableUnit.AllUnits[i];
            if (u == null || u.unitRole != UnitRole.Janitor || u.janitorProfile == null) continue;

            u.janitorProfile.daysWorked++;
            var spec = GetTraitSpec(u.janitorProfile.primaryTrait);
            if (spec.moraleAura > 0f)
                SchoolCoreSystems.Instance?.ModifyMorale(spec.moraleAura);

            if (tension >= 75f && !u.janitorProfile.hasDynamicTrait && Random.value < 0.25f)
            {
                u.janitorProfile.hasDynamicTrait = true;
                u.janitorProfile.dynamicTrait = JanitorTraitId.BurnedOut;
                SchoolCoreSystems.Instance?.ShowBanner($"{u.janitorProfile.fullName} aşırı gerilimden 'Tükenmiş' huyu kazandı!");
            }
            else if (tension <= 35f && u.janitorProfile.hasDynamicTrait && u.janitorProfile.dynamicTrait == JanitorTraitId.BurnedOut)
            {
                u.janitorProfile.hasDynamicTrait = false;
                SchoolCoreSystems.Instance?.ShowBanner($"{u.janitorProfile.fullName} dinlenip toparlandı (Tükenmiş silindi).");
            }
        }

        // Öğretmenlerin günlük pasif etkileri
        if (floorTeachers != null)
        {
            for (int i = 0; i < floorTeachers.Length; i++)
            {
                var ft = floorTeachers[i];
                if (ft.moraleDailyDelta != 0f)
                    SchoolCoreSystems.Instance?.ModifyMorale(ft.moraleDailyDelta);
                if (ft.awarenessDailyDelta != 0f && SchoolRTSManager.Instance != null)
                    SchoolRTSManager.Instance.studentEcoAwareness = Mathf.Clamp(SchoolRTSManager.Instance.studentEcoAwareness + ft.awarenessDailyDelta, 0f, 100f);
            }
        }

        // Dinamik öğrenci trait evrimi (her gün 2-4 öğrenci bulunduğu katın temizliğine göre değişir!)
        int evolved = 0;
        for (int tries = 0; tries < 10 && evolved < 3 && StudentNPC.AllStudents.Count > 0; tries++)
        {
            StudentNPC st = StudentNPC.AllStudents[Random.Range(0, StudentNPC.AllStudents.Count)];
            if (st == null) continue;

            float floorY = st.currentFloorIndex * 5.5f;
            int floorWaste = 0;
            for (int j = 0; j < WasteItem.AllItems.Count; j++)
            {
                var w = WasteItem.AllItems[j];
                if (w != null && !w.isPickedUp && Mathf.Abs(w.transform.position.y - floorY) <= 2.6f)
                    floorWaste++;
            }

            if (floorWaste >= 12 && st.studentTrait != StudentTraitType.Apathetic)
            {
                st.SetStudentTrait(StudentTraitType.Apathetic);
                evolved++;
            }
            else if (floorWaste <= 2 && st.studentTrait == StudentTraitType.Standard)
            {
                st.SetStudentTrait(StudentTraitType.EcoConscious);
                evolved++;
            }
        }

        daysUntilCandidateRefresh--;
        if (daysUntilCandidateRefresh <= 0)
            GenerateCandidatePool();
    }
}

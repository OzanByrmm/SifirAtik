using System.Collections.Generic;
using UnityEngine;

public enum CanteenPolicyLevel
{
    FreeCheap = 0,
    Balanced = 1,
    EcoStrict = 2
}

public enum DisciplineLevel
{
    Lax = 0,
    Balanced = 1,
    Strict = 2
}

public enum BellRhythmLevel
{
    ShortBreaks = 0,
    Standard = 1,
    ExtendedBreaks = 2
}

public enum BudgetAllocationProfile
{
    Balanced = 0,
    StaffFocused = 1,
    RoboticsFocused = 2,
    CultureFocused = 3
}

[CreateAssetMenu(fileName = "NewDifficultyPreset", menuName = "Sifir Atik/Difficulty Preset")]
public class DifficultyPresetSO : ScriptableObject
{
    public string presetId;
    public string displayName;
    [TextArea(2, 4)]
    public string description;

    [Header("Başlangıç Değerleri")]
    public int startingBudget = 300;
    public int startingAdminPower = 25;
    [Range(0f, 100f)] public float startingMorale = 78f;
    [Range(0f, 100f)] public float startingAcademic = 84f;
    [Range(0f, 100f)] public float startingAwareness = 50f;

    [Header("Başlangıç Okul Ruhları (Buff / Debuff)")]
    public StatusEffectSO[] startingStatusEffects;
}

[System.Serializable]
public class SavedPlacedObjectData
{
    public int buildType; // 0..3: Kutu, 4: Su Sebili, 5: Eko-Otomat
    public Vector3 position;
    public float rotY;
    public int currentCount;
    public bool isContaminated;
    public bool hasSmartSensor;
}

[System.Serializable]
public class SavedWorkshopData
{
    public int workshopType;
    public bool isUnlocked;
    public int stationLevel;
    public bool isBroken;
}

[System.Serializable]
public class SavedUnitData
{
    public int role;
    public Vector3 position;
    public int assignedFloor;
    public bool isAutonomous;
    public bool hasProfile;
    public JanitorProfile janitorProfile;
}

[System.Serializable]
public class SavedBotData
{
    public int assignedFloor;
    public float battery;
}

[System.Serializable]
public class SchoolRuntimeState
{
    public int schoolYearDay = 1;
    public int totalYearDays = 32;
    public float adminPower = 25f;
    public float campusTension = 10f;

    public CanteenPolicyLevel canteenPolicy = CanteenPolicyLevel.Balanced;
    public DisciplineLevel disciplineLevel = DisciplineLevel.Balanced;
    public BellRhythmLevel bellRhythm = BellRhythmLevel.Standard;
    public BudgetAllocationProfile budgetProfile = BudgetAllocationProfile.Balanced;

    public string activeDifficultyId = "normal";

    public List<string> activeStatusEffectIds = new List<string>();
    public List<string> unlockedNodeIds = new List<string>();
    public List<string> researchedPartIds = new List<string>();
    public List<string> revealedInspectorTraitIds = new List<string>();

    public int savedBudget = 300;
    public int savedScore = 0;
    public float savedMorale = 78f;
    public float savedAcademic = 84f;
    public float savedAwareness = 50f;

    // Müfettiş durumu
    public int inspectorPrimaryTrait = 0;
    public int inspectorSecondaryTrait = 1;
    public bool inspectorPrimaryRumored = false;
    public bool inspectorPrimaryConfirmed = false;
    public bool inspectorSecondaryRumored = false;
    public bool inspectorSecondaryConfirmed = false;

    // Altyapı & politika bayrakları
    public bool greenCanteenUnlocked = false;
    public bool greenCanteenActive = false;
    public bool portionPlanningActive = false;
    public bool wasteChuteInstalled = false;
    public bool upgradedBinCapacity = false;
    public int freeProducedBins = 0;
    public int smartSensorStock = 1;

    // Gerçek dünya kayıt verisi (kutular, atölyeler, depo, isimli kadro, botlar, takvim)
    public List<SavedPlacedObjectData> placedObjects = new List<SavedPlacedObjectData>();
    public List<SavedWorkshopData> workshops = new List<SavedWorkshopData>();
    public int[] depotCleanStock = new int[4];
    public int[] depotContaminatedByType = new int[4];
    public List<SavedUnitData> units = new List<SavedUnitData>();
    public List<SavedBotData> bots = new List<SavedBotData>();
    public List<int> resolvedMilestoneDays = new List<int>();
    public int consecutiveNegativeBudgetDays = 0;
}

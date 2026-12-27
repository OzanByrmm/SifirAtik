using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// ============================================================================
// 1. ATIK AYRIŞTIRMA DEPOSU
// ============================================================================
public class WasteStorageDepot : MonoBehaviour
{
    public static WasteStorageDepot Instance { get; private set; }

    public int[] cleanStockKg = new int[4];
    public int[] contaminatedByType = new int[4];
    public int contaminatedStockKg = 0;

    void Awake()
    {
        Instance = this;
    }

    public static int GetRawSaleRatePerKg()
    {
        return SchoolSkillTree.IsUnlocked(SkillId.IndustrialContract) ? 16 : 10;
    }

    public int GetStock(WasteType type)
    {
        return cleanStockKg[(int)type];
    }

    public int TotalCleanStock => cleanStockKg[0] + cleanStockKg[1] + cleanStockKg[2] + cleanStockKg[3];

    public bool TryConsumeCleanStock(WasteType type, int amount)
    {
        int idx = (int)type;
        if (cleanStockKg[idx] < amount) return false;
        cleanStockKg[idx] -= amount;
        return true;
    }

    public void DeliverSack(WasteType type, int amountKg, bool isContaminated)
    {
        if (amountKg <= 0) return;

        if (isContaminated)
        {
            contaminatedByType[(int)type] += amountKg;
            contaminatedStockKg += amountKg;
            RecyclingBin.TotalRecyclingScore = Mathf.Max(0, RecyclingBin.TotalRecyclingScore - 5);
        }
        else
        {
            cleanStockKg[(int)type] += amountKg;
            RecyclingBin.TotalRecyclingScore += amountKg * 5;
        }
    }

    public void SellAllRawMaterialsToMunicipality()
    {
        int totalKg = TotalCleanStock;
        if (totalKg <= 0) return;

        int rate = GetRawSaleRatePerKg();
        float saleMult = 1f;
        if (SchoolDataHub.Instance != null && SchoolDataHub.Instance.State.budgetProfile == BudgetAllocationProfile.CultureFocused)
            saleMult *= 0.88f;
        if (SchoolProgressionTree.IsNodeUnlocked("E4"))
            saleMult *= 0.65f; // Ulusal Yeşil Bayrak: Ticari ham satış -%35
        int earned = Mathf.RoundToInt(totalKg * rate * saleMult);
        for (int i = 0; i < 4; i++) cleanStockKg[i] = 0;

        RecyclingBin.SchoolBudget += earned;
        RecyclingBin.TotalRecyclingScore += totalKg * 2;
        SchoolAudioAndJuice.Instance?.PlayCashRegister();
        FloatingTextManager.Spawn(transform.position, $"+{earned} TL (Ham Satış)", new Color(0.80f, 0.96f, 0.84f));
    }

    public void DisposeContaminatedWasteByFee()
    {
        if (contaminatedStockKg <= 0) return;
        int fee = Mathf.Min(RecyclingBin.SchoolBudget, contaminatedStockKg * 6);
        RecyclingBin.SchoolBudget -= fee;
        for (int i = 0; i < 4; i++) contaminatedByType[i] = 0;
        contaminatedStockKg = 0;
    }

    public void PurifyContaminatedBatchByWorker()
    {
        if (contaminatedStockKg <= 0) return;

        int remaining = Mathf.Min(5, contaminatedStockKg);
        int recoveredTotal = 0;

        for (int i = 0; i < 4 && remaining > 0; i++)
        {
            if (contaminatedByType[i] <= 0) continue;
            int take = Mathf.Min(remaining, contaminatedByType[i]);
            contaminatedByType[i] -= take;
            cleanStockKg[i] += take;
            contaminatedStockKg -= take;
            remaining -= take;
            recoveredTotal += take;
        }

        // Eğer eski/harici bir kaynaktan contaminatedStockKg şiştiyse tip uydurmadan temizle
        if (recoveredTotal == 0 && contaminatedStockKg > 0)
        {
            int fallback = Mathf.Min(5, contaminatedStockKg);
            contaminatedStockKg -= fallback;
        }

        RecyclingBin.TotalRecyclingScore += 10;
    }

    void OnGUI()
    {
        if (Camera.main == null || GameStateManager.IsAnyFullscreenModalOpen) return;
        Renderer rend = GetComponentInChildren<Renderer>();
        if (rend != null && !rend.enabled) return;

        Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 2.1f);
        if (screenPos.z > 0)
        {
            float guiY = Screen.height - screenPos.y;
            string label = contaminatedStockKg > 0
                ? $"Atık Deposu ({TotalCleanStock} Kg | Kirli: {contaminatedStockKg} Kg!)"
                : $"Atık Deposu ({TotalCleanStock} Kg Stok)";
            float w = contaminatedStockKg > 0 ? 235f : 175f;
            Rect r = new Rect(screenPos.x - w * 0.5f, guiY - 12f, w, 22f);
            Color bg = contaminatedStockKg > 0 ? new Color(1f, 0.86f, 0.84f) : BinPlacementManager.CloudWhite;
            BinPlacementManager.DrawCleanPanel(r, bg);
            GUI.Label(r, label, BinPlacementManager.GetSmallCenterStyle());
        }
    }
}

// ============================================================================
// 2. KAT ATIK ŞUTU
// ============================================================================
public class WasteChute : MonoBehaviour
{
    public static List<WasteChute> AllChutes = new List<WasteChute>();
    public int floorIndex = 1;

    void OnEnable()
    {
        if (!AllChutes.Contains(this))
            AllChutes.Add(this);
    }

    void OnDisable()
    {
        AllChutes.Remove(this);
    }

    public static WasteChute FindChuteOnFloor(Vector3 unitPos)
    {
        foreach (WasteChute c in AllChutes)
        {
            if (c == null) continue;
            if (Mathf.Abs(c.transform.position.y - unitPos.y) <= 2.5f)
                return c;
        }
        return null;
    }

    public void DropSackIntoChute(WasteType type, int amountKg, bool isContaminated)
    {
        if (WasteStorageDepot.Instance != null)
        {
            WasteStorageDepot.Instance.DeliverSack(type, amountKg, isContaminated);
        }
    }

    void OnGUI()
    {
        if (Camera.main == null || GameStateManager.IsAnyFullscreenModalOpen) return;
        Renderer rend = GetComponentInChildren<Renderer>();
        if (rend != null && !rend.enabled) return;

        Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.6f);
        if (screenPos.z > 0)
        {
            float guiY = Screen.height - screenPos.y;
            Rect r = new Rect(screenPos.x - 52f, guiY - 11f, 104f, 20f);
            BinPlacementManager.DrawCleanPanel(r, BinPlacementManager.CloudWhite);
            GUI.Label(r, "Atık Şutu ▼", BinPlacementManager.GetSmallCenterStyle());
        }
    }
}

// ============================================================================
// 3. MESLEK LİSESİ ÜRETİM ATÖLYELERİ (SEVİYE 1 -> SEVİYE 2 -> SEVİYE 3 YATIRIMLI)
// ============================================================================
public enum WorkshopType
{
    Plastic3DLab = 0,
    CompostGreenhouse = 1,
    RoboticsSensorLab = 2
}

public class WorkshopStation : MonoBehaviour
{
    public static List<WorkshopStation> AllWorkshops = new List<WorkshopStation>();

    public WorkshopType workshopType;
    public string title = "Atölye";
    public int buildCost = 120;
    public bool isUnlocked = false;
    [Range(0, 3)]
    public int stationLevel = 0; // 0: Kurulmadı, 1: Temel Atölye, 2: Gelişmiş Lab, 3: İleri Endüstriyel/Ar-Ge Merkezi
    public bool isBroken = false;

    public float cycleDuration = 16f;
    public float currentProgress = 0f;

    [HideInInspector]
    public SelectableUnit assignedOperator = null;

    void OnEnable()
    {
        if (!AllWorkshops.Contains(this))
            AllWorkshops.Add(this);
    }

    void OnDisable()
    {
        AllWorkshops.Remove(this);
    }

    public int GetNextUpgradeCost()
    {
        if (!isUnlocked || stationLevel == 0) return buildCost;
        if (stationLevel == 1) return buildCost + 70;  // Sv.2 Yatırımı
        if (stationLevel == 2) return buildCost + 150; // Sv.3 Yatırımı
        return 0;
    }

    public bool TryUpgradeLevel()
    {
        if (!isUnlocked || stationLevel >= 3) return false;
        int upgCost = GetNextUpgradeCost();
        if (RecyclingBin.SchoolBudget < upgCost) return false;

        RecyclingBin.SchoolBudget -= upgCost;
        stationLevel++;
        // Atölye büyüdükçe fiziksel modeli de biraz yükselir
        transform.localScale = new Vector3(3.4f + (stationLevel - 1) * 0.35f, 1.7f + (stationLevel - 1) * 0.45f, 2.2f);
        FloatingTextManager.Spawn(transform.position, $"{title} Sv.{stationLevel}!", new Color(0.80f, 0.94f, 1f), 1.8f);
        if (SchoolCoreSystems.Instance != null)
        {
            SchoolCoreSystems.Instance.ShowBanner($"{title} Seviye {stationLevel} düzeyine yükseltildi! Yeni Ar-Ge kademeleri açılabilir.");
        }
        return true;
    }

    public static int GetMaxAnyWorkshopLevel()
    {
        int maxL = 0;
        foreach (var w in AllWorkshops)
        {
            if (w != null && w.isUnlocked && w.stationLevel > maxL)
                maxL = w.stationLevel;
        }
        return maxL;
    }

    public bool HasRequiredInputs()
    {
        if (WasteStorageDepot.Instance == null) return false;

        switch (workshopType)
        {
            case WorkshopType.Plastic3DLab:
                return WasteStorageDepot.Instance.GetStock(WasteType.Plastic) >= 5;
            case WorkshopType.CompostGreenhouse:
                return WasteStorageDepot.Instance.GetStock(WasteType.Organic) >= 5;
            case WorkshopType.RoboticsSensorLab:
                return WasteStorageDepot.Instance.GetStock(WasteType.Plastic) >= 3
                    && WasteStorageDepot.Instance.GetStock(WasteType.Glass) >= 2;
            default:
                return false;
        }
    }

    void ConsumeInputs()
    {
        if (WasteStorageDepot.Instance == null) return;

        switch (workshopType)
        {
            case WorkshopType.Plastic3DLab:
                WasteStorageDepot.Instance.TryConsumeCleanStock(WasteType.Plastic, 5);
                break;
            case WorkshopType.CompostGreenhouse:
                WasteStorageDepot.Instance.TryConsumeCleanStock(WasteType.Organic, 5);
                break;
            case WorkshopType.RoboticsSensorLab:
                WasteStorageDepot.Instance.TryConsumeCleanStock(WasteType.Plastic, 3);
                WasteStorageDepot.Instance.TryConsumeCleanStock(WasteType.Glass, 2);
                break;
        }
    }

    void Update()
    {
        if (!isUnlocked || isBroken) return;
        if (!HasRequiredInputs())
        {
            currentProgress = 0f;
            return;
        }

        // Atölye seviyesi yükseldikçe üretim hızlanır (Sv1: 1.0x, Sv2: 1.4x, Sv3: 1.9x)
        float levelSpeed = 1.0f + Mathf.Max(0, stationLevel - 1) * 0.42f;

        // Sanayi Okulu Doktrini Finali açıksa tüm fabrikasyon hatları 1.7x daha hızlı çalışır!
        if (SchoolSkillTree.IsUnlocked(SkillId.FactoryMassLine))
            levelSpeed *= 1.7f;

        float opMult = 1.0f;
        if (assignedOperator != null)
        {
            float dist = Vector3.Distance(assignedOperator.transform.position, transform.position);
            if (dist <= 3.8f)
            {
                opMult = (assignedOperator.unitRole == UnitRole.TechClubStudent) ? 2.8f : 1.8f;
            }
        }

        float eventMult = (SchoolCoreSystems.Instance != null)
            ? SchoolCoreSystems.Instance.GetWorkshopSpeedEventMultiplier()
            : 1.0f;

        currentProgress += Time.deltaTime * levelSpeed * opMult * eventMult;

        if (currentProgress >= cycleDuration)
        {
            currentProgress = 0f;
            CompleteProductionCycle();
        }
    }

    void CompleteProductionCycle()
    {
        if (!HasRequiredInputs()) return;

        // Kontaminasyon Riski: Optik Göz (Tier 2 Teknoloji) %70 azaltır, Sürü Otomasyonu (Tier 4) %100 sıfırlar
        if (!SchoolSkillTree.IsUnlocked(SkillId.SwarmAutomation)
            && WasteStorageDepot.Instance != null && WasteStorageDepot.Instance.contaminatedStockKg > 0)
        {
            float breakChance = SchoolSkillTree.IsUnlocked(SkillId.PneumaticOpticSort) ? 0.10f : 0.35f;
            if (Random.value < breakChance)
            {
                WasteStorageDepot.Instance.contaminatedStockKg = Mathf.Max(0, WasteStorageDepot.Instance.contaminatedStockKg - 2);
                isBroken = true;
                SchoolAudioAndJuice.Instance?.PlayAlertTone();
                FloatingTextManager.Spawn(transform.position, "ARIZA! (Kirli Atık)", new Color(1f, 0.76f, 0.76f), 2.0f);
                return;
            }
        }

        ConsumeInputs();

        if (SchoolCoreSystems.Instance == null) return;

        float contractMult = SchoolSkillTree.IsUnlocked(SkillId.IndustrialContract) ? 1.6f : 1.0f;
        float levelValueMult = 1.0f + Mathf.Max(0, stationLevel - 1) * 0.25f;

        switch (workshopType)
        {
            case WorkshopType.Plastic3DLab:
                if (SchoolCoreSystems.Instance.freeProducedBins < 5 && !SchoolSkillTree.IsUnlocked(SkillId.IndustrialContract))
                {
                    SchoolCoreSystems.Instance.freeProducedBins++;
                    RecyclingBin.TotalRecyclingScore += 20;
                    FloatingTextManager.Spawn(transform.position, "+1 Ücretsiz Kutu • +20 P", new Color(0.98f, 0.92f, 0.72f));
                }
                else
                {
                    // Sanayi doktrininde veya kutu stoku doluyken direkt yüksek ticari plastik ürün geliri yazar!
                    if (SchoolCoreSystems.Instance.freeProducedBins < 3)
                        SchoolCoreSystems.Instance.freeProducedBins++;
                    int gain = Mathf.RoundToInt(90 * contractMult * levelValueMult);
                    RecyclingBin.SchoolBudget += gain;
                    RecyclingBin.TotalRecyclingScore += 22;
                    FloatingTextManager.Spawn(transform.position, $"+{gain} TL Plastik Ürün", new Color(0.80f, 0.96f, 0.84f));
                }
                break;

            case WorkshopType.CompostGreenhouse:
                int compostGain = Mathf.RoundToInt(110 * contractMult * levelValueMult);
                RecyclingBin.SchoolBudget += compostGain;
                RecyclingBin.TotalRecyclingScore += 25;
                SchoolCoreSystems.Instance.ModifyMorale(2f);
                FloatingTextManager.Spawn(transform.position, $"+{compostGain} TL Gübre • +25 P", new Color(0.78f, 0.96f, 0.82f));
                break;

            case WorkshopType.RoboticsSensorLab:
                bool craftedPart = SchoolProgressionTree.Instance != null
                    && SchoolProgressionTree.Instance.TryFabricateNextRobotPart(stationLevel, transform.position);
                SchoolCoreSystems.Instance.smartSensorStock++;
                int techBonus = (stationLevel >= 2) ? 35 : 0;
                if (techBonus > 0) RecyclingBin.SchoolBudget += techBonus;
                RecyclingBin.TotalRecyclingScore += 30;
                if (!craftedPart)
                    FloatingTextManager.Spawn(transform.position, "+1 Sensör • +30 P", new Color(0.80f, 0.92f, 1f));
                break;
        }

        // Hibrit Köprü X2 ('Yeşil Ticaret Kooperatifi'): Her atölye döngüsü bilinç & moral kazandırır!
        if (SchoolProgressionTree.IsNodeUnlocked("X2"))
        {
            if (SchoolRTSManager.Instance != null)
                SchoolRTSManager.Instance.studentEcoAwareness = Mathf.Clamp(SchoolRTSManager.Instance.studentEcoAwareness + 1.5f, 0f, 100f);
            SchoolCoreSystems.Instance.ModifyMorale(1f);
        }
    }

    public void RepairStation()
    {
        isBroken = false;
        currentProgress = 0f;
        RecyclingBin.TotalRecyclingScore += 10;
    }

    void OnGUI()
    {
        if (!isUnlocked || Camera.main == null || GameStateManager.IsAnyFullscreenModalOpen) return;
        Renderer rend = GetComponentInChildren<Renderer>();
        if (rend != null && !rend.enabled) return;

        Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * (1.9f + stationLevel * 0.25f));
        if (screenPos.z > 0)
        {
            float guiY = Screen.height - screenPos.y;
            string status;
            Color bg = BinPlacementManager.CloudWhite;

            if (isBroken)
            {
                status = $"{title} (Sv.{stationLevel}) • ARIZALI!";
                bg = new Color(1f, 0.78f, 0.76f);
            }
            else if (!HasRequiredInputs())
            {
                status = $"{title} (Sv.{stationLevel}) • Stok Bekliyor";
            }
            else
            {
                int pct = Mathf.Clamp(Mathf.RoundToInt((currentProgress / cycleDuration) * 100f), 0, 100);
                string opTag = (assignedOperator != null) ? " ⚡" : "";
                status = $"{title} (Sv.{stationLevel}){opTag} • %{pct}";
                bg = new Color(0.88f, 0.96f, 0.90f);
            }

            Rect r = new Rect(screenPos.x - 110f, guiY - 12f, 220f, 22f);
            BinPlacementManager.DrawCleanPanel(r, bg);
            GUI.Label(r, status, BinPlacementManager.GetSmallCenterStyle());
        }
    }
}

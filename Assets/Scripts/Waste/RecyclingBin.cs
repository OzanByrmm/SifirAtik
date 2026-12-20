using System.Collections.Generic;
using UnityEngine;

public class RecyclingBin : MonoBehaviour
{
    public static List<RecyclingBin> AllBins = new List<RecyclingBin>();
    public static int TotalRecyclingScore = 0;
    public static int SchoolBudget = 300; // Başlangıç Okul Bütçesi (TL)

    public static RecyclingBin SelectedBinForInspection = null;

    [Header("Kutu Ayarları")]
    public bool isGeneralDumpster = false;
    public WasteType acceptedType = WasteType.Plastic;
    public int maxCapacity = 5;
    public int currentCount = 0;

    [Header("İleri Mekanikler: Kontaminasyon & Akıllı Sensör")]
    [Tooltip("Yanlış türde atık karıştıysa true olur; depoya kirli çuval olarak gider")]
    public bool isContaminated = false;
    [Tooltip("Robot Atölyesinde üretilen Akıllı Doluluk Sensörü takılı mı?")]
    public bool hasSmartSensor = false;

    [HideInInspector]
    public float lastReportedPercentage = 0f;
    [HideInInspector]
    public bool isReportedFull = false;

    [HideInInspector]
    public SelectableUnit emptyingWorker = null;

    // Altyapı ağacından Büyük Kapasiteli Kutular açıldıysa kapasite +4 artar (5 -> 9)
    public int EffectiveMaxCapacity
    {
        get
        {
            int bonus = (SchoolCoreSystems.Instance != null && SchoolCoreSystems.Instance.upgradedBinCapacity) ? 4 : 0;
            if (SchoolSkillTree.IsUnlocked(SkillId.ErgonomicGear)) bonus += 2;
            return maxCapacity + bonus;
        }
    }

    public bool IsFull => !isGeneralDumpster && (currentCount >= EffectiveMaxCapacity);
    public float ActualPercentage => (EffectiveMaxCapacity > 0) ? ((float)currentCount / EffectiveMaxCapacity) * 100f : 0f;

    void OnEnable()
    {
        if (!AllBins.Contains(this))
            AllBins.Add(this);
    }

    void Start()
    {
        // Skill Tree 'IoT Akıllı Kutu Ağı' açıksa yerleştirilen her yeni kutu otomatik sensörlü başlar!
        if (!isGeneralDumpster && SchoolSkillTree.IsUnlocked(SkillId.SmartSensorGrid))
        {
            hasSmartSensor = true;
            InspectAndUpdateStatus();
        }
    }

    void OnDisable()
    {
        AllBins.Remove(this);
        if (SelectedBinForInspection == this)
            SelectedBinForInspection = null;
    }

    public void InspectAndUpdateStatus()
    {
        if (isGeneralDumpster) return;

        lastReportedPercentage = ActualPercentage;
        if (!IsFull)
        {
            isReportedFull = false;
        }
        else if (hasSmartSensor)
        {
            isReportedFull = true;
        }
    }

    public bool InstallSmartSensor()
    {
        if (isGeneralDumpster || hasSmartSensor) return false;

        hasSmartSensor = true;
        lastReportedPercentage = ActualPercentage;
        isReportedFull = IsFull;
        TotalRecyclingScore += 15;
        return true;
    }

    // ÖĞRENCİ (NPC) KUTUYA ÇÖP ATTIĞINDA ÇAĞRILIR:
    // Sensör yoksa oyuncuya vahiy gitmez; sensör varsa canlı güncellenir!
    public bool TryStudentDepositSilent(bool wrongSorting = false)
    {
        if (isGeneralDumpster || IsFull) return false;

        currentCount++;
        if (wrongSorting)
        {
            isContaminated = true;
        }

        // Akıllı sensör takılıysa uzaktan anlık güncellenir!
        if (hasSmartSensor)
        {
            lastReportedPercentage = ActualPercentage;
            if (IsFull)
                isReportedFull = true;
        }

        return true;
    }

    // ÇALIŞAN (WORKER) ELİNDEKİ ATIĞI KUTUYA BIRAKTIĞINDA:
    public bool TryDepositWaste(WasteItem waste)
    {
        if (waste == null) return false;

        if (isGeneralDumpster)
        {
            TotalRecyclingScore -= 10;
            Destroy(waste.gameObject);
            return true;
        }

        if (IsFull)
        {
            lastReportedPercentage = 100f;
            if (!isReportedFull)
            {
                isReportedFull = true;
            }
            return false;
        }

        currentCount++;

        if (waste.wasteType == acceptedType)
        {
            TotalRecyclingScore += 10;
        }
        else
        {
            // Yanlış kutuya atıldı -> Kutu içerisindeki parti KONTAMİNE (Kirli) oldu!
            isContaminated = true;
            TotalRecyclingScore -= 5;
        }

        InspectAndUpdateStatus();
        Destroy(waste.gameObject);
        return true;
    }

    // YENİ KEMİK SİSTEM: Çalışan kutuyu boşalttığında atık havaya karışmaz, fiziksel ÇUVAL olarak alınır ve Depoya/Şuta taşınır!
    public bool ExtractWasteSack(out WasteType sackType, out int sackAmount, out bool sackContaminated)
    {
        sackType = acceptedType;
        sackAmount = 0;
        sackContaminated = false;

        if (isGeneralDumpster || currentCount <= 0) return false;

        sackType = acceptedType;
        sackAmount = currentCount;
        sackContaminated = isContaminated;

        currentCount = 0;
        isContaminated = false;
        emptyingWorker = null;
        isReportedFull = false;
        InspectAndUpdateStatus();
        return true;
    }

    // Depo bulunamadığında yedek boşaltma
    public void EmptyBin()
    {
        if (ExtractWasteSack(out WasteType t, out int amt, out bool contam))
        {
            if (WasteStorageDepot.Instance != null)
            {
                WasteStorageDepot.Instance.DeliverSack(t, amt, contam);
            }
            else
            {
                TotalRecyclingScore += amt * 5;
                SchoolBudget += amt * 12;
            }
        }
    }

    public static bool HasAnyBinOfType(WasteType type)
    {
        foreach (RecyclingBin bin in AllBins)
        {
            if (!bin.isGeneralDumpster && bin.acceptedType == type)
                return true;
        }
        return false;
    }

    public static RecyclingBin FindNearestUncheckedBin(Vector3 fromPos, WasteType type, List<RecyclingBin> checkedFullBins)
    {
        RecyclingBin nearest = null;
        float minDist = Mathf.Infinity;

        foreach (RecyclingBin bin in AllBins)
        {
            // Akıllı sensörü olan ve dolu olduğu bilinen kutuya boşuna yürümesin!
            if (bin.hasSmartSensor && bin.IsFull) continue;

            if (!bin.isGeneralDumpster && bin.acceptedType == type && !checkedFullBins.Contains(bin))
            {
                float dist = Vector3.Distance(fromPos, bin.transform.position);
                if (dist < minDist)
                {
                    minDist = dist;
                    nearest = bin;
                }
            }
        }
        return nearest;
    }

    public static RecyclingBin FindAnyActuallyAvailableBin(Vector3 fromPos, WasteType type)
    {
        return FindNearestAvailableBin(fromPos, type);
    }

    public static RecyclingBin FindNearestAvailableBin(Vector3 fromPos, WasteType type)
    {
        RecyclingBin nearest = null;
        float minDist = Mathf.Infinity;

        foreach (RecyclingBin bin in AllBins)
        {
            if (!bin.isGeneralDumpster && bin.acceptedType == type && !bin.IsFull)
            {
                float dist = Vector3.Distance(fromPos, bin.transform.position);
                if (dist < minDist)
                {
                    minDist = dist;
                    nearest = bin;
                }
            }
        }
        return nearest;
    }

    public static RecyclingBin FindBinForStudentWithinRadius(Vector3 studentPos, WasteType type, float maxRadius)
    {
        RecyclingBin nearest = null;
        float minDist = maxRadius;

        foreach (RecyclingBin bin in AllBins)
        {
            // Öğrenci sadece aynı kattaki kutuyu arar
            if (Mathf.Abs(bin.transform.position.y - studentPos.y) > 2.5f) continue;

            if (!bin.isGeneralDumpster && bin.acceptedType == type && !bin.IsFull)
            {
                float dist = Vector3.Distance(studentPos, bin.transform.position);
                if (dist <= minDist)
                {
                    minDist = dist;
                    nearest = bin;
                }
            }
        }
        return nearest;
    }

    // Düşük moral veya düşük bilinç durumunda öğrencinin yanlış kutuya atıp kontaminasyon yaratması için:
    public static RecyclingBin FindAnyNearbyBinOnSameFloor(Vector3 studentPos, float maxRadius)
    {
        RecyclingBin nearest = null;
        float minDist = maxRadius;

        foreach (RecyclingBin bin in AllBins)
        {
            if (Mathf.Abs(bin.transform.position.y - studentPos.y) > 2.5f) continue;

            if (!bin.isGeneralDumpster && !bin.IsFull)
            {
                float dist = Vector3.Distance(studentPos, bin.transform.position);
                if (dist <= minDist)
                {
                    minDist = dist;
                    nearest = bin;
                }
            }
        }
        return nearest;
    }

    void OnGUI()
    {
        if (Camera.main == null || SchoolSkillTree.IsTreeWindowOpen) return;

        // Üst kat gizliyse etiket çizme
        Renderer rend = GetComponentInChildren<Renderer>();
        if (rend != null && !rend.enabled) return;

        if (isGeneralDumpster)
        {
            Vector3 dumpPos = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.8f);
            if (dumpPos.z > 0)
            {
                float guiY = Screen.height - dumpPos.y;
                Rect r = new Rect(dumpPos.x - 68f, guiY - 12f, 136f, 22f);
                BinPlacementManager.DrawCleanPanel(r, BinPlacementManager.CloudWhite);
                GUI.Label(r, "Genel Çöp (-10 P)", BinPlacementManager.GetSmallCenterStyle());
            }
            return;
        }

        // Dolu uyarısı (!) veya Akıllı Sensör canlı etiketi
        if (isReportedFull || (hasSmartSensor && ActualPercentage >= 80f))
        {
            Vector3 worldPos = transform.position + Vector3.up * 1.6f;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);

            if (screenPos.z > 0)
            {
                float guiY = Screen.height - screenPos.y;
                Color alertCol = IsFull ? new Color(0.98f, 0.42f, 0.42f) : new Color(0.99f, 0.82f, 0.45f);
                string badge = hasSmartSensor ? $"%{ActualPercentage:F0}" : "!";
                float w = hasSmartSensor ? 44f : 28f;
                Rect r = new Rect(screenPos.x - w * 0.5f, guiY - 12f, w, 22f);
                BinPlacementManager.DrawCleanPanel(r, alertCol);
                GUI.Label(r, badge, BinPlacementManager.GetCenterLabelStyle());
            }
        }

        // Kutuya sol tıklayınca alt barın üstünde çıkan minimalist Cloud White inceleme şeridi
        if (SelectedBinForInspection == this && !BinPlacementManager.IsBinDrawerOpen && !RTSUnitController.IsUnitDrawerOpen)
        {
            bool canAttachSensor = !hasSmartSensor && SchoolCoreSystems.Instance != null && SchoolCoreSystems.Instance.smartSensorStock > 0;
            float boxW = canAttachSensor ? 430f : 320f;
            float boxH = 38f;
            float boxX = (Screen.width - boxW) * 0.5f;
            float boxY = Screen.height - 98f;

            BinPlacementManager.DrawCleanPanel(new Rect(boxX, boxY, boxW, boxH), BinPlacementManager.CloudWhite);

            float shownPct = hasSmartSensor ? ActualPercentage : lastReportedPercentage;
            string sensorTag = hasSmartSensor ? "[Sensörlü Canlı]" : "[Son Bilinen]";
            string contamTag = (hasSmartSensor && isContaminated) ? " • KİRLİ!" : "";
            string statusText = $"{name}  •  {sensorTag} %{shownPct:F0}{contamTag}";

            if (canAttachSensor)
            {
                GUI.Label(new Rect(boxX + 12f, boxY + 7f, boxW - 135f, 24f), statusText, BinPlacementManager.GetBoldLabelStyle());
                if (BinPlacementManager.DrawCleanButton(new Rect(boxX + boxW - 118f, boxY + 5f, 110f, 28f), "Sensör Tak (1)", new Color(0.78f, 0.92f, 0.99f)))
                {
                    if (SchoolCoreSystems.Instance.ConsumeSmartSensor())
                    {
                        InstallSmartSensor();
                    }
                }
            }
            else
            {
                GUI.Label(new Rect(boxX, boxY, boxW, boxH), statusText, BinPlacementManager.GetCenterLabelStyle());
            }
        }
    }
}

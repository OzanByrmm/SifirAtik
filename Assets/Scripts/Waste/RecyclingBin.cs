using System.Collections.Generic;
using UnityEngine;

public class RecyclingBin : MonoBehaviour
{
    public static List<RecyclingBin> AllBins = new List<RecyclingBin>();
    public static int TotalRecyclingScore = 0;
    public static int SchoolBudget = 300; // Başlangıç Okul Bütçesi (TL)

    public static RecyclingBin SelectedBinForInspection = null;

    public static void ResetStaticState()
    {
        AllBins.Clear();
        TotalRecyclingScore = 0;
        SchoolBudget = 300;
        SelectedBinForInspection = null;
    }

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

    private ParticleSystem stinkParticles;
    private float stinkCheckTimer = 0f;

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

    void Update()
    {
        if (isGeneralDumpster) return;
        stinkCheckTimer -= Time.deltaTime;
        if (stinkCheckTimer > 0f) return;
        stinkCheckTimer = 0.55f;

        bool shouldEmit = (IsFull || isContaminated) && (SchoolFloorFocus.Instance == null || SchoolFloorFocus.Instance.IsYVisibleOnCurrentFloor(transform.position.y));
        if (shouldEmit)
        {
            EnsureStinkParticles();
            if (stinkParticles != null && !stinkParticles.isPlaying)
                stinkParticles.Play();
        }
        else if (stinkParticles != null && stinkParticles.isPlaying)
        {
            stinkParticles.Stop();
        }
    }

    void EnsureStinkParticles()
    {
        if (stinkParticles != null) return;
        GameObject obj = new GameObject("StinkWisps");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = new Vector3(0f, 0.7f, 0f);
        obj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        stinkParticles = obj.AddComponent<ParticleSystem>();
        var main = stinkParticles.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = 1.6f;
        main.startSpeed = 0.9f;
        main.startSize = 0.28f;
        main.startColor = new Color(0.46f, 0.58f, 0.22f, 0.55f);
        main.maxParticles = 12;

        var emission = stinkParticles.emission;
        emission.rateOverTime = 4f;

        var shape = stinkParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.35f;

        var rend = obj.GetComponent<ParticleSystemRenderer>();
        rend.material = SchoolAudioAndJuice.CreateUrpParticleMaterial(new Color(0.48f, 0.62f, 0.24f, 0.55f));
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
            WasteItem.Despawn(waste);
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
        WasteItem.Despawn(waste);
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
        if (Camera.main == null || GameStateManager.IsAnyFullscreenModalOpen) return;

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
    }
}

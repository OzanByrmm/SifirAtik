using System.Collections.Generic;
using UnityEngine;

public class RadialNodeDef
{
    public string id;
    public string branch; // "Core", "Staff", "Robotics", "Factory", "Culture"
    public string title;
    public string effectSummary;
    public string tradeOffSummary;
    public Vector2 graphPos;
    public bool isCenterCore;
    public bool isKeystone;
    public bool anyPrereq = false; // True ise prereqIds'den herhangi biri yeterli (PoE hibrit köprü!)

    public int costTL;
    public int costGP;
    public int costAdminPower;
    public float researchSeconds;

    public string[] prereqIds = new string[0];
    public string[] mutuallyExclusiveIds = new string[0];
    public string[] unlocksPartIds = new string[0];
    public string requiredPartId = "";
    public SkillId? legacySkillMapping;

    public bool unlocked;
}

public class SchoolProgressionTree : MonoBehaviour
{
    public static SchoolProgressionTree Instance { get; private set; }

    public readonly List<RadialNodeDef> allNodes = new List<RadialNodeDef>();
    public readonly Dictionary<string, RadialNodeDef> nodeMap = new Dictionary<string, RadialNodeDef>();
    public readonly HashSet<string> researchedParts = new HashSet<string>();

    [System.NonSerialized] public RadialNodeDef activeResearch = null;
    public float activeResearchProgress = 0f;

    void Awake()
    {
        Instance = this;
        BuildRadialTree();
    }

    public static bool IsNodeUnlocked(string nodeId)
    {
        if (Instance == null || string.IsNullOrEmpty(nodeId)) return false;
        return Instance.nodeMap.TryGetValue(nodeId, out var n) && n.unlocked;
    }

    public bool IsLegacySkillUnlocked(SkillId skillId)
    {
        for (int i = 0; i < allNodes.Count; i++)
        {
            var n = allNodes[i];
            if (n.legacySkillMapping.HasValue && n.legacySkillMapping.Value == skillId && n.unlocked)
                return true;
        }
        return false;
    }

    public bool HasPart(string partId)
    {
        return string.IsNullOrEmpty(partId) || researchedParts.Contains(partId);
    }

    void BuildRadialTree()
    {
        allNodes.Clear();
        nodeMap.Clear();
        researchedParts.Clear();
        activeResearch = null;
        activeResearchProgress = 0f;

        // === MERKEZ ÇEKİRDEK (Herkese Açık, Çelişmez) ===
        AddNode(new RadialNodeDef
        {
            id = "M1", branch = "Core", title = "Kampüs Düzeni",
            effectSummary = "Kutu maliyeti -%15, tüm birim hızı +%10. Tüm dış dalların kapısını açar.",
            tradeOffSummary = "Yok (Ortak başlangıç)",
            graphPos = new Vector2(0f, 0f), isCenterCore = true,
            costTL = 40, costGP = 0, costAdminPower = 6, researchSeconds = 10f
        });

        AddNode(new RadialNodeDef
        {
            id = "M2", branch = "Core", title = "Saha Ekipmanları",
            effectSummary = "Kutu kapasitesi +2 artar, toplama/boşaltma hızı +%45.",
            tradeOffSummary = "Yok (Ortak çekirdek)",
            graphPos = new Vector2(-145f, 52f), isCenterCore = true,
            costTL = 70, costGP = 10, costAdminPower = 0, researchSeconds = 12f,
            prereqIds = new[] { "M1" }, legacySkillMapping = SkillId.ErgonomicGear
        });

        AddNode(new RadialNodeDef
        {
            id = "M3", branch = "Core", title = "Atölye & Altyapı",
            effectSummary = "Tüm atölye üretim hızı +%15. Robotik hattına geçit açar.",
            tradeOffSummary = "Yok (Ortak çekirdek)",
            graphPos = new Vector2(145f, 52f), isCenterCore = true,
            costTL = 80, costGP = 0, costAdminPower = 8, researchSeconds = 12f,
            prereqIds = new[] { "M1" }
        });

        // === KUZEYBATI: ELİT KADRO & USTA-ÇIRAK (Staff) ===
        AddNode(new RadialNodeDef
        {
            id = "H1", branch = "Staff", title = "Kadro Standartları",
            effectSummary = "Hademe XP kazanımı 1.5x, CV işe alım maliyeti -%20.",
            tradeOffSummary = "Kilit yok",
            graphPos = new Vector2(-280f, 145f),
            costTL = 110, costGP = 0, costAdminPower = 8, researchSeconds = 16f,
            prereqIds = new[] { "M2" }
        });

        AddNode(new RadialNodeDef
        {
            id = "H2", branch = "Staff", title = "Çoklu Toplama Arabası",
            effectSummary = "Birimler tek seferde 3 çöp taşır ve +%25 hızlı yürür.",
            tradeOffSummary = "KİLİTLER: R3, R4 (İleri Robotik)",
            graphPos = new Vector2(-425f, 200f),
            costTL = 140, costGP = 35, costAdminPower = 0, researchSeconds = 20f,
            prereqIds = new[] { "H1" }, mutuallyExclusiveIds = new[] { "R3", "R4" },
            legacySkillMapping = SkillId.MultiCarryBag
        });

        AddNode(new RadialNodeDef
        {
            id = "H3", branch = "Staff", title = "Emektar Ekip",
            effectSummary = "Hademeler +%35 hızlı, günlük +4 Moral, %0 dalgınlık hatası.",
            tradeOffSummary = "KİLİTLER: R2, R3, R4 • Tazminat 2x & yeni Robot üretimi kapanır!",
            graphPos = new Vector2(-560f, 110f), isKeystone = true,
            costTL = 240, costGP = 0, costAdminPower = 20, researchSeconds = 28f,
            prereqIds = new[] { "H2" }, mutuallyExclusiveIds = new[] { "R2", "R3", "R4" }
        });

        // === KUZEYDOĞU: ROBOTİK & OTONOM (Robotics) ===
        AddNode(new RadialNodeDef
        {
            id = "R1", branch = "Robotics", title = "IoT Sensör Ağı",
            effectSummary = "Tüm kutular sensörlü olur ve Robot Lab 'Otonom Şasi' parçasını üretebilir.",
            tradeOffSummary = "Kilit yok",
            graphPos = new Vector2(280f, 145f),
            costTL = 100, costGP = 25, costAdminPower = 0, researchSeconds = 15f,
            prereqIds = new[] { "M3" },
            legacySkillMapping = SkillId.SmartSensorGrid
        });

        AddNode(new RadialNodeDef
        {
            id = "R2", branch = "Robotics", title = "Pnömatik Şut & Optik",
            effectSummary = "Kat şutlarını kurar, arıza -%70 ve Robot Lab Sv.2 'Optik Ayıklayıcı' üretir.",
            tradeOffSummary = "KİLİTLER: H3 (Emektar Ekip)",
            graphPos = new Vector2(425f, 200f),
            costTL = 180, costGP = 60, costAdminPower = 0, researchSeconds = 24f,
            prereqIds = new[] { "R1" }, mutuallyExclusiveIds = new[] { "H3" },
            requiredPartId = "Otonom Şasi",
            legacySkillMapping = SkillId.PneumaticOpticSort
        });

        AddNode(new RadialNodeDef
        {
            id = "R3", branch = "Robotics", title = "FRC 7444 Prototipi",
            effectSummary = "1 adet 7444-Bot sahaya iner, yeni bot üretimi açılır.",
            tradeOffSummary = "KİLİTLER: H2, H3",
            graphPos = new Vector2(560f, 110f),
            costTL = 240, costGP = 95, costAdminPower = 10, researchSeconds = 32f,
            prereqIds = new[] { "R2" }, mutuallyExclusiveIds = new[] { "H2", "H3" },
            requiredPartId = "Optik Ayıklayıcı", legacySkillMapping = SkillId.CleanBotUnlock
        });

        AddNode(new RadialNodeDef
        {
            id = "R4", branch = "Robotics", title = "İnsansız Koridorlar",
            effectSummary = "Botlar dolu kutuları da taşır, hız artar, %0 makine arızası.",
            tradeOffSummary = "KİLİTLER: H2, H3, E4 • Yeni hademe alımı kapanır & gerilim +2/gün!",
            graphPos = new Vector2(560f, -15f), isKeystone = true,
            costTL = 340, costGP = 140, costAdminPower = 0, researchSeconds = 40f,
            prereqIds = new[] { "R3" }, mutuallyExclusiveIds = new[] { "H2", "H3", "E4" },
            legacySkillMapping = SkillId.SwarmAutomation
        });

        // === GÜNEYBATI: OKUL FABRİKASI (Factory) ===
        AddNode(new RadialNodeDef
        {
            id = "F1", branch = "Factory", title = "Sanayi İhalesi",
            effectSummary = "Eko-Otomat inşası açılır, tüm atölye ve depo satışları +%60.",
            tradeOffSummary = "Kilit yok",
            graphPos = new Vector2(-270f, -105f),
            costTL = 175, costGP = 65, costAdminPower = 0, researchSeconds = 22f,
            prereqIds = new[] { "M2" }, legacySkillMapping = SkillId.IndustrialContract
        });

        AddNode(new RadialNodeDef
        {
            id = "F2", branch = "Factory", title = "Atık Borsası",
            effectSummary = "Günlük +65 TL sanayi komisyonu & atölye hızı +%25.",
            tradeOffSummary = "Kilit yok",
            graphPos = new Vector2(-425f, -175f),
            costTL = 220, costGP = 0, costAdminPower = 12, researchSeconds = 26f,
            prereqIds = new[] { "F1" }
        });

        AddNode(new RadialNodeDef
        {
            id = "F3", branch = "Factory", title = "Büyük Fabrika",
            effectSummary = "6'lı konteyner taşıma, 0.5sn boşaltma ve 1.7x seri üretim!",
            tradeOffSummary = "KİLİTLER: E3, E4 • Gürültülü kampüs: günlük -3 Moral!",
            graphPos = new Vector2(-560f, -100f), isKeystone = true,
            costTL = 310, costGP = 130, costAdminPower = 0, researchSeconds = 36f,
            prereqIds = new[] { "F2" }, mutuallyExclusiveIds = new[] { "E3", "E4" },
            legacySkillMapping = SkillId.FactoryMassLine
        });

        // === GÜNEYDOĞU: EKO-KÜLTÜR (Culture) ===
        AddNode(new RadialNodeDef
        {
            id = "E1", branch = "Culture", title = "Su Sebili & Tasarruf",
            effectSummary = "Su Sebili inşasını açar (-%45 plastik), kutu maliyeti -%30.",
            tradeOffSummary = "Kilit yok",
            graphPos = new Vector2(245f, -105f),
            costTL = 75, costGP = 15, costAdminPower = 0, researchSeconds = 12f,
            prereqIds = new[] { "M1" }, legacySkillMapping = SkillId.WaterDispenserUnlock
        });

        AddNode(new RadialNodeDef
        {
            id = "E2", branch = "Culture", title = "Yeşil Müfredat",
            effectSummary = "Kulüp ders cezası kalkar, akran eğitimi 2.5x, +%12 Bilinç.",
            tradeOffSummary = "Kilit yok",
            graphPos = new Vector2(390f, -185f),
            costTL = 130, costGP = 45, costAdminPower = 0, researchSeconds = 18f,
            prereqIds = new[] { "E1" }, legacySkillMapping = SkillId.GreenCurriculum
        });

        AddNode(new RadialNodeDef
        {
            id = "E3", branch = "Culture", title = "Öz-Yönetimli Okul",
            effectSummary = "%0 öğrenci kontaminasyonu, öğrenciler yerdeki çöpü toplar.",
            tradeOffSummary = "KİLİTLER: F3 (Büyük Fabrika)",
            graphPos = new Vector2(545f, -155f),
            costTL = 190, costGP = 80, costAdminPower = 0, researchSeconds = 26f,
            prereqIds = new[] { "E2" }, mutuallyExclusiveIds = new[] { "F3" },
            legacySkillMapping = SkillId.PeerStewardship
        });

        AddNode(new RadialNodeDef
        {
            id = "E4", branch = "Culture", title = "Ulusal Yeşil Bayrak",
            effectSummary = "Atık kaynağında yarıya iner + her gün +180 TL Hibe!",
            tradeOffSummary = "KİLİTLER: R4, F3 • Sıfır ticaret: Ham satış geliri -%35!",
            graphPos = new Vector2(360f, -265f), isKeystone = true,
            costTL = 280, costGP = 130, costAdminPower = 0, researchSeconds = 36f,
            prereqIds = new[] { "E3" }, mutuallyExclusiveIds = new[] { "R4", "F3" },
            legacySkillMapping = SkillId.ZeroWasteFlag
        });

        // === HİBRİT KÖPRÜLER (Çapraz PoE Geçiş Düğümleri) ===
        AddNode(new RadialNodeDef
        {
            id = "X1", branch = "Core", title = "Akıllı Ekipman & Sensör",
            effectSummary = "Hibrit Köprü: Tüm birimler 12m uzaktan kutu görür ve atölyeyi 1.4x tamir eder.",
            tradeOffSummary = "Kilit yok (H1 veya R1'den açılır)",
            graphPos = new Vector2(0f, 185f), anyPrereq = true,
            costTL = 135, costGP = 0, costAdminPower = 10, researchSeconds = 18f,
            prereqIds = new[] { "H1", "R1" }
        });

        AddNode(new RadialNodeDef
        {
            id = "X2", branch = "Core", title = "Yeşil Ticaret Kooperatifi",
            effectSummary = "Hibrit Köprü: Her atölye üretimi +1.5% öğrenci bilinci ve +1 Moral verir.",
            tradeOffSummary = "Kilit yok (F1 veya E1'den açılır)",
            graphPos = new Vector2(0f, -185f), anyPrereq = true,
            costTL = 135, costGP = 0, costAdminPower = 10, researchSeconds = 18f,
            prereqIds = new[] { "F1", "E1" }
        });

        LoadCustomNodesFromDatabase();
    }

    void LoadCustomNodesFromDatabase()
    {
        if (SchoolDataHub.Instance == null || SchoolDataHub.Instance.database == null) return;
        var dbNodes = SchoolDataHub.Instance.database.progressionNodes;
        if (dbNodes == null) return;

        for (int i = 0; i < dbNodes.Count; i++)
        {
            var so = dbNodes[i];
            if (so == null || string.IsNullOrEmpty(so.nodeId) || nodeMap.ContainsKey(so.nodeId)) continue;
            AddNode(new RadialNodeDef
            {
                id = so.nodeId,
                branch = string.IsNullOrEmpty(so.branchTag) ? "Core" : so.branchTag,
                title = so.displayName,
                effectSummary = so.effectSummary,
                tradeOffSummary = so.tradeOffSummary,
                graphPos = so.graphPosition,
                isCenterCore = so.isCenterCoreNode,
                isKeystone = so.isOuterKeystone,
                costTL = so.costTL,
                costGP = so.costProgressPoints,
                costAdminPower = so.costAdminPower,
                researchSeconds = Mathf.Max(5f, so.researchDays * 6f),
                prereqIds = so.prerequisiteNodeIds ?? new string[0],
                mutuallyExclusiveIds = so.mutuallyExclusiveNodeIds ?? new string[0],
                unlocksPartIds = so.unlockedPartIds ?? new string[0]
            });
        }
    }

    public bool TryFabricateNextRobotPart(int roboticsWorkshopLevel, Vector3 fxPos)
    {
        if (IsNodeUnlocked("R1") && !HasPart("Otonom Şasi"))
        {
            researchedParts.Add("Otonom Şasi");
            FloatingTextManager.Spawn(fxPos, "PARÇA ÜRETİLDİ: Otonom Şasi!", new Color(0.76f, 0.94f, 1f), 2.2f);
            SchoolCoreSystems.Instance?.ShowBanner("ROBOT ATÖLYESİ: 'Otonom Şasi' parçası üretildi! (R2 kilidi için hazır)");
            return true;
        }
        if (IsNodeUnlocked("R2") && roboticsWorkshopLevel >= 2 && !HasPart("Optik Ayıklayıcı"))
        {
            researchedParts.Add("Optik Ayıklayıcı");
            FloatingTextManager.Spawn(fxPos, "PARÇA ÜRETİLDİ: Optik Ayıklayıcı!", new Color(0.76f, 0.94f, 1f), 2.2f);
            SchoolCoreSystems.Instance?.ShowBanner("ROBOT ATÖLYESİ: 'Optik Ayıklayıcı' parçası üretildi! (R3 kilidi için hazır)");
            return true;
        }
        return false;
    }

    void AddNode(RadialNodeDef def)
    {
        allNodes.Add(def);
        nodeMap[def.id] = def;
    }

    void Update()
    {
        if (activeResearch == null) return;

        float speedMult = 1f;
        if (SchoolCoreSystems.Instance != null)
        {
            int techCount = SchoolCoreSystems.Instance.CountUnitsByRole(UnitRole.TechClubStudent);
            int ecoCount = SchoolCoreSystems.Instance.CountUnitsByRole(UnitRole.EcoClubStudent);
            speedMult += (techCount * 0.22f) + (ecoCount * 0.12f);
        }
        if (SchoolTraitsAndStaff.Instance != null)
            speedMult *= SchoolTraitsAndStaff.Instance.GetTeacherRdSpeedMultiplier();
        if (SchoolDataHub.Instance != null && SchoolDataHub.Instance.State.budgetProfile == BudgetAllocationProfile.RoboticsFocused)
            speedMult *= 1.2f;

        activeResearchProgress += Time.deltaTime * speedMult;
        if (activeResearchProgress >= activeResearch.researchSeconds)
        {
            CompleteNode(activeResearch);
        }
    }

    public bool IsLockedOutByConflict(RadialNodeDef n, out string conflictingTitle)
    {
        conflictingTitle = "";
        if (n == null) return false;

        if (n.mutuallyExclusiveIds != null)
        {
            for (int i = 0; i < n.mutuallyExclusiveIds.Length; i++)
            {
                string exId = n.mutuallyExclusiveIds[i];
                if (nodeMap.TryGetValue(exId, out var other) && other.unlocked)
                {
                    conflictingTitle = other.title;
                    return true;
                }
            }
        }

        // Simetrik kontrol: açık herhangi bir düğüm bu düğümü kilitliyorsa da engelle
        for (int i = 0; i < allNodes.Count; i++)
        {
            var other = allNodes[i];
            if (!other.unlocked || other.mutuallyExclusiveIds == null) continue;
            for (int j = 0; j < other.mutuallyExclusiveIds.Length; j++)
            {
                if (other.mutuallyExclusiveIds[j] == n.id)
                {
                    conflictingTitle = other.title;
                    return true;
                }
            }
        }
        return false;
    }

    public List<(string label, bool met)> GetRequirementChecklist(RadialNodeDef n)
    {
        var list = new List<(string label, bool met)>();
        if (n == null) return list;

        if (IsLockedOutByConflict(n, out string conflict))
            list.Add(($"Çatışma: '{conflict}' bu yolu kilitledi!", false));

        if (n.prereqIds != null && n.prereqIds.Length > 0)
        {
            if (n.anyPrereq)
            {
                bool anyMet = false;
                List<string> names = new List<string>();
                for (int i = 0; i < n.prereqIds.Length; i++)
                {
                    string pid = n.prereqIds[i];
                    if (IsNodeUnlocked(pid)) anyMet = true;
                    names.Add(nodeMap.TryGetValue(pid, out var pn) ? pn.title : pid);
                }
                list.Add(($"Ön Koşul (Herhangi biri): {string.Join(" veya ", names)}", anyMet));
            }
            else
            {
                for (int i = 0; i < n.prereqIds.Length; i++)
                {
                    string pid = n.prereqIds[i];
                    bool met = IsNodeUnlocked(pid);
                    string pName = nodeMap.TryGetValue(pid, out var pn) ? pn.title : pid;
                    list.Add(($"Ön Koşul: {pName}", met));
                }
            }
        }

        if (n.costTL > 0)
            list.Add(($"Bütçe: {n.costTL} TL", RecyclingBin.SchoolBudget >= n.costTL));
        if (n.costGP > 0)
            list.Add(($"Puan: {n.costGP} P", RecyclingBin.TotalRecyclingScore >= n.costGP));
        if (n.costAdminPower > 0)
        {
            float ap = SchoolDataHub.Instance != null ? SchoolDataHub.Instance.State.adminPower : 0f;
            list.Add(($"İdari Güç: {n.costAdminPower} İG", ap >= n.costAdminPower));
        }

        if (!string.IsNullOrEmpty(n.requiredPartId))
            list.Add(($"Robot Parçası: {n.requiredPartId}", HasPart(n.requiredPartId)));

        var core = SchoolCoreSystems.Instance;
        var rts = SchoolRTSManager.Instance;

        switch (n.id)
        {
            case "H1":
                list.Add(("Saha: En az 2 Hademe", core != null && core.CountUnitsByRole(UnitRole.Janitor) >= 2));
                break;
            case "H2":
                bool anyLvl2 = false;
                for (int i = 0; i < SelectableUnit.AllUnits.Count; i++)
                {
                    var u = SelectableUnit.AllUnits[i];
                    if (u != null && u.unitRole == UnitRole.Janitor && u.janitorProfile != null && u.janitorProfile.level >= 2)
                    { anyLvl2 = true; break; }
                }
                list.Add(("Saha: En az 1 Hademe Sv.2+", anyLvl2));
                break;
            case "H3":
                list.Add(("Durum: Öğrenci Morali %75+", core != null && core.studentMorale >= 75f));
                break;
            case "R1":
                list.Add(("Atölye: Robot Lab Kurulmuş", core != null && core.roboticsLab != null && core.roboticsLab.isUnlocked));
                break;
            case "R2":
            case "R3":
                list.Add(("Atölye: Robot Lab Seviye 2+", core != null && core.roboticsLab != null && core.roboticsLab.stationLevel >= 2));
                break;
            case "R4":
                list.Add(("Atölye: Robot Lab Seviye 3", core != null && core.roboticsLab != null && core.roboticsLab.stationLevel >= 3));
                list.Add(("Filo: En az 2 adet 7444-Bot", CleanBotAgent.AllBots.Count >= 2));
                break;
            case "F1":
                list.Add(("Atölye: Herhangi biri Sv.2+", WorkshopStation.GetMaxAnyWorkshopLevel() >= 2));
                break;
            case "F2":
                list.Add(("Kasa: En az 350 TL rezerve", RecyclingBin.SchoolBudget >= 350));
                break;
            case "F3":
                list.Add(("Atölye: Herhangi biri Sv.3", WorkshopStation.GetMaxAnyWorkshopLevel() >= 3));
                break;
            case "E2":
                list.Add(("Kadro: En az 1 Çevre Kulübü", core != null && core.CountUnitsByRole(UnitRole.EcoClubStudent) >= 1));
                break;
            case "E3":
                list.Add(("Bilinç: En az %65", rts != null && rts.studentEcoAwareness >= 65f));
                break;
            case "E4":
                list.Add(("Bilinç %80+ ve Akademik %75+", rts != null && rts.studentEcoAwareness >= 80f && core != null && core.academicSuccess >= 75f));
                break;
        }

        return list;
    }

    public bool CanStartResearch(RadialNodeDef n, out string blockReason)
    {
        blockReason = "";
        if (n == null || n.unlocked) { blockReason = "Zaten açık"; return false; }
        if (activeResearch != null) { blockReason = "Başka araştırma sürüyor"; return false; }
        if (IsLockedOutByConflict(n, out string conflict)) { blockReason = $"Kilitli ({conflict})"; return false; }

        var checks = GetRequirementChecklist(n);
        for (int i = 0; i < checks.Count; i++)
        {
            if (!checks[i].met)
            {
                blockReason = checks[i].label;
                return false;
            }
        }
        return true;
    }

    public void TryStartResearch(RadialNodeDef n)
    {
        if (!CanStartResearch(n, out _)) return;

        RecyclingBin.SchoolBudget -= n.costTL;
        RecyclingBin.TotalRecyclingScore = Mathf.Max(0, RecyclingBin.TotalRecyclingScore - n.costGP);
        if (n.costAdminPower > 0)
            SchoolCoreSystems.Instance?.ModifyAdminPower(-n.costAdminPower);

        activeResearch = n;
        activeResearchProgress = 0f;
        SchoolCoreSystems.Instance?.ShowBanner($"AR-GE BAŞLADI: {n.title} ({n.researchSeconds:F0} sn)");
    }

    void CompleteNode(RadialNodeDef n)
    {
        n.unlocked = true;
        activeResearch = null;
        activeResearchProgress = 0f;

        if (n.unlocksPartIds != null)
        {
            for (int i = 0; i < n.unlocksPartIds.Length; i++)
                researchedParts.Add(n.unlocksPartIds[i]);
        }

        // Anlık dünya etkileri
        switch (n.id)
        {
            case "R1":
                for (int i = 0; i < RecyclingBin.AllBins.Count; i++)
                {
                    var b = RecyclingBin.AllBins[i];
                    if (b != null && !b.isGeneralDumpster) b.InstallSmartSensor();
                }
                break;
            case "R2":
                if (SchoolCoreSystems.Instance != null && !SchoolCoreSystems.Instance.wasteChuteInstalled)
                    SchoolCoreSystems.Instance.ForceInstallFreeWasteChutes();
                break;
            case "R3":
                SchoolSkillTree.SpawnCleanBotOnFloor(0);
                break;
            case "E2":
                if (SchoolRTSManager.Instance != null)
                    SchoolRTSManager.Instance.studentEcoAwareness = Mathf.Clamp(SchoolRTSManager.Instance.studentEcoAwareness + 12f, 0f, 100f);
                break;
            case "E4":
                SchoolCoreSystems.Instance?.ModifyMorale(15f);
                break;
        }

        SchoolCoreSystems.Instance?.ShowBanner($"GELİŞİM TAMAMLANDI: {n.title}!");
    }

    public string GetActiveResearchShortStatus()
    {
        if (activeResearch == null) return "";
        int pct = Mathf.Clamp(Mathf.RoundToInt((activeResearchProgress / activeResearch.researchSeconds) * 100f), 0, 100);
        return $"Ar-Ge: {activeResearch.title} (%{pct})";
    }

    public List<string> GetUnlockedNodeIds()
    {
        var list = new List<string>();
        for (int i = 0; i < allNodes.Count; i++)
            if (allNodes[i].unlocked) list.Add(allNodes[i].id);
        return list;
    }

    public List<string> GetResearchedPartList()
    {
        return new List<string>(researchedParts);
    }

    public void RestoreFromSave(List<string> unlockedIds, List<string> parts)
    {
        activeResearch = null;
        activeResearchProgress = 0f;
        for (int i = 0; i < allNodes.Count; i++)
            allNodes[i].unlocked = unlockedIds != null && unlockedIds.Contains(allNodes[i].id);

        researchedParts.Clear();
        if (parts != null)
        {
            for (int i = 0; i < parts.Count; i++)
                researchedParts.Add(parts[i]);
        }
    }
}

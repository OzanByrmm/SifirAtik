using System.IO;
using UnityEngine;

public class SchoolDataHub : MonoBehaviour
{
    public static SchoolDataHub Instance { get; private set; }

    [Header("Veri Tabanı (Resources/GameDatabase otomatik yüklenir)")]
    public GameDatabaseSO database;

    public SchoolRuntimeState State { get; private set; } = new SchoolRuntimeState();

    public string SaveFilePath => Path.Combine(Application.persistentDataPath, "sifir_atik_save.json");

    void Awake()
    {
        Instance = this;
        if (database == null)
        {
            database = Resources.Load<GameDatabaseSO>("GameDatabase");
        }
    }

    public void ApplyDifficultyPreset(string presetId)
    {
        if (database == null) return;
        DifficultyPresetSO preset = database.GetDifficulty(presetId);
        if (preset == null) return;

        State.activeDifficultyId = preset.presetId;
        State.adminPower = preset.startingAdminPower;
        State.activeStatusEffectIds.Clear();

        int budgetTotal = preset.startingBudget;
        if (preset.startingStatusEffects != null)
        {
            for (int i = 0; i < preset.startingStatusEffects.Length; i++)
            {
                StatusEffectSO eff = preset.startingStatusEffects[i];
                if (eff == null) continue;
                AddStatusEffect(eff.effectId);
                budgetTotal += eff.startingBudgetBonus;
            }
        }

        RecyclingBin.SchoolBudget = Mathf.Max(0, budgetTotal);
        if (SchoolCoreSystems.Instance != null)
        {
            SchoolCoreSystems.Instance.studentMorale = preset.startingMorale;
            SchoolCoreSystems.Instance.academicSuccess = preset.startingAcademic;
        }
        if (SchoolRTSManager.Instance != null)
        {
            SchoolRTSManager.Instance.studentEcoAwareness = preset.startingAwareness;
        }
    }

    public bool HasStatusEffect(string id)
    {
        return !string.IsNullOrEmpty(id) && State.activeStatusEffectIds.Contains(id);
    }

    public void AddStatusEffect(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        if (!State.activeStatusEffectIds.Contains(id))
            State.activeStatusEffectIds.Add(id);
    }

    public void RemoveStatusEffect(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        State.activeStatusEffectIds.Remove(id);
    }

    public float GetAggregateWasteRateMultiplier()
    {
        float mult = 1f;
        if (database == null) return mult;

        for (int i = 0; i < State.activeStatusEffectIds.Count; i++)
        {
            StatusEffectSO eff = database.GetStatusEffect(State.activeStatusEffectIds[i]);
            if (eff != null) mult *= eff.wasteRateMultiplier;
        }
        return Mathf.Max(0.25f, mult);
    }

    public float GetAggregateWorkshopSpeedMultiplier()
    {
        float mult = 1f;
        if (database == null) return mult;

        for (int i = 0; i < State.activeStatusEffectIds.Count; i++)
        {
            StatusEffectSO eff = database.GetStatusEffect(State.activeStatusEffectIds[i]);
            if (eff != null) mult *= eff.workshopSpeedMultiplier;
        }
        return Mathf.Max(0.25f, mult);
    }

    public float GetAggregateJanitorWageMultiplier()
    {
        float mult = 1f;
        if (database == null) return mult;

        for (int i = 0; i < State.activeStatusEffectIds.Count; i++)
        {
            StatusEffectSO eff = database.GetStatusEffect(State.activeStatusEffectIds[i]);
            if (eff != null) mult *= eff.janitorWageMultiplier;
        }
        return Mathf.Max(0.25f, mult);
    }

    public void SyncStateFromLiveGame()
    {
        State.savedBudget = RecyclingBin.SchoolBudget;
        State.savedScore = RecyclingBin.TotalRecyclingScore;
        if (SchoolRTSManager.Instance != null)
        {
            State.schoolYearDay = SchoolRTSManager.Instance.currentDay;
            State.savedAwareness = SchoolRTSManager.Instance.studentEcoAwareness;
        }
        if (SchoolCoreSystems.Instance != null)
        {
            var c = SchoolCoreSystems.Instance;
            State.savedMorale = c.studentMorale;
            State.savedAcademic = c.academicSuccess;
            State.greenCanteenUnlocked = c.greenCanteenUnlocked;
            State.greenCanteenActive = c.greenCanteenActive;
            State.portionPlanningActive = c.portionPlanningActive;
            State.wasteChuteInstalled = c.wasteChuteInstalled;
            State.upgradedBinCapacity = c.upgradedBinCapacity;
            State.freeProducedBins = c.freeProducedBins;
            State.smartSensorStock = c.smartSensorStock;
            State.consecutiveNegativeBudgetDays = c.consecutiveNegativeBudgetDays;
        }
        if (SchoolProgressionTree.Instance != null)
        {
            State.unlockedNodeIds = SchoolProgressionTree.Instance.GetUnlockedNodeIds();
            State.researchedPartIds = SchoolProgressionTree.Instance.GetResearchedPartList();
        }
        if (SchoolCalendarAndInspector.Instance != null)
        {
            var cal = SchoolCalendarAndInspector.Instance;
            State.inspectorPrimaryTrait = (int)cal.PrimaryTrait;
            State.inspectorSecondaryTrait = (int)cal.SecondaryTrait;
            State.inspectorPrimaryRumored = cal.PrimaryTraitRumored;
            State.inspectorPrimaryConfirmed = cal.PrimaryTraitConfirmed;
            State.inspectorSecondaryRumored = cal.SecondaryTraitRumored;
            State.inspectorSecondaryConfirmed = cal.SecondaryTraitConfirmed;
            State.resolvedMilestoneDays = cal.GetResolvedMilestoneDays();
        }

        // Yerleştirilen kutu & cihazları kaydet
        State.placedObjects.Clear();
        for (int i = 0; i < RecyclingBin.AllBins.Count; i++)
        {
            var b = RecyclingBin.AllBins[i];
            if (b == null || b.isGeneralDumpster) continue;
            State.placedObjects.Add(new SavedPlacedObjectData
            {
                buildType = (int)b.acceptedType,
                position = b.transform.position,
                rotY = b.transform.eulerAngles.y,
                currentCount = b.currentCount,
                isContaminated = b.isContaminated,
                hasSmartSensor = b.hasSmartSensor
            });
        }
        for (int i = 0; i < WaterDispenserDevice.AllDispensers.Count; i++)
        {
            var d = WaterDispenserDevice.AllDispensers[i];
            if (d == null) continue;
            State.placedObjects.Add(new SavedPlacedObjectData
            {
                buildType = 4,
                position = d.transform.position,
                rotY = d.transform.eulerAngles.y
            });
        }
        for (int i = 0; i < SmartEcoVendingDevice.AllVendings.Count; i++)
        {
            var v = SmartEcoVendingDevice.AllVendings[i];
            if (v == null) continue;
            State.placedObjects.Add(new SavedPlacedObjectData
            {
                buildType = 5,
                position = v.transform.position,
                rotY = v.transform.eulerAngles.y
            });
        }

        // Atölye durumlarını kaydet
        State.workshops.Clear();
        for (int i = 0; i < WorkshopStation.AllWorkshops.Count; i++)
        {
            var ws = WorkshopStation.AllWorkshops[i];
            if (ws == null) continue;
            State.workshops.Add(new SavedWorkshopData
            {
                workshopType = (int)ws.workshopType,
                isUnlocked = ws.isUnlocked,
                stationLevel = ws.stationLevel,
                isBroken = ws.isBroken
            });
        }

        // Depo stoklarını kaydet
        State.depotCleanStock = new int[4];
        State.depotContaminatedByType = new int[4];
        if (WasteStorageDepot.Instance != null)
        {
            for (int i = 0; i < 4; i++)
            {
                State.depotCleanStock[i] = WasteStorageDepot.Instance.cleanStockKg[i];
                State.depotContaminatedByType[i] = WasteStorageDepot.Instance.contaminatedByType[i];
            }
        }

        // İsimli kadro & kulüp birimlerini kaydet
        State.units.Clear();
        for (int i = 0; i < SelectableUnit.AllUnits.Count; i++)
        {
            var u = SelectableUnit.AllUnits[i];
            if (u == null) continue;
            State.units.Add(new SavedUnitData
            {
                role = (int)u.unitRole,
                position = u.transform.position,
                assignedFloor = u.assignedFloorIndex,
                isAutonomous = u.isAutonomous,
                hasProfile = u.janitorProfile != null,
                janitorProfile = u.janitorProfile
            });
        }

        // 7444-Bot filosunu kaydet
        State.bots.Clear();
        for (int i = 0; i < CleanBotAgent.AllBots.Count; i++)
        {
            var bot = CleanBotAgent.AllBots[i];
            if (bot == null) continue;
            State.bots.Add(new SavedBotData
            {
                assignedFloor = bot.assignedFloor,
                battery = bot.currentBattery
            });
        }
    }

    public bool SaveToJsonFile()
    {
        try
        {
            SyncStateFromLiveGame();
            string json = JsonUtility.ToJson(State, true);
            File.WriteAllText(SaveFilePath, json);
            SchoolCoreSystems.Instance?.ShowBanner($"Oyun kaydedildi! (Gün {State.schoolYearDay}, {State.placedObjects.Count} obje, {State.units.Count} birim)");
            Debug.Log($"[KAYIT] Oyun kaydedildi: {SaveFilePath}");
            return true;
        }
        catch (System.Exception ex)
        {
            SchoolCoreSystems.Instance?.ShowBanner("Kayıt sırasında hata oluştu!");
            Debug.LogError($"[KAYIT HATASI] {ex.Message}");
            return false;
        }
    }

    public bool LoadFromJsonFile()
    {
        try
        {
            if (!File.Exists(SaveFilePath))
            {
                SchoolCoreSystems.Instance?.ShowBanner("Henüz kayıt dosyası bulunamadı!");
                return false;
            }
            string json = File.ReadAllText(SaveFilePath);
            SchoolRuntimeState loaded = JsonUtility.FromJson<SchoolRuntimeState>(json);
            if (loaded == null) return false;

            State = loaded;
            RecyclingBin.SchoolBudget = State.savedBudget;
            RecyclingBin.TotalRecyclingScore = State.savedScore;
            if (SchoolRTSManager.Instance != null)
            {
                SchoolRTSManager.Instance.currentDay = State.schoolYearDay;
                SchoolRTSManager.Instance.studentEcoAwareness = State.savedAwareness;
            }
            if (SchoolCoreSystems.Instance != null)
            {
                var c = SchoolCoreSystems.Instance;
                c.studentMorale = State.savedMorale;
                c.academicSuccess = State.savedAcademic;
                c.greenCanteenUnlocked = State.greenCanteenUnlocked;
                c.greenCanteenActive = State.greenCanteenActive;
                c.portionPlanningActive = State.portionPlanningActive;
                c.upgradedBinCapacity = State.upgradedBinCapacity;
                c.freeProducedBins = State.freeProducedBins;
                c.smartSensorStock = State.smartSensorStock;
                c.consecutiveNegativeBudgetDays = State.consecutiveNegativeBudgetDays;
                if (State.wasteChuteInstalled && !c.wasteChuteInstalled)
                    c.ForceInstallFreeWasteChutes();
            }

            // Yerleştirilmiş kutu & cihazları geri yükle
            if (BinPlacementManager.Instance != null && State.placedObjects != null)
            {
                BinPlacementManager.ClearAllPlacedObjectsForLoad();
                for (int i = 0; i < State.placedObjects.Count; i++)
                {
                    var obj = State.placedObjects[i];
                    if (obj.buildType >= 0 && obj.buildType <= 3)
                        BinPlacementManager.Instance.SpawnBinAtWorldPos((WasteType)obj.buildType, obj.position, obj.rotY, obj.currentCount, obj.isContaminated, obj.hasSmartSensor);
                    else if (obj.buildType == 4 || obj.buildType == 5)
                        BinPlacementManager.Instance.SpawnDeviceAtWorldPos(obj.buildType, obj.position, obj.rotY);
                }
            }

            // Atölyeleri geri yükle
            if (State.workshops != null && SchoolCoreSystems.Instance != null)
            {
                for (int i = 0; i < State.workshops.Count; i++)
                {
                    var sw = State.workshops[i];
                    for (int j = 0; j < WorkshopStation.AllWorkshops.Count; j++)
                    {
                        var ws = WorkshopStation.AllWorkshops[j];
                        if (ws != null && (int)ws.workshopType == sw.workshopType)
                        {
                            ws.isUnlocked = sw.isUnlocked;
                            ws.stationLevel = sw.stationLevel;
                            ws.isBroken = sw.isBroken;
                            ws.currentProgress = 0f;
                            SchoolCoreSystems.Instance.ApplyWorkshopVisualForLevel(ws);
                        }
                    }
                }
            }

            // Depo stoklarını geri yükle
            if (WasteStorageDepot.Instance != null)
            {
                int dirtySum = 0;
                for (int i = 0; i < 4; i++)
                {
                    WasteStorageDepot.Instance.cleanStockKg[i] = (State.depotCleanStock != null && i < State.depotCleanStock.Length) ? State.depotCleanStock[i] : 0;
                    int dAmt = (State.depotContaminatedByType != null && i < State.depotContaminatedByType.Length) ? State.depotContaminatedByType[i] : 0;
                    WasteStorageDepot.Instance.contaminatedByType[i] = dAmt;
                    dirtySum += dAmt;
                }
                WasteStorageDepot.Instance.contaminatedStockKg = dirtySum;
            }

            // Mevcut birimleri ve botları temizleyip kayıttakileri geri oluştur
            if (State.units != null && State.units.Count > 0 && SchoolCoreSystems.Instance != null)
            {
                var oldUnits = new System.Collections.Generic.List<SelectableUnit>(SelectableUnit.AllUnits);
                for (int i = 0; i < oldUnits.Count; i++)
                    if (oldUnits[i] != null) Destroy(oldUnits[i].gameObject);
                SelectableUnit.AllUnits.Clear();

                for (int i = 0; i < State.units.Count; i++)
                {
                    var su = State.units[i];
                    SchoolCoreSystems.Instance.SpawnUnitFreeForLoad(
                        (UnitRole)su.role, su.position, su.assignedFloor, su.isAutonomous, su.hasProfile ? su.janitorProfile : null);
                }
            }

            if (State.bots != null)
            {
                var oldBots = new System.Collections.Generic.List<CleanBotAgent>(CleanBotAgent.AllBots);
                for (int i = 0; i < oldBots.Count; i++)
                    if (oldBots[i] != null) Destroy(oldBots[i].gameObject);
                CleanBotAgent.AllBots.Clear();

                for (int i = 0; i < State.bots.Count; i++)
                {
                    var sb = State.bots[i];
                    CleanBotAgent bot = SchoolSkillTree.SpawnCleanBotOnFloor(sb.assignedFloor);
                    if (bot != null) bot.currentBattery = Mathf.Clamp(sb.battery, 10f, bot.maxBattery);
                }
            }

            SchoolProgressionTree.Instance?.RestoreFromSave(State.unlockedNodeIds, State.researchedPartIds);
            SchoolCalendarAndInspector.Instance?.RestoreInspectorState(
                State.inspectorPrimaryTrait, State.inspectorSecondaryTrait,
                State.inspectorPrimaryRumored, State.inspectorPrimaryConfirmed,
                State.inspectorSecondaryRumored, State.inspectorSecondaryConfirmed);
            SchoolCalendarAndInspector.Instance?.RestoreResolvedMilestones(State.resolvedMilestoneDays);

            if (SchoolFloorFocus.Instance != null)
                SchoolFloorFocus.Instance.SetActiveFloor(SchoolFloorFocus.Instance.CurrentFloorIndex);

            SchoolCoreSystems.Instance?.ShowBanner($"Kayıt yüklendi! (Gün {State.schoolYearDay}, {State.savedBudget} TL, {State.placedObjects.Count} obje)");
            return true;
        }
        catch (System.Exception ex)
        {
            SchoolCoreSystems.Instance?.ShowBanner("Kayıt yüklenirken hata oluştu!");
            Debug.LogError($"[YÜKLEME HATASI] {ex.Message}");
            return false;
        }
    }
}

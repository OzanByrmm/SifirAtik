using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameStateManager
{
    public static bool IsAnyFullscreenModalOpen
    {
        get
        {
            if (MainMenuAndTutorialUI.IsMainMenuOpen) return true;
            if (SchoolSkillTree.IsTreeWindowOpen) return true;
            if (CloudOverlayPanels.Instance != null && CloudOverlayPanels.Instance.IsAnyBlockingModalOpen) return true;
            if (ProgressionTreeCanvasUI.Instance != null && ProgressionTreeCanvasUI.Instance.IsOpen) return true;
            return false;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetStaticState()
    {
        Time.timeScale = 1f;

        RecyclingBin.ResetStaticState();
        WasteItem.ClearAllStaticState();

        WasteChute.AllChutes.Clear();
        WorkshopStation.AllWorkshops.Clear();
        SelectableUnit.AllUnits.Clear();
        StudentNPC.AllStudents.Clear();
        ActiveCleaningArea.AllAreas.Clear();
        CleanBotAgent.AllBots.Clear();
        WaterDispenserDevice.AllDispensers.Clear();
        SmartEcoVendingDevice.AllVendings.Clear();

        FloatingTextManager.ClearAll();
        SchoolSkillTree.IsTreeWindowOpen = false;
        BinPlacementManager.ResetStaticState();
        RTSUnitController.ResetStaticState();
        RTSUnitController.HasEverSelectedUnit = false;
        CloudOverlayPanels.HasOpenedCvModal = false;
        MainMenuAndTutorialUI.ResetStaticState();
    }

    public static void RestartCurrentScene()
    {
        ResetStaticState();
        Scene active = SceneManager.GetActiveScene();
        SceneManager.LoadScene(active.buildIndex);
    }
}

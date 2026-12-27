using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GameDatabase", menuName = "Sifir Atik/Game Database")]
public class GameDatabaseSO : ScriptableObject
{
    public List<TraitDefinitionSO> traits = new List<TraitDefinitionSO>();
    public List<StatusEffectSO> statusEffects = new List<StatusEffectSO>();
    public List<SchoolEventSO> events = new List<SchoolEventSO>();
    public List<ProgressionNodeSO> progressionNodes = new List<ProgressionNodeSO>();
    public List<DifficultyPresetSO> difficulties = new List<DifficultyPresetSO>();

    public TraitDefinitionSO GetTrait(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < traits.Count; i++)
        {
            if (traits[i] != null && traits[i].traitId == id)
                return traits[i];
        }
        return null;
    }

    public StatusEffectSO GetStatusEffect(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < statusEffects.Count; i++)
        {
            if (statusEffects[i] != null && statusEffects[i].effectId == id)
                return statusEffects[i];
        }
        return null;
    }

    public SchoolEventSO GetEvent(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < events.Count; i++)
        {
            if (events[i] != null && events[i].eventId == id)
                return events[i];
        }
        return null;
    }

    public ProgressionNodeSO GetProgressionNode(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < progressionNodes.Count; i++)
        {
            if (progressionNodes[i] != null && progressionNodes[i].nodeId == id)
                return progressionNodes[i];
        }
        return null;
    }

    public DifficultyPresetSO GetDifficulty(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < difficulties.Count; i++)
        {
            if (difficulties[i] != null && difficulties[i].presetId == id)
                return difficulties[i];
        }
        return null;
    }
}

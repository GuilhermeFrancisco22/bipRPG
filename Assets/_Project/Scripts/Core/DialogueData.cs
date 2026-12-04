using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DialogueData", menuName = "BipRPG/Dialogue")]
public class DialogueData : ScriptableObject
{
    [Header("Diálogo")]
    public string speakerName;
    [TextArea(2, 5)] public List<string> lines = new List<string>();

    [Header("Desbloqueio")]
    public bool unlocksLightPulse;
}

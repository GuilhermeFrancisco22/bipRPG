using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Credits", menuName = "BipRPG/Credits")]
public class CreditsData : ScriptableObject
{
    [System.Serializable]
    public class Section
    {
        public string title;
        [TextArea(1, 5)] public List<string> lines = new List<string>();
    }

    [Header("Seções")]
    public List<Section> sections = new List<Section>();
}

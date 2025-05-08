using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ZCharacterSelector : MonoBehaviour
{
    [Serializable]
    public class CharacterEntry
    {
        public string itemName;
        public GameObject[] characterObjects; // References to existing scene objects
    }

    [Header("Available Characters")]
    public CharacterEntry[] CharacterEntries;

    void Start()
    {
        string selectedName = PlayerPrefs.GetString("SelectedCharacterName", string.Empty);

        // Deactivate all characters
        foreach (var entry in CharacterEntries)
        {
            if (entry.characterObjects != null)
            {
                foreach (var obj in entry.characterObjects)
                {
                    if (obj != null)
                        obj.SetActive(false);
                }
            }
        }

        if (!string.IsNullOrEmpty(selectedName))
        {
            // Activate selected
            foreach (var entry in CharacterEntries)
            {
                if (entry.itemName == selectedName && entry.characterObjects != null)
                {
                    foreach (var obj in entry.characterObjects)
                    {
                        if (obj != null)
                            obj.SetActive(true);
                    }
                    Debug.Log($"Activated character objects for: {selectedName}");
                    break;
                }
            }
        }
        else
        {
            Debug.LogWarning("No character selected in Shop.");
        }
    }
}

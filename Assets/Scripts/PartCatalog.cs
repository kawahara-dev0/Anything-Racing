using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Anything Racing/Part Catalog")]
public sealed class PartCatalog : ScriptableObject
{
    [SerializeField] private string themeName;
    [SerializeField] private PartDefinition[] parts = Array.Empty<PartDefinition>();

    public string ThemeName => themeName;
    public IReadOnlyList<PartDefinition> Parts => parts;

    public void Validate()
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (PartDefinition part in parts)
        {
            if (part == null || string.IsNullOrWhiteSpace(part.ObjectId) || !ids.Add(part.ObjectId))
            {
                throw new InvalidOperationException($"Catalog '{name}' contains an empty part or an invalid or repeated object ID.");
            }
        }
    }

    public int IndexOf(string objectId)
    {
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] != null && string.Equals(parts[i].ObjectId, objectId, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }
}

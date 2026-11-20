using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates a WallCatalog from the prefabs in Prefabs/Level/Components, once. An existing catalog
/// is never rewritten: it is your data (colors, flags, hidden variants), and a scan of a folder
/// that moved or is empty would wipe its variant lists. Add new walls to the catalog by hand.
/// Prefabs inside a folder named "Source" are hidden: they are never offered in the palette.
/// </summary>
public static class DefaultWallCatalogFactory
{
    private const string Components = "Assets/_Game/Prefabs/Level/Components";
    public const string DefaultCatalogPath = "Assets/_Game/Scriptable Objects/LevelShowcase/WallCatalog.asset";

    [MenuItem("Tools/Level Workbench/Create Default Wall Catalog (only if missing)")]
    public static void CreateMenu()
    {
        Selection.activeObject = Create(DefaultCatalogPath);
    }

    /// <summary>Returns the catalog at the path, creating it from the folders only when there is none.</summary>
    public static WallCatalog Create(string assetPath)
    {
        var existing = AssetDatabase.LoadAssetAtPath<WallCatalog>(assetPath);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder(Components))
        {
            Debug.LogError($"Wall folder not found: {Components}. The catalog was not created.");
            return null;
        }

        var catalog = ScriptableObject.CreateInstance<WallCatalog>();
        foreach (var scanned in Scan())
            if (scanned.variants.Count > 0) catalog.kinds.Add(scanned);

        string folder = Path.GetDirectoryName(assetPath).Replace('\\', '/');
        LevelPrefabNaming.EnsureFolder(folder);
        AssetDatabase.CreateAsset(catalog, assetPath);
        AssetDatabase.SaveAssets();
        return catalog;
    }

    private static IEnumerable<WallKind> Scan()
    {
        yield return Kind("Wood wall", new Color(0.73f, 0.46f, 0.09f), true, Components + "/WoodWall/Walls", true);
        yield return Kind("Stone wall", new Color(0.53f, 0.53f, 0.50f), true, Components + "/StoneWall", false);
        yield return Kind("Bounce wall", new Color(0.11f, 0.62f, 0.46f), false, Components + "/BounceWall", false, "BounceWall-Default");
        yield return Kind("Moving wall", new Color(0.22f, 0.54f, 0.87f), false, Components + "/MovingWalls", false, null, true);
        var spikes = Kind("Spikes", new Color(0.85f, 0.35f, 0.19f), false, Components + "/Spikes", false);
        spikes.canFlip = true;
        yield return spikes;
        yield return Kind("Floor", new Color(0.39f, 0.60f, 0.13f), false, Components + "/Floor", false, null, true);

        var end = Kind("End wall", new Color(0.12f, 0.12f, 0.12f), true, Components + "/Checkpoint", false);
        end.isEndWall = true;
        yield return end;
    }

    private static WallKind Kind(string id, Color color, bool simple, string folder, bool recursive, string onlyName = null, bool topLevelOnly = false)
    {
        var kind = new WallKind { id = id, color = color, simple = simple };
        if (!AssetDatabase.IsValidFolder(folder)) return kind;

        var paths = AssetDatabase.FindAssets("t:Prefab", new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => onlyName == null || Path.GetFileNameWithoutExtension(p) == onlyName)
            .Where(p => !p.Contains("(Clear)"))
            .Where(p => !topLevelOnly || Path.GetDirectoryName(p).Replace('\\', '/') == folder)
            .OrderBy(p => p, new NaturalComparer())
            .ToList();

        foreach (string path in paths)
        {
            string parentName = Path.GetFileName(Path.GetDirectoryName(path));
            string name = Path.GetFileNameWithoutExtension(path);
            kind.variants.Add(new WallVariant
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path),
                length = ParseLength(parentName + " " + name),
                label = recursive ? parentName + " / " + name : name,
                hidden = IsSource(path)
            });
        }
        return kind;
    }

    // a prefab under a folder named "Source" is the original other walls are made from
    private static bool IsSource(string path) =>
        path.Replace('\\', '/').Split('/').Any(part => part == "Source");

    // "3 Bodies", "5 Peace Floor" -> 3, 5. Anything else has no length.
    private static int ParseLength(string text)
    {
        var m = Regex.Match(text, @"(\d+)\s*(Bod|Boud|Peace)");
        return m.Success ? int.Parse(m.Groups[1].Value) : 0;
    }

    private sealed class NaturalComparer : IComparer<string>
    {
        public int Compare(string a, string b) => EditorUtility.NaturalCompare(a, b);
    }
}

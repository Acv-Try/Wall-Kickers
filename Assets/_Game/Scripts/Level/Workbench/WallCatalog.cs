using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>The one turn a wall can be given when placed.</summary>
public enum WallRotation
{
    None,
    /// <summary>180 degrees around Y: a left/right mirror.</summary>
    MirrorY180,
    /// <summary>90 degrees around Z: a quarter turn in the level plane.</summary>
    RotateZ90
}

/// <summary>What a variant offers; KindDefault follows the kind's Can Flip setting.</summary>
public enum VariantRotation
{
    KindDefault,
    None,
    MirrorY180,
    RotateZ90
}

[Serializable]
public class WallVariant
{
    public GameObject prefab;
    [Tooltip("Number of body pieces (or any size label). 0 when the wall has no length.")]
    public int length;
    public string label;
    [Tooltip("Hidden variants never show in the workbench palette. Source walls other walls are made from are hidden.")]
    public bool hidden;
    [Tooltip("The turn this variant can be given when placed. Kind Default follows the kind's Can Flip setting.")]
    public VariantRotation rotation;
}

[Serializable]
public class WallKind
{
    public string id;
    public Color color = Color.white;
    [Tooltip("Simple walls are plain stand-and-jump walls. Only they take part in the jump reachability check.")]
    public bool simple = true;
    [Tooltip("The end wall is the level's last checkpoint. The workbench moves the template's end wall instead of adding a new one.")]
    public bool isEndWall;
    [Tooltip("Variants set to Kind Default can be rotated 180 degrees around Y (a left/right mirror) when placing.")]
    public bool canFlip;
    public List<WallVariant> variants = new List<WallVariant>();

    /// <summary>Variants the palette offers.</summary>
    public List<WallVariant> Visible => variants.Where(v => !v.hidden && v.prefab != null).ToList();

    /// <summary>The turn a variant of this kind can be given.</summary>
    public WallRotation RotationOf(WallVariant variant)
    {
        switch (variant != null ? variant.rotation : VariantRotation.KindDefault)
        {
            case VariantRotation.None: return WallRotation.None;
            case VariantRotation.MirrorY180: return WallRotation.MirrorY180;
            case VariantRotation.RotateZ90: return WallRotation.RotateZ90;
            default: return canFlip ? WallRotation.MirrorY180 : WallRotation.None;
        }
    }
}

/// <summary>
/// Everything the workbench can place: one kind per wall family with its color and prefab variants.
/// Adding a new wall type means adding an entry here, with no code change.
/// </summary>
[CreateAssetMenu(fileName = "WallCatalog", menuName = "Data/Wall Catalog")]
public class WallCatalog : ScriptableObject
{
    public List<WallKind> kinds = new List<WallKind>();

    public WallKind Find(string id)
    {
        foreach (var k in kinds)
            if (k.id == id) return k;
        return null;
    }

    /// <summary>The turn a placed wall of this kind and prefab can have.</summary>
    public WallRotation RotationFor(string kindId, GameObject prefab)
    {
        var kind = Find(kindId);
        if (kind == null) return WallRotation.None;
        return kind.RotationOf(kind.variants.FirstOrDefault(v => v.prefab == prefab));
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Size of a wall prefab and where its middle is relative to its root, in world units.
/// Used to center a wall on a tile no matter where the prefab's pivot is.
/// </summary>
public static class WallBounds
{
    private static readonly Dictionary<GameObject, (Vector2 center, Vector2 size)> cache = new();

    public static void Get(GameObject prefab, out Vector2 center, out Vector2 size)
    {
        if (prefab == null)
        {
            center = Vector2.zero;
            size = Vector2.one;
            return;
        }

        if (!cache.TryGetValue(prefab, out var value))
        {
            value = Compute(prefab);
            cache[prefab] = value;
        }
        center = value.center;
        size = value.size;
    }

    /// <summary>
    /// Moves a point given relative to the wall's root the way the wall's turn moves it:
    /// a 180 degree turn around Y mirrors x, a 90 degree turn around Z rotates the point.
    /// </summary>
    public static Vector2 Turn(Vector2 v, WallRotation rotation, bool turned)
    {
        if (!turned) return v;
        switch (rotation)
        {
            case WallRotation.MirrorY180: return new Vector2(-v.x, v.y);
            case WallRotation.RotateZ90: return new Vector2(-v.y, v.x);
            default: return v;
        }
    }

    /// <summary>A quarter turn swaps width and height; a mirror keeps the size.</summary>
    public static Vector2 TurnSize(Vector2 size, WallRotation rotation, bool turned) =>
        turned && rotation == WallRotation.RotateZ90 ? new Vector2(size.y, size.x) : size;

    /// <summary>The rotation to put on a wall root, on top of the prefab's own rotation.</summary>
    public static Quaternion TurnRotation(WallRotation rotation, bool turned)
    {
        if (!turned) return Quaternion.identity;
        switch (rotation)
        {
            case WallRotation.MirrorY180: return Quaternion.Euler(0f, 180f, 0f);
            case WallRotation.RotateZ90: return Quaternion.Euler(0f, 0f, 90f);
            default: return Quaternion.identity;
        }
    }

    /// <summary>Offset from the wall's root to its middle, after the wall's turn.</summary>
    public static Vector2 CenterOffset(GameObject prefab, WallRotation rotation, bool turned)
    {
        Get(prefab, out Vector2 center, out _);
        return Turn(center, rotation, turned);
    }

    /// <summary>The wall's width and height, after the wall's turn.</summary>
    public static Vector2 Size(GameObject prefab, WallRotation rotation, bool turned)
    {
        Get(prefab, out _, out Vector2 size);
        return TurnSize(size, rotation, turned);
    }

    /// <summary>Offset from a placed wall's root to its middle, with its own size and turn.</summary>
    public static Vector2 CenterOffset(WallPlacement p, WallRotation rotation)
    {
        Get(p.prefab, out Vector2 center, out _);
        return Turn(Vector2.Scale(center, p.Stretch), rotation, p.flipped);
    }

    /// <summary>A placed wall's width and height, with its own size and turn.</summary>
    public static Vector2 Size(WallPlacement p, WallRotation rotation)
    {
        Get(p.prefab, out _, out Vector2 size);
        return TurnSize(Vector2.Scale(size, p.Stretch), rotation, p.flipped);
    }

    public static void Clear()
    {
        cache.Clear();
        hazardCache.Clear();
    }

    private static readonly Dictionary<GameObject, List<(Vector2 center, Vector2 size)>> hazardCache = new();

    /// <summary>
    /// The danger zones of a wall (thorns and other kill triggers), as middle and size relative to the
    /// prefab root, in world units. A spike wall's solid part is small; this is the rest of what it covers.
    /// </summary>
    public static List<(Vector2 center, Vector2 size)> Hazards(GameObject prefab)
    {
        if (prefab == null) return new List<(Vector2, Vector2)>();
        if (hazardCache.TryGetValue(prefab, out var cached)) return cached;

        var list = new List<(Vector2 center, Vector2 size)>();
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            foreach (var c in instance.GetComponentsInChildren<Collider2D>())
            {
                if (!c.isTrigger || c.gameObject.tag != "Dead") continue;
                Bounds b = c.bounds;
                list.Add(((Vector2)(b.center - instance.transform.position), (Vector2)b.size));
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
        hazardCache[prefab] = list;
        return list;
    }

    private static (Vector2 center, Vector2 size) Compute(GameObject prefab)
    {
        if (prefab.TryGetComponent(out BoxCollider2D box))
        {
            Vector3 s = prefab.transform.localScale;
            var scale = new Vector2(Mathf.Abs(s.x), Mathf.Abs(s.y));
            return (Vector2.Scale(box.offset, scale), Vector2.Scale(box.size, scale));
        }

        // no root collider: measure the sprites in a throwaway preview scene
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            bool any = false;
            Bounds bounds = default;
            foreach (var r in instance.GetComponentsInChildren<Renderer>())
            {
                if (r.gameObject.tag == "Branch") continue;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (!any) return (Vector2.zero, Vector2.one);
            return ((Vector2)(bounds.center - instance.transform.position), (Vector2)bounds.size);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}

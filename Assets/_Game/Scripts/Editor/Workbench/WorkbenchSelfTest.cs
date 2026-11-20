using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Smoke test for the whole workbench pipeline: builds a throwaway level from a real LevelData
/// into a scratch folder, reports what came out, then deletes it. Run it after changing the
/// builder, the template or the catalog.
/// </summary>
public static class WorkbenchSelfTest
{
    private const string Folder = "Assets/_Game/Prefabs/Level/Levels/_WorkbenchSelfTest";

    [MenuItem("Tools/Level Workbench/Run Self Test")]
    public static void Run()
    {
        var sb = new StringBuilder("[Workbench self test]\n");
        ReachSmokeTest(sb);
        var wb = ScriptableObject.CreateInstance<LevelWorkbench>();
        try
        {
            wb.catalog = DefaultWallCatalogFactory.Create("Assets/_Game/Scriptable Objects/LevelShowcase/WallCatalog.asset");
            foreach (var k in wb.catalog.kinds)
                sb.AppendLine($"kind {k.id}: {k.Visible.Count} visible of {k.variants.Count} variants, simple={k.simple}, end={k.isEndWall}" +
                              (k.variants.Any(v => v.hidden) ? ", hidden: " + string.Join(", ", k.variants.Where(v => v.hidden).Select(v => v.prefab.name)) : ""));

            wb.source = AssetDatabase.LoadAssetAtPath<LevelData>("Assets/_Game/Scriptable Objects/LevelData/Levels/Level - 5.asset");
            wb.levelTemplate = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Level/Levels/Level_N -  Tamplate.prefab");
            wb.outputFolder = Folder;
            wb.levelName = "SelfTest";
            wb.overwrite = true;

            PlaceSampleWalls(wb);
            foreach (var m in WorkbenchValidator.Validate(wb)) sb.AppendLine($"validate {m.Severity}: {m.Text}");
            foreach (string line in LevelPrefabBuilder.Plan(wb)) sb.AppendLine("plan: " + line);

            var result = LevelPrefabBuilder.Build(wb);
            sb.AppendLine($"build: {result.Success} {result.Message}");
            if (result.Success) Inspect(result, wb, sb);
        }
        finally
        {
            AssetDatabase.DeleteAsset(Folder);
            Object.DestroyImmediate(wb);
        }
        Debug.Log(sb.ToString());
    }

    private static void ReachSmokeTest(StringBuilder sb)
    {
        var config = ScriptableObject.CreateInstance<PlayerMovementConfig>();
        JumpReachability.Box Wall(float x, float y) => new JumpReachability.Box { rect = new Rect(x - 0.2f, y - 3f, 0.4f, 6f), simple = true };
        var boxes = new System.Collections.Generic.List<JumpReachability.Box> { Wall(0f, 0f), Wall(3f, 4f), Wall(14f, 0f), Wall(0f, 30f) };
        var reach = JumpReachability.Compute(boxes, config, new Vector2(0.475f, 0.425f));
        sb.AppendLine($"reach test: 3 cells right + 4 up = {reach[0][1]} (expect true), 14 cells away = {reach[0][2]} (expect false), 30 cells up = {reach[0][3]} (expect false)");
        Object.DestroyImmediate(config);
    }

    private static readonly System.Collections.Generic.List<(string prefabName, Vector2 center, WallRotation rotation)> turnedWalls = new();

    private static void PlaceSampleWalls(LevelWorkbench wb)
    {
        var profile = ShaftAnalyzer.Profile(wb.source);
        var wood = wb.catalog.Find("Wood wall");
        var variant = wood.variants.First(v => v.length == 3);
        // tile placed walls still work...
        foreach (int row in new[] { 4, 9, 14, 20 })
            wb.placements.Add(new WallPlacement { cell = new Vector2Int(profile[row].MaxColumn, row), kindId = wood.id, prefab = variant.prefab });
        // ...and a free one sits at a position that is not on the grid
        wb.placements.Add(WallPlacement.Free(new Vector2(profile[26].MaxColumn + 0.37f, 26.2f), wood.id, variant.prefab));

        // turned spike walls: the collider middle must still land exactly where each was placed.
        // DeadlyThornsMiddle gets a quarter turn around Z, the other spike walls a mirror around Y
        var spikes = wb.catalog.Find("Spikes");
        turnedWalls.Clear();
        var middle = spikes.Visible.First(v => v.prefab.name == "DeadlyThornsMiddle");
        // prefer a wall with a root collider so the middle can be measured exactly, else any other spike wall
        var others = spikes.Visible.Where(v => v.prefab.name != "DeadlyThornsMiddle").ToList();
        var other = others.FirstOrDefault(v => v.prefab.GetComponent<BoxCollider2D>() != null) ?? others.First();
        foreach (var (variantToTurn, row) in new[] { (middle, 16), (other, 22) })
        {
            var center = new Vector2(profile[row].MaxColumn + 0.3f, row + 0.5f);
            turnedWalls.Add((variantToTurn.prefab.name, center, spikes.RotationOf(variantToTurn)));
            wb.placements.Add(WallPlacement.Free(center, spikes.id, variantToTurn.prefab, true));
        }

        // two moving walls, one placed reversed: the built level must carry the flag on the reversed one only
        var moving = wb.catalog.Find("Moving wall").Visible.First(v => WallMotion.IsMover(v.prefab));
        wb.placements.Add(WallPlacement.Free(new Vector2(profile[10].MaxColumn + 0.3f, 10.5f), "Moving wall", moving.prefab, false, true));
        wb.placements.Add(WallPlacement.Free(new Vector2(profile[19].MaxColumn + 0.3f, 19.5f), "Moving wall", moving.prefab, false, false));

        var end = wb.catalog.kinds.First(k => k.isEndWall);
        int top = ShaftAnalyzer.Markers(wb.source).TopRow;
        wb.placements.Add(new WallPlacement { cell = new Vector2Int(profile[top - 3].MaxColumn, top - 3), kindId = end.id, prefab = end.variants[0].prefab });
    }

    private static void Inspect(LevelBuildResult result, LevelWorkbench wb, StringBuilder sb)
    {
        var prefab = result.Prefab;
        var level = prefab.GetComponent<Level>();
        sb.AppendLine($"prefab type: {PrefabUtility.GetPrefabAssetType(prefab)} (Regular means standalone, not a variant)");
        sb.AppendLine($"levelData: {(level.levelData != null ? level.levelData.name : "null")}, margins {level.CheckpointBottomMargin}/{level.CheckpointTopMargin}");
        sb.AppendLine($"bottom marker y {level.BottomMarker.position.y:F2}, top marker y {level.TopMarker.position.y:F2}, end wall {level.LevelCheckpoint.transform.position}");
        sb.AppendLine($"first wall: {(level.FirstWall != null ? level.FirstWall.name + " at " + level.FirstWall.transform.position : "none")}");

        var cps = LevelCheckpointPlacer.FindScoreCheckpoints(level);
        sb.AppendLine($"score checkpoints ({cps.Length}): " + string.Join(", ", cps.Select(c => c.transform.position.y.ToString("F1") + "@x" + c.transform.position.x.ToString("F1"))));

        var walls = prefab.transform.Find("Walls");
        sb.AppendLine($"walls under 'Walls': {walls.childCount} (incl. the end wall), wall positions: " +
                      string.Join(" ", Enumerable.Range(0, walls.childCount).Select(i => walls.GetChild(i).position).Select(p => $"({p.x:F2},{p.y:F2})")));

        foreach (var turned in turnedWalls)
        {
            Transform child = walls.Cast<Transform>().FirstOrDefault(t => t.name == turned.prefabName);
            if (child == null) { sb.AppendLine($"turned wall {turned.prefabName}: NOT FOUND in the built prefab"); continue; }
            Vector3 c = child.TryGetComponent(out BoxCollider2D box) ? child.TransformPoint(box.offset) : child.position;
            Vector3 e = child.eulerAngles;
            sb.AppendLine($"turned wall {child.name} ({turned.rotation}): rotation ({e.x:F0},{e.y:F0},{e.z:F0}), collider middle ({c.x:F2},{c.y:F2}), placed at ({turned.center.x:F2},{turned.center.y:F2})");
        }

        foreach (Transform wall in walls)
            foreach (var mover in wall.GetComponentsInChildren<IReversibleMover>(true))
                sb.AppendLine($"moving wall {wall.name} at y {wall.position.y:F1}: reversed={mover.Reversed} (expect true only for the lower one)");

        var cams = prefab.GetComponentsInChildren<CheckPointCamera>(true).Where(c => c.GetComponentsInChildren<CheckPointCamera>(true).Length == 1).ToArray();
        sb.AppendLine($"camera checkpoints: {cams.Count(c => c.gameObject.activeSelf)} active of {cams.Length}");
        sb.AppendLine($"nested prefab instances kept: {prefab.GetComponentsInChildren<Transform>(true).Count(t => PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject))}");
    }
}

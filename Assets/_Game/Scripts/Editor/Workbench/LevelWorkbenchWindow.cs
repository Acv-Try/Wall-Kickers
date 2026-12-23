using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The level workbench window: pick a wall and click anywhere to place it, drag to move it,
/// then make the prefab. All data lives in the LevelWorkbench asset, so undo and redo are
/// ordinary Unity undo. This class only draws and handles input.
/// </summary>
public class LevelWorkbenchWindow : EditorWindow
{
    private enum Tool { Place, Select, Erase }
    private enum Page { Walls, Camera }

    private const float Pad = 24f;
    // both side columns keep these widths whatever they show; long texts wrap inside them
    private const float PaletteWidth = 260f;
    private const float PanelWidth = 340f;
    private const float MinGridWidth = 300f;
    private const float DefaultNudge = 0.05f;

    private static readonly string[] SnapLabels = { "Free", "0.05", "0.1", "0.25", "0.5", "Tile center" };
    private static readonly float[] SnapValues = { 0f, 0.05f, 0.1f, 0.25f, 0.5f, -1f };

    private LevelWorkbench wb;
    private SerializedObject so;

    private Vector2 gridScroll, paletteScroll, panelScroll;
    private float zoom = 18f;
    private Tool tool = Tool.Place;
    private int snapIndex;
    private int kindIndex;
    private int lengthIndex;
    private int variantIndex;
    private int selected = -1;
    private int dragIndex = -1;
    private Vector2 dragGrab;
    private bool flipNext; // new walls whose variant can turn are placed turned (mirrored or quarter turn)
    private bool reverseNext; // new moving walls start from the far end of their path
    private bool showCheckpoints = true, showCamera = true, showScreenshot = true, showPlan = true, showWalls = true, showPaths = true;
    private Vector2 viewSize;
    private Page page = Page.Walls;
    private Vector2 cameraPageScroll;

    private List<ValidationMessage> messages;
    private List<string> plan;
    private string resultMessage;
    private GameObject lastPrefab;

    [MenuItem("Tools/Level Workbench/Open Window")]
    public static void Open() => GetWindow<LevelWorkbenchWindow>("Level Workbench").Show();

    private struct Columns { public Rect Palette, Grid, Panel; }

    // the three columns of the Walls page, worked out from the window's size alone, never from their content
    private Columns WallsColumns()
    {
        float top = EditorStyles.toolbar.fixedHeight;
        float height = Mathf.Max(0f, position.height - top);
        float grid = Mathf.Max(MinGridWidth, position.width - PaletteWidth - PanelWidth);
        return new Columns
        {
            Palette = new Rect(0f, top, PaletteWidth, height),
            Grid = new Rect(PaletteWidth, top, grid, height),
            Panel = new Rect(PaletteWidth + grid, top, PanelWidth, height)
        };
    }

    private void OnEnable()
    {
        wantsMouseMove = true;
        minSize = new Vector2(PaletteWidth + MinGridWidth + PanelWidth, 400f);
        Undo.undoRedoPerformed += OnUndoRedo;
        if (wb == null && Selection.activeObject is LevelWorkbench picked) SetWorkbench(picked);
    }

    private void OnDisable() => Undo.undoRedoPerformed -= OnUndoRedo;

    private void OnUndoRedo()
    {
        so?.Update();
        selected = -1;
        Invalidate();
        Repaint();
    }

    private void Invalidate()
    {
        messages = null;
        plan = null;
    }

    private void SetWorkbench(LevelWorkbench value)
    {
        wb = value;
        so = wb != null ? new SerializedObject(wb) : null;
        selected = -1;
        dragIndex = -1;
        Invalidate();
        resultMessage = null;
    }

    #region Layout
    private void OnGUI()
    {
        // before anything is drawn, so the clicked control sees the layout it will keep
        if (wb != null && page == Page.Walls) DropSelectionOnOutsideClick(Event.current);

        DrawToolbar();
        if (wb == null)
        {
            EditorGUILayout.HelpBox("Pick a Level Workbench asset or create a new one.", MessageType.Info);
            return;
        }
        if (so == null) so = new SerializedObject(wb); // a script recompile drops this field while wb survives
        so.Update();

        if (page == Page.Walls)
        {
            HandleKeys(Event.current);
            Columns columns = WallsColumns();
            DrawColumn(columns.Palette, ref paletteScroll, DrawPalette);
            DrawGrid(columns.Grid);
            DrawColumn(columns.Panel, ref panelScroll, DrawPanel);
        }
        else
        {
            DrawCameraPage();
        }
    }

    // an area with a given rectangle cannot be pushed wider by what is inside it; it only scrolls down
    private static void DrawColumn(Rect rect, ref Vector2 scroll, System.Action content)
    {
        GUILayout.BeginArea(rect);
        scroll = GUILayout.BeginScrollView(scroll, false, true, GUIStyle.none, GUI.skin.verticalScrollbar); // bar always there, so nothing narrows when it is needed
        content();
        GUILayout.EndScrollView();
        GUILayout.EndArea();
        EditorGUIUtility.labelWidth = 0f; // each column sets its own
    }

    // the selected wall stays selected only while working on it: in the grid, or in the wall column where
    // its values are edited. A click anywhere else lets it go, so keys typed there never reach the wall.
    private void DropSelectionOnOutsideClick(Event e)
    {
        if (e.type != EventType.MouseDown || selected < 0) return;

        Columns columns = WallsColumns();
        if (columns.Palette.Contains(e.mousePosition) || columns.Grid.Contains(e.mousePosition)) return;

        selected = -1;
        dragIndex = -1;
        Repaint();
    }

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        var picked = (LevelWorkbench)EditorGUILayout.ObjectField(wb, typeof(LevelWorkbench), false, GUILayout.Width(220));
        if (picked != wb) SetWorkbench(picked);

        if (GUILayout.Button("New", EditorStyles.toolbarButton, GUILayout.Width(40))) CreateWorkbench();

        GUILayout.Space(12);
        if (GUILayout.Toggle(page == Page.Walls, "Walls", EditorStyles.toolbarButton, GUILayout.Width(50))) page = Page.Walls;
        if (GUILayout.Toggle(page == Page.Camera, "Camera", EditorStyles.toolbarButton, GUILayout.Width(55))) page = Page.Camera;

        GUILayout.Space(8);
        if (GUILayout.Button("Undo", EditorStyles.toolbarButton, GUILayout.Width(44))) Undo.PerformUndo();
        if (GUILayout.Button("Redo", EditorStyles.toolbarButton, GUILayout.Width(44))) Undo.PerformRedo();

        GUILayout.Space(8);
        GUILayout.Label("Zoom", GUILayout.Width(36));
        zoom = GUILayout.HorizontalSlider(zoom, 6f, 48f, GUILayout.Width(110));

        GUILayout.Space(8);
        GUILayout.Label("Snap", GUILayout.Width(32));
        snapIndex = EditorGUILayout.Popup(snapIndex, SnapLabels, EditorStyles.toolbarPopup, GUILayout.Width(90));

        GUILayout.FlexibleSpace();
        if (page == Page.Walls)
        {
            showWalls = GUILayout.Toggle(showWalls, "Show walls", EditorStyles.toolbarButton);
            showCheckpoints = GUILayout.Toggle(showCheckpoints, "Checkpoints", EditorStyles.toolbarButton);
            showCamera = GUILayout.Toggle(showCamera, "Camera boxes", EditorStyles.toolbarButton);
            showPaths = GUILayout.Toggle(showPaths, "Moving paths", EditorStyles.toolbarButton);
            showScreenshot = GUILayout.Toggle(showScreenshot, "Screenshot", EditorStyles.toolbarButton);
        }
        EditorGUILayout.EndHorizontal();
    }

    #region Camera page
    private const float CameraMapPixelsPerRow = 10f;
    private const float CameraMapWidth = 700f;

    // the old LevelShowcase experience, brought into the workbench: settings and a live mini-map,
    // kept apart from the wall grid so tuning the shaft heuristic never gets mixed up with placing walls
    private void DrawCameraPage()
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.BeginVertical(GUILayout.Width(PanelWidth));
        GUILayout.Label("Camera checkpoints", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(so.FindProperty("includeCameraCheckpoints"));
        if (wb.includeCameraCheckpoints)
            EditorGUILayout.PropertyField(so.FindProperty("cameraSettings"), true);

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "These settings only decide the in-between camera checkpoints. The level's last one always " +
            "sits at the level's end, no matter what is set here.",
            MessageType.None);

        if (wb.source != null)
        {
            int suggested = ShaftAnalyzer.Suggest(ShaftAnalyzer.Profile(wb.source), wb.cameraSettings).Count;
            int slots = CameraCheckpointSlots(wb);
            EditorGUILayout.HelpBox(
                slots == 0
                    ? $"{suggested} camera checkpoints suggested. Assign a level template on the Walls page to see how many slots it has."
                    : $"{suggested} camera checkpoints suggested, {slots} slots in the template" +
                      (suggested > slots ? $" — {suggested - slots} will be dropped." : suggested < slots ? $" — {slots - suggested} will be switched off." : "."),
                suggested > slots && slots > 0 ? MessageType.Warning : MessageType.Info);
        }

        EditorGUILayout.EndVertical();

        DrawCameraMiniMap();
        EditorGUILayout.EndHorizontal();

        so.ApplyModifiedProperties();
    }

    private void DrawCameraMiniMap()
    {
        EditorGUILayout.BeginVertical();
        if (wb.source == null)
        {
            EditorGUILayout.HelpBox("Assign a LevelData source on the Walls page.", MessageType.Info);
            EditorGUILayout.EndVertical();
            return;
        }

        ShaftRow[] profile = ShaftAnalyzer.Profile(wb.source);
        var suggestions = ShaftAnalyzer.Suggest(profile, wb.cameraSettings);
        if (profile.Length == 0)
        {
            EditorGUILayout.EndVertical();
            return;
        }

        GUILayout.Label($"Mini-map: {profile.Length} rows, {suggestions.Count} camera checkpoints", EditorStyles.boldLabel);

        float height = profile.Length * CameraMapPixelsPerRow;
        float columns = Mathf.Max(1, wb.source.columns);
        float cellPx = CameraMapWidth / columns;

        Rect area = GUILayoutUtility.GetRect(CameraMapWidth, 0f, GUILayout.ExpandHeight(true));
        var scrollView = new Rect(0, 0, CameraMapWidth, height);
        cameraPageScroll = GUI.BeginScrollView(area, cameraPageScroll, scrollView);

        EditorGUI.DrawRect(scrollView, new Color(0.12f, 0.12f, 0.12f));
        foreach (ShaftRow row in profile)
        {
            if (!row.HasBush) continue;
            float y = height - (row.Row + 1) * CameraMapPixelsPerRow;
            EditorGUI.DrawRect(new Rect(row.MinColumn * cellPx, y, row.Width * cellPx, CameraMapPixelsPerRow), new Color(0.25f, 0.65f, 0.25f));
        }

        Handles.BeginGUI();
        for (int i = 0; i < suggestions.Count; i++)
        {
            var s = suggestions[i];
            bool isEnd = s.reason == "level end";
            float y = height - s.centerY * CameraMapPixelsPerRow;
            var box = new Rect((s.centerX - s.halfWidth) * cellPx, y - 4f, s.halfWidth * 2f * cellPx, 8f);
            Color line = isEnd ? Color.yellow : Color.cyan;
            Handles.DrawSolidRectangleWithOutline(box, new Color(line.r, line.g, line.b, 0.15f), line);
        }
        Handles.EndGUI();

        GUI.EndScrollView();

        EditorGUILayout.LabelField("Row  Reason", EditorStyles.miniBoldLabel);
        foreach (var s in suggestions)
            EditorGUILayout.LabelField($"{s.row}", s.reason == "level end" ? "level end (always)" : s.reason, EditorStyles.miniLabel);

        EditorGUILayout.EndVertical();
    }
    #endregion

    private void CreateWorkbench()
    {
        string path = EditorUtility.SaveFilePanelInProject("New level workbench", "LevelWorkbench", "asset",
            "Choose where to save the workbench.", "Assets/_Game/Scriptable Objects/LevelShowcase");
        if (string.IsNullOrEmpty(path)) return;

        var created = CreateInstance<LevelWorkbench>();
        created.catalog = AssetDatabase.LoadAssetAtPath<WallCatalog>(DefaultWallCatalogFactory.DefaultCatalogPath)
                          ?? DefaultWallCatalogFactory.Create(DefaultWallCatalogFactory.DefaultCatalogPath);
        created.levelTemplate = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Level/Levels/Level_N -  Tamplate.prefab");
        AssetDatabase.CreateAsset(created, path);
        AssetDatabase.SaveAssets();
        SetWorkbench(created);
    }
    #endregion

    #region Palette
    private WallKind CurrentKind =>
        wb.catalog != null && kindIndex >= 0 && kindIndex < wb.catalog.kinds.Count ? wb.catalog.kinds[kindIndex] : null;

    private WallVariant CurrentVariant
    {
        get
        {
            var kind = CurrentKind;
            if (kind == null) return null;
            var visible = kind.Visible;
            if (visible.Count == 0) return null;
            var lengths = Lengths(visible);
            int length = lengths[Mathf.Clamp(lengthIndex, 0, lengths.Count - 1)];
            var options = visible.Where(v => v.length == length).ToList();
            return options[Mathf.Clamp(variantIndex, 0, options.Count - 1)];
        }
    }

    private static List<int> Lengths(List<WallVariant> variants) => variants.Select(v => v.length).Distinct().OrderBy(l => l).ToList();

    private void DrawPalette()
    {
        EditorGUIUtility.labelWidth = 80f;
        GUILayout.Label("Wall", EditorStyles.boldLabel);

        if (wb.catalog == null)
        {
            EditorGUILayout.HelpBox("Assign a wall catalog on the right.", MessageType.Warning);
            return;
        }

        for (int i = 0; i < wb.catalog.kinds.Count; i++)
        {
            var kind = wb.catalog.kinds[i];
            if (kind.Visible.Count == 0) continue;

            Rect row = GUILayoutUtility.GetRect(0f, 22f, GUILayout.ExpandWidth(true));
            bool on = tool == Tool.Place && kindIndex == i;
            if (GUI.Toggle(row, on, "      " + kind.id, "Button") && !on)
            {
                kindIndex = i;
                tool = Tool.Place;
                lengthIndex = 0;
                variantIndex = 0;
            }
            EditorGUI.DrawRect(new Rect(row.x + 6f, row.y + 5f, 12f, 12f), kind.color);
        }

        GUILayout.Space(4);
        if (GUILayout.Toggle(tool == Tool.Select, "Select / move", "Button")) tool = Tool.Select;
        else if (tool == Tool.Select) tool = Tool.Place;
        if (GUILayout.Toggle(tool == Tool.Erase, "Erase", "Button")) tool = Tool.Erase;
        else if (tool == Tool.Erase) tool = Tool.Place;

        DrawVariantPickers();
        DrawSelected();

        GUILayout.Space(8);
        EditorGUILayout.HelpBox(
            "Place: click anywhere, hold Alt to ignore snap.\nSelect: drag a wall, arrows nudge (Shift x10), Delete removes.\nRight-click removes. Ctrl + wheel zooms.",
            MessageType.None);
    }

    private void DrawVariantPickers()
    {
        var current = CurrentKind;
        if (tool != Tool.Place || current == null) return;
        var visible = current.Visible;
        if (visible.Count == 0) return;

        GUILayout.Space(8);
        var lengths = Lengths(visible);
        if (lengths.Count > 1)
        {
            lengthIndex = EditorGUILayout.Popup("Length", Mathf.Clamp(lengthIndex, 0, lengths.Count - 1),
                lengths.Select(l => l == 0 ? "-" : l + " cells").ToArray());
        }

        int length = lengths[Mathf.Clamp(lengthIndex, 0, lengths.Count - 1)];
        var options = visible.Where(v => v.length == length).ToList();
        variantIndex = options.Count > 1
            ? EditorGUILayout.Popup("Variant", Mathf.Clamp(variantIndex, 0, options.Count - 1), options.Select(v => v.label).ToArray())
            : 0;

        var rotation = CurrentRotation;
        if (rotation != WallRotation.None)
            flipNext = EditorGUILayout.ToggleLeft(TurnLabel(rotation), flipNext);

        var currentPrefab = CurrentVariant != null ? CurrentVariant.prefab : null;
        if (WallMotion.IsMover(currentPrefab) && DirectionButton(currentPrefab, rotation, flipNext && rotation != WallRotation.None, reverseNext))
            reverseNext = !reverseNext;
    }

    // one button that shows which way the moving wall goes and reverses it when clicked
    private static bool DirectionButton(GameObject prefab, WallRotation rotation, bool turned, bool reversed) =>
        GUILayout.Button($"Moves: {WallMotion.Describe(prefab, rotation, turned, reversed)}\n(click or press R to reverse)", GUILayout.Height(36f));

    private WallRotation RotationOf(WallPlacement p) =>
        wb.catalog != null ? wb.catalog.RotationFor(p.kindId, p.prefab) : WallRotation.None;

    private WallRotation CurrentRotation
    {
        get
        {
            var kind = CurrentKind;
            return kind != null ? kind.RotationOf(CurrentVariant) : WallRotation.None;
        }
    }

    private static string TurnLabel(WallRotation rotation) =>
        rotation == WallRotation.RotateZ90 ? "Rotate 90° on Z  [F]" : "Mirror: rotate 180° on Y  [F]";

    private void DrawSelected()
    {
        if (selected < 0 || selected >= wb.placements.Count) return;

        var p = wb.placements[selected];
        GUILayout.Space(10);
        GUILayout.Label("Selected wall", EditorStyles.boldLabel);
        GUILayout.Label($"{p.kindId} ({(p.prefab != null ? p.prefab.name : "missing")})", EditorStyles.wordWrappedMiniLabel);

        Vector2 cs = wb.cellSize;
        Vector2 cells = CenterCells(p, cs);
        EditorGUI.BeginChangeCheck();
        Vector2 edited = EditorGUILayout.Vector2Field("Position (cells)", cells);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(wb, "Move wall");
            SetCenter(selected, edited, cs);
            Dirty();
        }

        EditorGUI.BeginChangeCheck();
        Vector2 stretch = EditorGUILayout.Vector2Field("Size (x prefab)", p.Stretch);
        if (EditorGUI.EndChangeCheck()) SetStretch(selected, stretch);

        var selectedRotation = RotationOf(p);
        if (selectedRotation != WallRotation.None)
        {
            EditorGUI.BeginChangeCheck();
            bool turned = EditorGUILayout.ToggleLeft(TurnLabel(selectedRotation), p.flipped);
            if (EditorGUI.EndChangeCheck()) SetFlipped(selected, turned);
        }

        if (WallMotion.IsMover(p.prefab) && DirectionButton(p.prefab, selectedRotation, p.flipped && selectedRotation != WallRotation.None, p.reversed))
            SetReversed(selected, !p.reversed);

        if (GUILayout.Button("Delete wall"))
        {
            Undo.RecordObject(wb, "Delete wall");
            wb.placements.RemoveAt(selected);
            selected = -1;
            Touch();
        }
    }
    #endregion

    #region Placement helpers
    private static Vector2 CenterCells(WallPlacement p, Vector2 cs)
    {
        Vector2 c = p.Center(cs);
        return new Vector2(c.x / cs.x, c.y / cs.y);
    }

    private void SetCenter(int index, Vector2 cells, Vector2 cs)
    {
        var p = wb.placements[index];
        p.free = true;
        p.position = new Vector2(cells.x * cs.x, cells.y * cs.y);
        wb.placements[index] = p;
    }

    private void SetStretch(int index, Vector2 stretch)
    {
        Undo.RecordObject(wb, "Resize wall");
        var p = wb.placements[index];
        p.stretch = stretch;
        wb.placements[index] = p;
        Dirty();
    }

    private void SetFlipped(int index, bool flipped)
    {
        Undo.RecordObject(wb, "Mirror wall");
        var p = wb.placements[index];
        p.flipped = flipped;
        wb.placements[index] = p;
        Dirty();
    }

    private void SetReversed(int index, bool reversed)
    {
        Undo.RecordObject(wb, "Reverse wall direction");
        var p = wb.placements[index];
        p.reversed = reversed;
        wb.placements[index] = p;
        Dirty();
    }

    private Vector2 Snap(Vector2 cells, bool ignore)
    {
        float s = SnapValues[Mathf.Clamp(snapIndex, 0, SnapValues.Length - 1)];
        if (ignore || s == 0f) return cells;
        if (s < 0f) return new Vector2(Mathf.Floor(cells.x) + 0.5f, Mathf.Floor(cells.y) + 0.5f);
        return new Vector2(Mathf.Round(cells.x / s) * s, Mathf.Round(cells.y / s) * s);
    }

    private Rect CellRect(WallPlacement p, Vector2 cs)
    {
        Vector2 size = WallBounds.Size(p, RotationOf(p)); // a quarter turn swaps width and height
        Vector2 c = CenterCells(p, cs);
        float w = size.x / cs.x, h = size.y / cs.y;
        return new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h);
    }

    private int HitTest(Vector2 cells, Vector2 cs)
    {
        for (int i = wb.placements.Count - 1; i >= 0; i--)
        {
            var p = wb.placements[i];
            if (p.prefab != null && CellRect(p, cs).Contains(cells)) return i;
        }
        return -1;
    }

    private void Place(Vector2 cells, Vector2 cs)
    {
        var kind = CurrentKind;
        var variant = CurrentVariant;
        if (kind == null || variant == null || variant.prefab == null) return;

        Undo.RecordObject(wb, "Place wall");
        if (kind.isEndWall)
            wb.placements.RemoveAll(p => wb.catalog.Find(p.kindId) is WallKind k && k.isEndWall);

        wb.placements.Add(WallPlacement.Free(new Vector2(cells.x * cs.x, cells.y * cs.y), kind.id, variant.prefab, kind.RotationOf(variant) != WallRotation.None && flipNext, reverseNext && WallMotion.IsMover(variant.prefab)));
        selected = wb.placements.Count - 1;
        Touch();
    }

    private void Erase(Vector2 cells, Vector2 cs)
    {
        int hit = HitTest(cells, cs);
        if (hit < 0) return;

        Undo.RecordObject(wb, "Erase wall");
        wb.placements.RemoveAt(hit);
        selected = -1;
        Touch();
    }

    // a change that keeps the selection (moving a wall)
    private void Dirty()
    {
        EditorUtility.SetDirty(wb);
        so.Update();
        Invalidate();
        Repaint();
    }

    // a change to the list itself
    private void Touch()
    {
        if (selected >= wb.placements.Count) selected = -1;
        Dirty();
    }

    private void HandleKeys(Event e)
    {
        // keys typed into a text or number field belong to that field, not to the wall
        if (e.type != EventType.KeyDown || EditorGUIUtility.editingTextField) return;

        // F turns the selected wall, or the next one placed, when its variant allows a turn
        if (e.keyCode == KeyCode.F)
        {
            if (selected >= 0 && selected < wb.placements.Count)
            {
                if (RotationOf(wb.placements[selected]) != WallRotation.None)
                {
                    SetFlipped(selected, !wb.placements[selected].flipped);
                    e.Use();
                }
            }
            else if (tool == Tool.Place && CurrentRotation != WallRotation.None)
            {
                flipNext = !flipNext;
                Repaint();
                e.Use();
            }
            return;
        }

        // R reverses the direction of the selected moving wall, or of the next one placed
        if (e.keyCode == KeyCode.R)
        {
            if (selected >= 0 && selected < wb.placements.Count)
            {
                if (WallMotion.IsMover(wb.placements[selected].prefab))
                {
                    SetReversed(selected, !wb.placements[selected].reversed);
                    e.Use();
                }
            }
            else if (tool == Tool.Place && CurrentVariant != null && WallMotion.IsMover(CurrentVariant.prefab))
            {
                reverseNext = !reverseNext;
                Repaint();
                e.Use();
            }
            return;
        }

        if (selected < 0 || selected >= wb.placements.Count) return;

        float step = SnapValues[snapIndex] > 0f ? SnapValues[snapIndex] : DefaultNudge;
        if (e.shift) step *= 10f;

        Vector2 move = e.keyCode switch
        {
            KeyCode.LeftArrow => Vector2.left * step,
            KeyCode.RightArrow => Vector2.right * step,
            KeyCode.UpArrow => Vector2.up * step,
            KeyCode.DownArrow => Vector2.down * step,
            _ => Vector2.zero
        };

        if (move != Vector2.zero)
        {
            Undo.RecordObject(wb, "Nudge wall");
            SetCenter(selected, CenterCells(wb.placements[selected], wb.cellSize) + move, wb.cellSize);
            Dirty();
            e.Use();
        }
        else if (e.keyCode == KeyCode.Delete || e.keyCode == KeyCode.Backspace)
        {
            Undo.RecordObject(wb, "Delete wall");
            wb.placements.RemoveAt(selected);
            selected = -1;
            Touch();
            e.Use();
        }
    }
    #endregion

    #region Grid
    private void DrawGrid(Rect view)
    {
        if (wb.source == null || wb.source.board == null || wb.source.rows <= 0)
        {
            GUI.Label(view, "Assign a LevelData source on the right.", EditorStyles.centeredGreyMiniLabel);
            return;
        }

        int cols = wb.source.columns, rows = wb.source.rows;
        Vector2 cs = wb.cellSize;
        if (view.width > 1f) viewSize = view.size;
        Rect area = GridArea(cols, rows, cs);
        var content = new Rect(0, 0, area.width * zoom + Pad * 2f, area.height * zoom + Pad * 2f);

        Event e = Event.current;
        if (e.type == EventType.ScrollWheel && e.control && view.Contains(e.mousePosition))
        {
            zoom = Mathf.Clamp(zoom - e.delta.y * 0.8f, 6f, 48f);
            e.Use();
            Repaint();
        }

        gridScroll = GUI.BeginScrollView(view, gridScroll, content);

        Vector2 P(float cx, float cy) => new Vector2(Pad + (cx - area.xMin) * zoom, Pad + (area.yMax - cy) * zoom);

        EditorGUI.DrawRect(content, new Color(0.09f, 0.09f, 0.10f));
        Vector2 boardTopLeft = P(0, rows);
        var boardRect = new Rect(boardTopLeft.x, boardTopLeft.y, cols * zoom, rows * zoom);
        EditorGUI.DrawRect(boardRect, new Color(0.13f, 0.13f, 0.14f));
        DrawScreenshot(P, cs);
        DrawBush(P, cols, rows);
        DrawLines(P, cols, cs);
        DrawCameraBoxes(P);
        Handles.BeginGUI();
        Handles.DrawSolidRectangleWithOutline(boardRect, Color.clear, new Color(1f, 1f, 1f, 0.35f));
        Handles.EndGUI();
        if (showWalls) DrawWalls(P, cs);

        HandleMouse(e, P, view, cols, rows, cs, area);

        GUI.EndScrollView();
    }

    private void DrawScreenshot(System.Func<float, float, Vector2> P, Vector2 cs)
    {
        if (!showScreenshot || wb.screenshot == null) return;

        float heightUnits = 2f * wb.orthographicSize * wb.screenshotScale;
        float widthUnits = heightUnits * wb.screenshot.width / wb.screenshot.height;
        float hCells = heightUnits / cs.y, wCells = widthUnits / cs.x;
        float offX = wb.screenshotOffset.x / cs.x, offY = wb.screenshotOffset.y / cs.y;

        Vector2 topLeft = P(offX, offY + hCells);
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, wb.screenshotAlpha);
        GUI.DrawTexture(new Rect(topLeft.x, topLeft.y, wCells * zoom, hCells * zoom), wb.screenshot, ScaleMode.StretchToFill);
        GUI.color = old;
    }

    private void DrawBush(System.Func<float, float, Vector2> P, int cols, int rows)
    {
        bool overShot = showScreenshot && wb.screenshot != null;
        var bush = new Color(0.39f, 0.60f, 0.13f, overShot ? 0.45f : 0.9f);

        for (int r = 0; r < rows; r++)
        {
            var cells = wb.source.board[r]?.column;
            if (cells == null) continue;

            int c = 0;
            while (c < cells.Length)
            {
                if (cells[c].type != LevelData.WallType.G) { c++; continue; }
                int start = c;
                while (c < cells.Length && cells[c].type == LevelData.WallType.G) c++;
                Vector2 p = P(start, r + 1);
                EditorGUI.DrawRect(new Rect(p.x, p.y, (c - start) * zoom, zoom), bush);
            }
        }

        if (zoom < 12f) return;
        var line = new Color(1f, 1f, 1f, 0.06f);
        for (int c = 0; c <= cols; c++) { Vector2 p = P(c, rows); EditorGUI.DrawRect(new Rect(p.x, p.y, 1f, rows * zoom), line); }
        for (int r = 0; r <= rows; r++) { Vector2 p = P(0, r); EditorGUI.DrawRect(new Rect(p.x, p.y, cols * zoom, 1f), line); }
    }

    private void DrawLines(System.Func<float, float, Vector2> P, int cols, Vector2 cs)
    {
        if (!showCheckpoints || wb.levelTemplate == null || !wb.levelTemplate.TryGetComponent(out Level level)) return;

        var data = BuildData.Create(wb);
        if (!data.Markers.Valid) return;

        float ToCellsY(float localY) => (localY + data.Offset.y) / cs.y;

        int count = LevelCheckpointPlacer.FindScoreCheckpoints(level).Length;
        float[] heights = CheckpointSpacing.Heights(data.BottomMarkerY, data.EndWallRootY, wb.checkpointBottomMargin, wb.checkpointTopMargin, count);
        foreach (float y in heights)
        {
            Vector2 p = P(0, ToCellsY(y));
            EditorGUI.DrawRect(new Rect(p.x, p.y - 1f, cols * zoom, 2f), new Color(0.93f, 0.62f, 0.15f, 0.9f));
        }

        foreach (float y in new[] { data.BottomMarkerY, data.TopMarkerY })
        {
            Vector2 p = P(0, ToCellsY(y));
            EditorGUI.DrawRect(new Rect(p.x, p.y - 1f, cols * zoom, 2f), new Color(0.89f, 0.29f, 0.29f, 0.9f));
        }

        if (data.EndWallPlacement() == null)
        {
            Vector2 c = data.EndWallCenter();
            Vector2 p = P(0, (c.y + data.Offset.y) / cs.y);
            EditorGUI.DrawRect(new Rect(p.x, p.y - 2f, cols * zoom, 4f), new Color(1f, 1f, 1f, 0.5f));
        }
    }

    private void DrawCameraBoxes(System.Func<float, float, Vector2> P)
    {
        if (!showCamera) return;
        var suggestions = ShaftAnalyzer.Suggest(ShaftAnalyzer.Profile(wb.source), wb.cameraSettings);
        int slots = CameraCheckpointSlots(wb);

        for (int i = 0; i < suggestions.Count; i++)
        {
            var s = suggestions[i];
            Vector2 tl = P(s.centerX - s.halfWidth, s.centerY + 0.4f);
            var rect = new Rect(tl.x, tl.y, s.halfWidth * 2f * zoom, 0.8f * zoom);
            bool dropped = slots > 0 && i >= slots; // the template has fewer camera-checkpoint slots than this
            Color fill = dropped ? new Color(1f, 0.4f, 0f, 0.18f) : new Color(0f, 1f, 1f, 0.12f);
            Color line = dropped ? new Color(1f, 0.6f, 0.1f) : Color.cyan;
            EditorGUI.DrawRect(rect, fill);
            Handles.BeginGUI();
            Handles.DrawSolidRectangleWithOutline(rect, Color.clear, line);
            Handles.EndGUI();
            GUI.Label(new Rect(rect.x, rect.y - 14f, rect.width + 60f, 14f), $"#{i + 1} row {s.row} ({s.reason})" + (dropped ? " — no slot" : ""), EditorStyles.miniLabel);
        }

        if (slots > 0 && suggestions.Count > slots)
            GUI.Label(new Rect(Pad, Pad - 18f, 500f, 16f),
                $"{suggestions.Count} camera checkpoints suggested, only {slots} slots in the template — the last {suggestions.Count - slots} (orange) are dropped on build.",
                EditorStyles.miniBoldLabel);
    }

    // how many CheckPointCamera leaf slots the level template has to receive suggestions, or 0 if unknown
    private static int CameraCheckpointSlots(LevelWorkbench wb)
    {
        if (wb.levelTemplate == null || !wb.levelTemplate.TryGetComponent(out Level level)) return 0;
        return level.GetComponentsInChildren<CheckPointCamera>(true)
            .Count(c => c.GetComponentsInChildren<CheckPointCamera>(true).Length == 1);
    }

    private Rect GuiRect(System.Func<float, float, Vector2> P, WallPlacement p, Vector2 cs)
    {
        Rect r = CellRect(p, cs);
        Vector2 tl = P(r.x, r.yMax);
        return new Rect(tl.x, tl.y, Mathf.Max(3f, r.width * zoom), Mathf.Max(3f, r.height * zoom));
    }

    private void DrawWalls(System.Func<float, float, Vector2> P, Vector2 cs)
    {
        Handles.BeginGUI();
        for (int i = 0; i < wb.placements.Count; i++)
        {
            var p = wb.placements[i];
            if (p.prefab == null) continue;

            var kind = wb.catalog != null ? wb.catalog.Find(p.kindId) : null;
            Color color = kind != null ? kind.color : Color.magenta;
            bool isSelected = i == selected;
            bool outside = wb.source != null && WorkbenchValidator.IsOutsideBoard(wb, p);
            Rect rect = GuiRect(P, p, cs);
            Handles.DrawSolidRectangleWithOutline(rect, color, isSelected ? Color.yellow : outside ? Color.red : new Color(0f, 0f, 0f, 0.6f));
            DrawHazards(P, p, cs);
            DrawMotionPath(P, p, cs);
            var turn = RotationOf(p);
            if (p.flipped && turn != WallRotation.None)
                GUI.Label(new Rect(rect.x, rect.y - 14f, 110f, 14f), turn == WallRotation.RotateZ90 ? "turned 90°" : "mirrored", EditorStyles.whiteMiniLabel);
            if (WallMotion.IsMover(p.prefab))
                GUI.Label(new Rect(rect.x, rect.yMax + 2f, 160f, 14f),
                    WallMotion.Describe(p.prefab, turn, p.flipped && turn != WallRotation.None, p.reversed), EditorStyles.whiteMiniLabel);
            if (outside)
            {
                Handles.DrawSolidRectangleWithOutline(new Rect(rect.x - 2f, rect.y - 2f, rect.width + 4f, rect.height + 4f), Color.clear, Color.red);
                GUI.Label(new Rect(rect.xMax + 4f, rect.y, 180f, 18f), $"#{i + 1} outside the board", EditorStyles.whiteMiniLabel);
            }
        }
        Handles.EndGUI();
    }

    // thorns and other kill zones, so a spike wall shows everything it covers, not only its solid part
    private void DrawHazards(System.Func<float, float, Vector2> P, WallPlacement p, Vector2 cs)
    {
        var rotation = RotationOf(p);
        Vector2 rootPosition = p.Center(cs) - WallBounds.CenterOffset(p, rotation);
        foreach (var (center, hazardSize) in WallBounds.Hazards(p.prefab))
        {
            // a turned wall carries its danger zones with it: moved around the root, and swapped in size for a quarter turn
            Vector2 c = rootPosition + WallBounds.Turn(Vector2.Scale(center, p.Stretch), rotation, p.flipped);
            Vector2 size = WallBounds.TurnSize(Vector2.Scale(hazardSize, p.Stretch), rotation, p.flipped);
            float w = size.x / cs.x, h = size.y / cs.y;
            Vector2 tl = P(c.x / cs.x - w * 0.5f, c.y / cs.y + h * 0.5f);
            var r = new Rect(tl.x, tl.y, Mathf.Max(3f, w * zoom), Mathf.Max(3f, h * zoom));
            Handles.DrawSolidRectangleWithOutline(r, new Color(0.9f, 0.1f, 0.1f, 0.35f), new Color(1f, 0.25f, 0.25f, 1f));
        }
    }

    // the route a moving wall travels: a line along its path, a dot where it starts and an arrow where it first heads
    private void DrawMotionPath(System.Func<float, float, Vector2> P, WallPlacement p, Vector2 cs)
    {
        if (!showPaths || !WallMotion.IsMover(p.prefab)) return;

        var rotation = RotationOf(p);
        bool turned = p.flipped && rotation != WallRotation.None;
        Vector2 rootPosition = p.Center(cs) - WallBounds.CenterOffset(p, rotation);

        var route = WallMotion.Route(p.prefab, p.reversed);
        if (route.Count < 2) return;

        var points = new Vector3[route.Count];
        for (int i = 0; i < route.Count; i++)
        {
            Vector2 world = rootPosition + WallBounds.Turn(route[i], rotation, turned);
            points[i] = P(world.x / cs.x, world.y / cs.y);
        }

        Color previous = Handles.color;
        Handles.color = new Color(0.3f, 0.85f, 1f, 0.95f);
        Handles.DrawAAPolyLine(3f, points);
        Handles.DrawSolidDisc(points[0], Vector3.forward, 4f);

        // arrowhead on the last segment that has a length, pointing the way the wall first travels
        int tip = points.Length - 1;
        int before = tip - 1;
        while (before > 0 && (points[tip] - points[before]).sqrMagnitude < 4f) before--;
        Vector2 forward = ((Vector2)(points[tip] - points[before])).normalized;
        if (forward != Vector2.zero)
        {
            Vector2 side = new Vector2(-forward.y, forward.x);
            Vector2 end = points[tip];
            Handles.DrawAAConvexPolygon(end + forward * 5f, end - forward * 5f + side * 5f, end - forward * 5f - side * 5f);
        }
        Handles.color = previous;
    }

    // the board, plus every wall that sticks out of it
    private Rect GridArea(int cols, int rows, Vector2 cs)
    {
        float minX = 0f, minY = 0f, maxX = cols, maxY = rows;
        foreach (var p in wb.placements)
        {
            if (p.prefab == null) continue;
            Rect r = CellRect(p, cs);
            minX = Mathf.Min(minX, r.xMin); minY = Mathf.Min(minY, r.yMin);
            maxX = Mathf.Max(maxX, r.xMax); maxY = Mathf.Max(maxY, r.yMax);
        }
        return Rect.MinMaxRect(minX, minY, maxX, maxY);
    }

    // scrolls the grid to a wall and selects it
    private void FocusPlacement(int index)
    {
        if (index < 0 || index >= wb.placements.Count) return;

        selected = index;
        tool = Tool.Select;
        Vector2 cs = wb.cellSize;
        Rect area = GridArea(wb.source.columns, wb.source.rows, cs);
        Vector2 c = CenterCells(wb.placements[index], cs);
        gridScroll = new Vector2(
            Mathf.Max(0f, Pad + (c.x - area.xMin) * zoom - viewSize.x * 0.5f),
            Mathf.Max(0f, Pad + (area.yMax - c.y) * zoom - viewSize.y * 0.5f));
        Repaint();
    }

    private void HandleMouse(Event e, System.Func<float, float, Vector2> P, Rect view, int cols, int rows, Vector2 cs, Rect area)
    {
        Vector2 mp = e.mousePosition;
        Vector2 cells = new Vector2((mp.x - Pad) / zoom + area.xMin, area.yMax - (mp.y - Pad) / zoom);

        // a drag keeps going even when the pointer leaves the visible area
        if (dragIndex >= 0 && dragIndex < wb.placements.Count)
        {
            if (e.type == EventType.MouseDrag)
            {
                SetCenter(dragIndex, Snap(cells - dragGrab, e.alt), cs);
                Dirty();
                e.Use();
            }
            else if (e.type == EventType.MouseUp)
            {
                dragIndex = -1;
                e.Use();
            }
            return;
        }
        dragIndex = -1;

        var viewport = new Rect(gridScroll.x, gridScroll.y, view.width, view.height);
        if (!viewport.Contains(mp)) return;

        bool inside = cells.x >= 0f && cells.y >= 0f && cells.x < cols && cells.y < rows;
        bool inArea = area.Contains(cells);

        if (e.type == EventType.MouseMove) Repaint();

        if (e.type == EventType.Repaint && inside) DrawHover(P, cells, e.alt, cs);

        if (e.type != EventType.MouseDown || !inArea) return;

        GUI.FocusControl(null); // leave any text field, so arrows and Delete act on the wall again

        if (e.button == 1 || (e.button == 0 && tool == Tool.Erase))
            Erase(cells, cs);
        else if (e.button == 0 && tool == Tool.Place)
        {
            if (inside) Place(Snap(cells, e.alt), cs);
        }
        else if (e.button == 0 && tool == Tool.Select)
        {
            selected = HitTest(cells, cs);
            if (selected >= 0)
            {
                dragIndex = selected;
                dragGrab = cells - CenterCells(wb.placements[selected], cs);
                Undo.RecordObject(wb, "Move wall");
            }
            Repaint();
        }
        e.Use();
    }

    private void DrawHover(System.Func<float, float, Vector2> P, Vector2 cells, bool ignoreSnap, Vector2 cs)
    {
        Vector2 at = Snap(cells, ignoreSnap);

        if (SnapValues[snapIndex] < 0f && !ignoreSnap)
        {
            Vector2 tl = P(Mathf.Floor(at.x), Mathf.Floor(at.y) + 1f);
            EditorGUI.DrawRect(new Rect(tl.x, tl.y, zoom, zoom), new Color(1f, 1f, 1f, 0.18f));
        }

        var variant = CurrentVariant;
        if (tool != Tool.Place || variant == null || variant.prefab == null) return;

        var ghost = WallPlacement.Free(new Vector2(at.x * cs.x, at.y * cs.y), CurrentKind.id, variant.prefab, CurrentRotation != WallRotation.None && flipNext, reverseNext);
        Color c = CurrentKind.color;
        c.a = 0.5f;
        Handles.BeginGUI();
        Handles.DrawSolidRectangleWithOutline(GuiRect(P, ghost, cs), c, Color.white);
        DrawHazards(P, ghost, cs);
        DrawMotionPath(P, ghost, cs);
        Handles.EndGUI();
    }
    #endregion

    #region Panel
    private void DrawPanel()
    {
        EditorGUIUtility.labelWidth = 180f;

        EditorGUI.BeginChangeCheck();
        foreach (string name in new[] { "source", "catalog" })
            EditorGUILayout.PropertyField(so.FindProperty(name));

        foreach (string name in new[] { "levelTemplate", "cellSize", "checkpointBottomMargin", "checkpointTopMargin", "includeCameraCheckpoints" })
            EditorGUILayout.PropertyField(so.FindProperty(name));
        if (wb.includeCameraCheckpoints)
            EditorGUILayout.HelpBox("Camera checkpoint settings moved to the Camera page (toolbar).", MessageType.None);

        EditorGUILayout.Space();
        GUILayout.Label("Reference screenshot", EditorStyles.boldLabel);
        foreach (string name in new[] { "screenshot", "orthographicSize", "screenshotScale", "screenshotOffset", "screenshotAlpha" })
            EditorGUILayout.PropertyField(so.FindProperty(name));
        if (wb.screenshot != null && wb.source != null && GUILayout.Button("Fit screenshot to board width"))
            FitScreenshot();

        EditorGUILayout.Space();
        GUILayout.Label("Output", EditorStyles.boldLabel);
        foreach (string name in new[] { "levelName", "outputFolder", "overwrite" })
            EditorGUILayout.PropertyField(so.FindProperty(name));
        if (EditorGUI.EndChangeCheck())
        {
            so.ApplyModifiedProperties();
            Invalidate();
        }

        if (wb.overwrite)
            EditorGUILayout.HelpBox("Overwrite is on. If the name exists, the prefab is replaced and any hand edits in it are lost.", MessageType.Warning);

        EditorGUILayout.Space();
        if (GUILayout.Button("Validate")) messages = WorkbenchValidator.Validate(wb);

        if (messages != null)
        {
            foreach (var m in messages)
            {
                EditorGUILayout.HelpBox(m.Text, m.Severity == Severity.Error ? MessageType.Error : m.Severity == Severity.Warning ? MessageType.Warning : MessageType.Info);
                if (m.PlacementIndex >= 0 && GUILayout.Button($"Show wall #{m.PlacementIndex + 1}"))
                    FocusPlacement(m.PlacementIndex);
            }
        }

        showPlan = EditorGUILayout.Foldout(showPlan, "What will be created", true);
        if (showPlan)
        {
            if (plan == null) plan = wb.source != null && wb.levelTemplate != null ? LevelPrefabBuilder.Plan(wb) : new List<string>();
            foreach (string line in plan)
                EditorGUILayout.LabelField(line, EditorStyles.wordWrappedMiniLabel);
        }

        EditorGUILayout.Space();
        if (GUILayout.Button("Make prefab", GUILayout.Height(28))) Make();

        if (!string.IsNullOrEmpty(resultMessage))
        {
            EditorGUILayout.HelpBox(resultMessage, lastPrefab != null ? MessageType.Info : MessageType.Error);
            if (lastPrefab != null && GUILayout.Button("Select prefab"))
            {
                Selection.activeObject = lastPrefab;
                EditorGUIUtility.PingObject(lastPrefab);
            }
        }
    }

    private void FitScreenshot()
    {
        Undo.RecordObject(wb, "Fit screenshot");
        float widthUnits = wb.source.columns * wb.cellSize.x;
        float aspect = (float)wb.screenshot.width / wb.screenshot.height;
        wb.screenshotScale = widthUnits / (2f * wb.orthographicSize * aspect);
        wb.screenshotOffset = Vector2.zero;
        Dirty();
    }

    private void Make()
    {
        messages = WorkbenchValidator.Validate(wb);
        lastPrefab = null;
        if (messages.Any(m => m.Severity == Severity.Error))
        {
            resultMessage = "Fix the errors above first.";
            return;
        }

        var result = LevelPrefabBuilder.Build(wb);
        resultMessage = result.Message;
        lastPrefab = result.Success ? result.Prefab : null;
        if (lastPrefab != null) EditorGUIUtility.PingObject(lastPrefab);
        Invalidate();
        messages = WorkbenchValidator.Validate(wb);
    }
    #endregion
}

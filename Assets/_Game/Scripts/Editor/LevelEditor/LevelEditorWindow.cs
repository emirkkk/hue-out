using System.Collections.Generic;
using System.IO;
using System.Text;
using _Game.Scripts.Game.Gameplay.Level;
using _Game.Scripts.Game.Gameplay.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace _Game.Scripts.Editor.LevelEditor
{
    public partial class LevelEditorWindow : EditorWindow
    {
        private enum EditorTool
        {
            Block = 0,
            Door = 1,
            Select = 2,
        }

        private const string WindowTitle = "Level Editor";
        private const float SidePanelWidth = 330f;
        private const float SidePanelContentWidth = 312f;
        private const float SidePanelLabelWidth = 110f;
        private const float PaletteButtonSize = 40f;
        private const float SwatchSize = 32f;
        private const int PaletteColumns = 7;
        private const double NotificationSeconds = 1.5;
        private const string LevelsFolder = "Assets/_Game/Data/Levels";
        private const string GameScenePath = "Assets/_Game/Scenes/Game.unity";

        private static readonly string[] ToolNames = { "Block (B)", "Door (D)", "Select (S)" };
        private static readonly Color ErrorTextColor = new(1f, 0.42f, 0.42f);
        private static readonly Color WarningTextColor = new(1f, 0.78f, 0.3f);
        private static readonly Color SuccessTextColor = new(0.45f, 0.85f, 0.45f);
        private static readonly Color NeutralTextColor = new(0.7f, 0.7f, 0.7f);

        private readonly List<LevelIssue> issues = new();
        private readonly List<Vector2Int> cellBuffer = new();
        private readonly LevelPlacement placement = new();

        private LevelCatalog catalog;
        private BlockColorPalette palette;
        private BoardVisualConfig visualConfig;
        [SerializeField] private LevelData level;

        private EditorTool tool;
        private BlockShapeType selectedShape = BlockShapeType.Domino;
        private int selectedRotation;
        private BlockColor selectedColor;
        private int doorLength = 1;
        private int selectedBlockIndex = -1;
        private int selectedDoorIndex = -1;
        private int continuousUndoGroup = -1;
        private Vector2 sidePanelScroll;
        private LevelSolveResult? solveResult;
        private int[] blockIssueLevels = new int[0];
        private int[] doorIssueLevels = new int[0];
        private bool titleShowsDirty;
        private GUIStyle statusStyle;
        private GUIContent[] shapeContents;
        private GUIContent[] colorContents;

        [MenuItem("_Game/Level Editor")]
        private static void Open()
        {
            GetWindow<LevelEditorWindow>(WindowTitle);
        }

        private void OnEnable()
        {
            wantsMouseMove = true;
            wantsMouseEnterLeaveWindow = true;
            minSize = new Vector2(860f, 600f);
            titleContent = new GUIContent(WindowTitle);
            titleShowsDirty = false;
            LoadSharedAssets();
            Undo.undoRedoPerformed += OnUndoRedo;
            if (level == null && catalog != null && catalog.levels.Count > 0)
            {
                level = catalog.levels[0];
            }

            SelectLevel(level);
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndoRedo;
        }

        private void OnFocus()
        {
            Refresh();
        }

        private void OnUndoRedo()
        {
            Refresh();
        }

        private void LoadSharedAssets()
        {
            catalog = FindAsset<LevelCatalog>();
            palette = FindAsset<BlockColorPalette>();
            visualConfig = FindAsset<BoardVisualConfig>();
            shapeContents = null;
            colorContents = null;
        }

        private static T FindAsset<T>() where T : Object
        {
            var guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            return guids.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private void OnGUI()
        {
            if (catalog == null || palette == null)
            {
                EditorGUILayout.HelpBox("A LevelCatalog and a BlockColorPalette asset are required.", MessageType.Error);
                if (GUILayout.Button("Reload"))
                {
                    LoadSharedAssets();
                }

                return;
            }

            if (level != null && IsStale())
            {
                Refresh();
            }

            var currentEvent = Event.current;
            if (currentEvent.type == EventType.MouseMove || currentEvent.type == EventType.MouseLeaveWindow)
            {
                Repaint();
            }

            if (GUIUtility.hotControl == 0)
            {
                continuousUndoGroup = -1;
            }

            EnsureContents();
            HandleShortcuts(currentEvent);
            UpdateTitle();

            DrawToolbar();
            EditorGUILayout.BeginHorizontal();
            DrawSidePanel();
            EditorGUILayout.BeginVertical();
            DrawCanvas();
            DrawStatusBar();
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        private void EnsureContents()
        {
            if (statusStyle == null)
            {
                statusStyle = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleRight };
            }

            if (shapeContents == null)
            {
                var shapes = BlockShapeLibrary.Shapes;
                shapeContents = new GUIContent[shapes.Length];
                for (var i = 0; i < shapes.Length; i++)
                {
                    var cellCount = BlockShapeLibrary.GetCells(shapes[i], 0).Count;
                    shapeContents[i] = new GUIContent(string.Empty, $"{ObjectNames.NicifyVariableName(shapes[i].ToString())} ({cellCount} cells)");
                }
            }

            if (colorContents == null)
            {
                colorContents = new GUIContent[palette.entries.Length];
                for (var i = 0; i < colorContents.Length; i++)
                {
                    colorContents[i] = new GUIContent(string.Empty, $"{palette.entries[i].blockColor} ({i + 1})");
                }
            }
        }

        private void UpdateTitle()
        {
            var isDirty = level != null && EditorUtility.IsDirty(level);
            if (isDirty == titleShowsDirty)
            {
                return;
            }

            titleShowsDirty = isDirty;
            titleContent = new GUIContent(isDirty ? WindowTitle + " *" : WindowTitle);
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (level == null)
            {
                GUILayout.Label("No level open", EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndHorizontal();
                return;
            }

            GUILayout.Label(level.name, EditorStyles.boldLabel);
            if (EditorUtility.IsDirty(level))
            {
                DrawColoredLabel("Unsaved changes", WarningTextColor, TextAnchor.MiddleLeft);
            }

            GUILayout.FlexibleSpace();
            DrawColoredLabel(GetStatusSummary(out var statusColor), statusColor, TextAnchor.MiddleRight);

            var hasErrors = LevelValidator.HasErrors(issues);
            GUI.enabled = !hasErrors;
            if (GUILayout.Button(new GUIContent("Check Solvable", "Runs the solver on the current layout."), EditorStyles.toolbarButton))
            {
                solveResult = LevelSolver.Solve(level);
            }

            GUI.enabled = true;
            if (GUILayout.Button(new GUIContent("Save", "Saves the level asset. Warns if the level has errors or cannot be solved."), EditorStyles.toolbarButton, GUILayout.Width(60f)))
            {
                SaveLevel();
                GUIUtility.ExitGUI();
            }

            GUI.enabled = !hasErrors && !EditorApplication.isPlayingOrWillChangePlaymode;
            if (GUILayout.Button(new GUIContent("Save & Play", hasErrors ? "Fix the errors first." : "Saves the level and plays it in the Game scene."), EditorStyles.toolbarButton, GUILayout.Width(90f)))
            {
                PlayLevel();
                GUIUtility.ExitGUI();
            }

            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
        }

        private void DrawColoredLabel(string text, Color color, TextAnchor alignment)
        {
            statusStyle.normal.textColor = color;
            statusStyle.alignment = alignment;
            GUILayout.Label(text, statusStyle);
        }

        private string GetStatusSummary(out Color color)
        {
            var errors = LevelValidator.Count(issues, LevelIssueSeverity.Error);
            var warnings = LevelValidator.Count(issues, LevelIssueSeverity.Warning);
            var warningSuffix = warnings == 0 ? string.Empty : warnings == 1 ? " · 1 warning" : $" · {warnings} warnings";
            if (errors > 0)
            {
                color = ErrorTextColor;
                return (errors == 1 ? "1 error" : $"{errors} errors") + warningSuffix;
            }

            if (!solveResult.HasValue)
            {
                color = warnings > 0 ? WarningTextColor : NeutralTextColor;
                return "Not checked yet" + warningSuffix;
            }

            var result = solveResult.Value;
            switch (result.status)
            {
                case LevelSolveStatus.Solved:
                    color = SuccessTextColor;
                    return $"Solvable in ~{result.Moves} moves" + warningSuffix;
                case LevelSolveStatus.Unsolvable:
                    color = ErrorTextColor;
                    return $"Not solvable: {level.blocks.Count - result.exits} blocks get stuck" + warningSuffix;
                default:
                    color = WarningTextColor;
                    return "Solvability unknown" + warningSuffix;
            }
        }

        private void DrawStatusBar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label(GetHoverStatus(Event.current.mousePosition), EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawSidePanel()
        {
            sidePanelScroll = EditorGUILayout.BeginScrollView(sidePanelScroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUIStyle.none, GUILayout.Width(SidePanelWidth));
            EditorGUILayout.BeginVertical(GUILayout.Width(SidePanelContentWidth));
            var labelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = SidePanelLabelWidth;
            DrawCatalogSection();

            if (level != null)
            {
                DrawBoardSection();
                DrawToolSection();
                DrawSelectionSection();
                DrawProblemsSection();
            }

            EditorGUIUtility.labelWidth = labelWidth;
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndScrollView();
        }

        private void DrawCatalogSection()
        {
            EditorGUILayout.LabelField("Levels", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            for (var i = 0; i < catalog.levels.Count; i++)
            {
                var catalogLevel = catalog.levels[i];
                EditorGUILayout.BeginHorizontal();
                var label = catalogLevel == null ? $"{i + 1}. <missing>" : EditorUtility.IsDirty(catalogLevel) ? $"{i + 1}. {catalogLevel.name} *" : $"{i + 1}. {catalogLevel.name}";
                var style = catalogLevel == level ? EditorStyles.boldLabel : EditorStyles.label;
                if (GUILayout.Button(label, style) && catalogLevel != null && catalogLevel != level)
                {
                    SelectLevel(catalogLevel);
                    GUIUtility.ExitGUI();
                }

                GUI.enabled = i > 0;
                if (GUILayout.Button(new GUIContent("▲", "Move up"), GUILayout.Width(24f)))
                {
                    MoveCatalogLevel(i, i - 1);
                }

                GUI.enabled = i < catalog.levels.Count - 1;
                if (GUILayout.Button(new GUIContent("▼", "Move down"), GUILayout.Width(24f)))
                {
                    MoveCatalogLevel(i, i + 1);
                }

                var canRemove = catalog.levels.Count > 1;
                GUI.enabled = canRemove;
                var removeTooltip = canRemove ? "Remove from catalog (the asset is kept)" : "The catalog needs at least one level";
                if (GUILayout.Button(new GUIContent("✕", removeTooltip), GUILayout.Width(24f)))
                {
                    RemoveCatalogLevel(i);
                    GUIUtility.ExitGUI();
                }

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("New Level"))
            {
                CreateLevel(null);
                GUIUtility.ExitGUI();
            }

            GUI.enabled = level != null;
            if (GUILayout.Button("Duplicate"))
            {
                CreateLevel(level);
                GUIUtility.ExitGUI();
            }

            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();

            var pickedLevel = (LevelData)EditorGUILayout.ObjectField("Open", level, typeof(LevelData), false);
            if (pickedLevel != level)
            {
                SelectLevel(pickedLevel);
                GUIUtility.ExitGUI();
            }

            if (level != null && !catalog.levels.Contains(level) && GUILayout.Button("Add To Catalog"))
            {
                Undo.RecordObject(catalog, "Add Level To Catalog");
                catalog.levels.Add(level);
                EditorUtility.SetDirty(catalog);
                GUIUtility.ExitGUI();
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawBoardSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Board", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUI.BeginChangeCheck();
            var width = EditorGUILayout.IntSlider("Width", level.width, LevelData.MinSize, LevelData.MaxWidth);
            var height = EditorGUILayout.IntSlider("Height", level.height, LevelData.MinSize, LevelData.MaxHeight);
            var timeLimit = Mathf.Max(1, EditorGUILayout.IntField("Time Limit (sec)", level.timeLimitSeconds));
            var coinReward = Mathf.Max(0, EditorGUILayout.IntField("Coin Reward", level.coinReward));
            if (EditorGUI.EndChangeCheck())
            {
                RecordLevelContinuous("Edit Board");
                level.width = width;
                level.height = height;
                level.timeLimitSeconds = timeLimit;
                level.coinReward = coinReward;
                Refresh();
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Clear Blocks"))
            {
                RecordLevel("Clear Blocks");
                level.blocks.Clear();
                Refresh();
            }

            if (GUILayout.Button("Clear Doors"))
            {
                RecordLevel("Clear Doors");
                level.doors.Clear();
                Refresh();
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField($"Blocks: {level.blocks.Count}   Doors: {level.doors.Count}", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
        }

        private void DrawToolSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Tool", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            var newTool = (EditorTool)GUILayout.Toolbar((int)tool, ToolNames);
            if (newTool != tool)
            {
                SetTool(newTool);
            }

            EditorGUILayout.HelpBox(GetToolHint(), MessageType.None);

            EditorGUILayout.Space(4f);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Shape", EditorStyles.miniBoldLabel);
            GUILayout.Label($"{ObjectNames.NicifyVariableName(selectedShape.ToString())} · {selectedRotation * 90}°", EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Rotate (R)", EditorStyles.miniButton, GUILayout.Width(80f)))
            {
                Rotate();
            }

            EditorGUILayout.EndHorizontal();
            DrawShapePalette();

            EditorGUILayout.Space(4f);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Color", EditorStyles.miniBoldLabel);
            GUILayout.Label($"{selectedColor} ({(int)selectedColor + 1})", EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
            DrawColorPalette();

            EditorGUILayout.Space(4f);
            GUI.enabled = tool == EditorTool.Door;
            doorLength = EditorGUILayout.IntSlider("Door Length", doorLength, 1, LevelData.MaxDoorLength);
            GUI.enabled = true;
            EditorGUILayout.EndVertical();
        }

        private string GetToolHint()
        {
            return tool switch
            {
                EditorTool.Block => "Click an empty cell to place the shape.\nClick a block to select and drag it.\nRight click: delete.",
                EditorTool.Door => "Click a wall slot to place a door.\nClick a door to repaint it, or select it if it already has this color.\nRight click: delete.",
                _ => "Click a block or door to select it.\nDrag a block to move it.\nR: rotate   Del: delete   Esc: deselect"
            };
        }

        private void DrawShapePalette()
        {
            var shapes = BlockShapeLibrary.Shapes;
            for (var i = 0; i < shapes.Length; i += PaletteColumns)
            {
                EditorGUILayout.BeginHorizontal();
                for (var column = 0; column < PaletteColumns && i + column < shapes.Length; column++)
                {
                    var shape = shapes[i + column];
                    var rect = GUILayoutUtility.GetRect(PaletteButtonSize, PaletteButtonSize, GUILayout.Width(PaletteButtonSize), GUILayout.Height(PaletteButtonSize));
                    if (GUI.Button(rect, shapeContents[i + column]))
                    {
                        selectedShape = shape;
                        if (tool != EditorTool.Block)
                        {
                            SetTool(EditorTool.Block);
                        }
                    }

                    var rotation = shape == selectedShape ? selectedRotation : 0;
                    DrawShapePreview(rect, shape, rotation, palette.GetColor(selectedColor), shape == selectedShape);
                }

                EditorGUILayout.EndHorizontal();
            }
        }

        private void DrawColorPalette()
        {
            EditorGUILayout.BeginHorizontal();
            var colors = palette.entries;
            for (var i = 0; i < colors.Length; i++)
            {
                var rect = GUILayoutUtility.GetRect(SwatchSize, SwatchSize, GUILayout.Width(SwatchSize), GUILayout.Height(SwatchSize));
                if (GUI.Button(rect, colorContents[i]))
                {
                    SelectColor(colors[i].blockColor);
                }

                EditorGUI.DrawRect(new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f), colors[i].color);
                if (colors[i].blockColor == selectedColor)
                {
                    DrawOutline(rect, Color.white, 2f);
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawSelectionSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Selection", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            if (selectedBlockIndex >= 0)
            {
                DrawBlockSelection();
            }
            else if (selectedDoorIndex >= 0)
            {
                DrawDoorSelection();
            }
            else
            {
                EditorGUILayout.LabelField("Nothing selected. Click a block or door with Select (S).", EditorStyles.wordWrappedMiniLabel);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawBlockSelection()
        {
            var block = level.blocks[selectedBlockIndex];
            EditorGUILayout.LabelField($"Block {selectedBlockIndex + 1}", EditorStyles.miniBoldLabel);

            EditorGUI.BeginChangeCheck();
            var shape = (BlockShapeType)EditorGUILayout.EnumPopup("Shape", block.shape);
            var color = (BlockColor)EditorGUILayout.EnumPopup("Color", block.color);
            if (EditorGUI.EndChangeCheck())
            {
                EditSelectedBlock(shape, color);
            }

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Rotation", GUILayout.Width(SidePanelLabelWidth));
            GUILayout.Label($"{block.rotation * 90}°");
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Rotate (R)", EditorStyles.miniButton, GUILayout.Width(80f)))
            {
                Rotate();
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("Cell", $"{block.position.x}, {block.position.y}");

            if (GUILayout.Button("Delete Block (Del)"))
            {
                DeleteBlock(selectedBlockIndex);
                GUIUtility.ExitGUI();
            }
        }

        private void DrawDoorSelection()
        {
            var door = level.doors[selectedDoorIndex];
            EditorGUILayout.LabelField($"Door {selectedDoorIndex + 1}", EditorStyles.miniBoldLabel);

            EditorGUI.BeginChangeCheck();
            var side = (BoardSide)EditorGUILayout.EnumPopup("Side", door.side);
            var sideLength = level.GetSideLength(side);
            var length = EditorGUILayout.IntSlider("Length", door.length, 1, Mathf.Min(LevelData.MaxDoorLength, sideLength));
            var start = EditorGUILayout.IntSlider("Start", door.start, 0, sideLength - length);
            var color = (BlockColor)EditorGUILayout.EnumPopup("Color", door.color);
            if (EditorGUI.EndChangeCheck())
            {
                EditSelectedDoor(side, start, length, color);
            }

            if (GUILayout.Button("Delete Door (Del)"))
            {
                DeleteDoor(selectedDoorIndex);
                GUIUtility.ExitGUI();
            }
        }

        private void DrawProblemsSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(issues.Count == 0 ? "Problems" : $"Problems ({issues.Count})", EditorStyles.boldLabel);
            if (issues.Count == 0)
            {
                EditorGUILayout.HelpBox("No problems found.", MessageType.Info);
                return;
            }

            var outsideCount = placement.CountOutsideBlocks();
            if (outsideCount > 0 && GUILayout.Button(outsideCount == 1 ? "Remove 1 block outside the board" : $"Remove {outsideCount} blocks outside the board"))
            {
                RemoveBlocksOutsideBoard();
                GUIUtility.ExitGUI();
            }

            var currentEvent = Event.current;
            for (var i = 0; i < issues.Count; i++)
            {
                var issue = issues[i];
                var messageType = issue.severity == LevelIssueSeverity.Error ? MessageType.Error : MessageType.Warning;
                EditorGUILayout.HelpBox(issue.HasTarget ? issue.message + "\nClick to show it on the board." : issue.message, messageType);
                if (!issue.HasTarget)
                {
                    continue;
                }

                var rect = GUILayoutUtility.GetLastRect();
                EditorGUIUtility.AddCursorRect(rect, MouseCursor.Link);
                if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && rect.Contains(currentEvent.mousePosition))
                {
                    ShowIssueTarget(issue);
                    currentEvent.Use();
                }
            }
        }

        private void RemoveBlocksOutsideBoard()
        {
            RecordLevel("Remove Blocks Outside Board");
            for (var i = level.blocks.Count - 1; i >= 0; i--)
            {
                if (placement.IsOutside(i))
                {
                    level.blocks.RemoveAt(i);
                }
            }

            ClearSelection();
            Refresh();
        }

        private void ShowIssueTarget(LevelIssue issue)
        {
            SetTool(EditorTool.Select);
            if (issue.blockIndex >= 0 && issue.blockIndex < level.blocks.Count)
            {
                SelectBlock(issue.blockIndex);
            }
            else if (issue.doorIndex >= 0 && issue.doorIndex < level.doors.Count)
            {
                SelectDoor(issue.doorIndex);
            }
        }

        private void Notify(string message)
        {
            ShowNotification(new GUIContent(message), NotificationSeconds);
        }

        private void SelectLevel(LevelData newLevel)
        {
            level = newLevel;
            ClearSelection();
            if (level != null)
            {
                Refresh();
            }
        }

        private void Refresh()
        {
            if (level == null)
            {
                return;
            }

            if (selectedBlockIndex >= level.blocks.Count)
            {
                selectedBlockIndex = -1;
            }

            if (selectedDoorIndex >= level.doors.Count)
            {
                selectedDoorIndex = -1;
            }

            placement.Rebuild(level);
            LevelValidator.Validate(level, placement, issues);
            RebuildIssueLevels();
            solveResult = null;
            Repaint();
        }

        private bool IsStale()
        {
            return !placement.Matches(level) || blockIssueLevels.Length != level.blocks.Count || doorIssueLevels.Length != level.doors.Count;
        }

        private void RebuildIssueLevels()
        {
            blockIssueLevels = ResetIssueLevels(blockIssueLevels, level.blocks.Count);
            doorIssueLevels = ResetIssueLevels(doorIssueLevels, level.doors.Count);
            for (var i = 0; i < issues.Count; i++)
            {
                var issue = issues[i];
                var severity = (int)issue.severity;
                if (issue.blockIndex >= 0 && issue.blockIndex < blockIssueLevels.Length)
                {
                    blockIssueLevels[issue.blockIndex] = Mathf.Max(blockIssueLevels[issue.blockIndex], severity);
                }

                if (issue.doorIndex >= 0 && issue.doorIndex < doorIssueLevels.Length)
                {
                    doorIssueLevels[issue.doorIndex] = Mathf.Max(doorIssueLevels[issue.doorIndex], severity);
                }
            }
        }

        private static int[] ResetIssueLevels(int[] levels, int count)
        {
            if (levels.Length != count)
            {
                levels = new int[count];
            }

            for (var i = 0; i < count; i++)
            {
                levels[i] = -1;
            }

            return levels;
        }

        private void RecordLevel(string actionName)
        {
            Undo.RecordObject(level, actionName);
            EditorUtility.SetDirty(level);
        }

        private void RecordLevelContinuous(string actionName)
        {
            if (continuousUndoGroup < 0)
            {
                Undo.IncrementCurrentGroup();
                continuousUndoGroup = Undo.GetCurrentGroup();
            }

            RecordLevel(actionName);
            Undo.CollapseUndoOperations(continuousUndoGroup);
        }

        private void CreateLevel(LevelData source)
        {
            EnsureFolder(LevelsFolder);
            var newLevel = source != null ? Instantiate(source) : CreateInstance<LevelData>();
            var path = AssetDatabase.GenerateUniqueAssetPath($"{LevelsFolder}/Level_{catalog.levels.Count + 1:00}.asset");
            AssetDatabase.CreateAsset(newLevel, path);

            Undo.RecordObject(catalog, "Add Level To Catalog");
            catalog.levels.Add(newLevel);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            SelectLevel(newLevel);
        }

        private void MoveCatalogLevel(int from, int to)
        {
            Undo.RecordObject(catalog, "Reorder Levels");
            (catalog.levels[from], catalog.levels[to]) = (catalog.levels[to], catalog.levels[from]);
            EditorUtility.SetDirty(catalog);
        }

        private void RemoveCatalogLevel(int index)
        {
            if (catalog.levels.Count <= 1)
            {
                return;
            }

            var removedLevel = catalog.levels[index];
            var levelName = removedLevel != null ? removedLevel.name : "missing level";
            if (!EditorUtility.DisplayDialog("Remove Level", $"Remove {levelName} from the catalog? The asset is kept.", "Remove", "Cancel"))
            {
                return;
            }

            Undo.RecordObject(catalog, "Remove Level From Catalog");
            catalog.levels.RemoveAt(index);
            EditorUtility.SetDirty(catalog);
        }

        private void SaveLevel()
        {
            if (!ConfirmSave("Save"))
            {
                return;
            }

            WriteLevel();
            Notify("Saved");
        }

        private void PlayLevel()
        {
            if (!File.Exists(GameScenePath))
            {
                EditorUtility.DisplayDialog(WindowTitle, $"Game scene not found at {GameScenePath}.", "OK");
                return;
            }

            if (!ConfirmSave("Play") || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            WriteLevel();
            LevelEditorPlaySession.Begin(AssetDatabase.GetAssetPath(level));
            EditorSceneManager.OpenScene(GameScenePath);
            EditorApplication.EnterPlaymode();
        }

        private bool ConfirmSave(string action)
        {
            var errors = LevelValidator.Count(issues, LevelIssueSeverity.Error);
            if (errors > 0)
            {
                var problem = errors == 1 ? "1 error" : $"{errors} errors";
                return EditorUtility.DisplayDialog("Level Has Errors", $"This level has {problem} and cannot be played yet:{FormatErrors()}\n\n{action} anyway?", $"{action} Anyway", "Cancel");
            }

            if (!solveResult.HasValue)
            {
                solveResult = LevelSolver.Solve(level);
            }

            var result = solveResult.Value;
            return result.status switch
            {
                LevelSolveStatus.Unsolvable => EditorUtility.DisplayDialog("Level Is Not Solvable", $"Only {result.exits} of {level.blocks.Count} blocks can leave the board; the rest get stuck.\n\n{action} anyway?", $"{action} Anyway", "Cancel"),
                LevelSolveStatus.SearchLimit => EditorUtility.DisplayDialog("Solvability Unknown", $"The solver stopped after {result.exploredStates} states without finding an answer.\n\n{action} anyway?", $"{action} Anyway", "Cancel"),
                _ => true
            };
        }

        private string FormatErrors()
        {
            var builder = new StringBuilder();
            for (var i = 0; i < issues.Count; i++)
            {
                if (issues[i].severity == LevelIssueSeverity.Error)
                {
                    builder.Append("\n• ").Append(issues[i].message);
                }
            }

            return builder.ToString();
        }

        private void WriteLevel()
        {
            EditorUtility.SetDirty(level);
            AssetDatabase.SaveAssets();
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}

using System.Collections.Generic;
using System.IO;
using _Game.Scripts.Game.Gameplay.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace _Game.Scripts.Editor.LevelEditor
{
    public class LevelEditorWindow : EditorWindow
    {
        private enum EditorTool
        {
            Block = 0,
            Door = 1,
            Select = 2,
        }

        private const float SidePanelWidth = 330f;
        private const float CanvasPadding = 24f;
        private const float PaletteButtonSize = 52f;
        private const int PaletteColumns = 5;
        private const string LevelsFolder = "Assets/_Game/Data/Levels";
        private const string GameScenePath = "Assets/_Game/Scenes/Game.unity";

        private static readonly string[] ToolNames = { "Block (B)", "Door (D)", "Select (S)" };
        private static readonly Color CanvasColor = new(0.16f, 0.17f, 0.2f);
        private static readonly Color WallColor = new(0.28f, 0.3f, 0.36f);
        private static readonly Color LightCellColor = new(0.42f, 0.45f, 0.53f);
        private static readonly Color DarkCellColor = new(0.37f, 0.4f, 0.48f);
        private static readonly Color InvalidColor = new(0.9f, 0.2f, 0.2f, 0.55f);
        private static readonly Color SelectionColor = new(1f, 1f, 1f, 0.35f);
        private static readonly Color HoverColor = new(1f, 1f, 1f, 0.18f);

        private readonly List<LevelIssue> issues = new();
        private readonly List<Vector2Int> cellBuffer = new();

        private LevelCatalog catalog;
        private BlockColorPalette palette;
        [SerializeField] private LevelData level;

        private EditorTool tool;
        private BlockShapeType selectedShape = BlockShapeType.Domino;
        private int selectedRotation;
        private BlockColor selectedColor;
        private int doorLength = 1;
        private int selectedBlockIndex = -1;
        private bool isDraggingBlock;
        private Vector2Int dragOffset;
        private Vector2 sidePanelScroll;
        private int[] occupancy;
        private LevelSolveResult? solveResult;

        [MenuItem("_Game/Level Editor")]
        private static void Open()
        {
            GetWindow<LevelEditorWindow>("Level Editor");
        }

        private void OnEnable()
        {
            wantsMouseMove = true;
            minSize = new Vector2(820f, 560f);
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

        private void OnUndoRedo()
        {
            selectedBlockIndex = -1;
            Refresh();
        }

        private void LoadSharedAssets()
        {
            catalog = FindAsset<LevelCatalog>();
            palette = FindAsset<BlockColorPalette>();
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

            HandleShortcuts(Event.current);

            EditorGUILayout.BeginHorizontal();
            DrawSidePanel();
            DrawCanvas();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawSidePanel()
        {
            sidePanelScroll = EditorGUILayout.BeginScrollView(sidePanelScroll, GUILayout.Width(SidePanelWidth));
            DrawCatalogSection();

            if (level != null)
            {
                DrawLevelSection();
                DrawToolSection();
                DrawShapeSection();
                DrawColorSection();
                DrawValidationSection();
                DrawActionSection();
            }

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
                var label = catalogLevel != null ? $"{i + 1}. {catalogLevel.name}" : $"{i + 1}. <missing>";
                var style = catalogLevel == level ? EditorStyles.boldLabel : EditorStyles.label;
                if (GUILayout.Button(label, style) && catalogLevel != null)
                {
                    SelectLevel(catalogLevel);
                }

                GUI.enabled = i > 0;
                if (GUILayout.Button("▲", GUILayout.Width(24f)))
                {
                    MoveCatalogLevel(i, i - 1);
                }

                GUI.enabled = i < catalog.levels.Count - 1;
                if (GUILayout.Button("▼", GUILayout.Width(24f)))
                {
                    MoveCatalogLevel(i, i + 1);
                }

                GUI.enabled = true;
                if (GUILayout.Button("✕", GUILayout.Width(24f)))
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
            }

            GUI.enabled = level != null;
            if (GUILayout.Button("Duplicate"))
            {
                CreateLevel(level);
            }

            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();

            var pickedLevel = (LevelData)EditorGUILayout.ObjectField("Open", level, typeof(LevelData), false);
            if (pickedLevel != level)
            {
                SelectLevel(pickedLevel);
            }

            if (level != null && !catalog.levels.Contains(level) && GUILayout.Button("Add To Catalog"))
            {
                Undo.RecordObject(catalog, "Add Level To Catalog");
                catalog.levels.Add(level);
                EditorUtility.SetDirty(catalog);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawLevelSection()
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
                RecordLevel("Edit Board");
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
                selectedBlockIndex = -1;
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
            var newTool = (EditorTool)GUILayout.Toolbar((int)tool, ToolNames);
            if (newTool != tool)
            {
                SetTool(newTool);
            }

            if (tool == EditorTool.Door)
            {
                doorLength = EditorGUILayout.IntSlider("Door Length", doorLength, 1, LevelData.MaxDoorLength);
            }

            EditorGUILayout.HelpBox(GetToolHint(), MessageType.None);
        }

        private string GetToolHint()
        {
            return tool switch
            {
                EditorTool.Block => "Left click: place block\nRight click: delete block or door\nR: rotate shape   1-8: pick color",
                EditorTool.Door => "Left click edge: place door or repaint it\nRight click: delete door or block\n1-8: pick color",
                _ => "Left drag: move block\nR: rotate   Del: delete\nColor swatch: repaint selected block"
            };
        }

        private void DrawShapeSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Shape", EditorStyles.boldLabel);
            if (GUILayout.Button("Rotate (R)", GUILayout.Width(90f)))
            {
                Rotate();
            }

            EditorGUILayout.EndHorizontal();

            var shapes = BlockShapeLibrary.Shapes;
            for (var i = 0; i < shapes.Length; i += PaletteColumns)
            {
                EditorGUILayout.BeginHorizontal();
                for (var column = 0; column < PaletteColumns && i + column < shapes.Length; column++)
                {
                    var shape = shapes[i + column];
                    var rect = GUILayoutUtility.GetRect(PaletteButtonSize, PaletteButtonSize, GUILayout.Width(PaletteButtonSize), GUILayout.Height(PaletteButtonSize));
                    if (GUI.Button(rect, GUIContent.none))
                    {
                        selectedShape = shape;
                        if (tool == EditorTool.Door)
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

        private void DrawShapePreview(Rect rect, BlockShapeType shape, int rotation, Color color, bool isSelected)
        {
            if (isSelected)
            {
                EditorGUI.DrawRect(rect, SelectionColor);
            }

            var size = BlockShapeLibrary.GetSize(shape, rotation);
            var cellSize = Mathf.Floor((rect.width - 10f) / Mathf.Max(4, Mathf.Max(size.x, size.y)));
            var offset = new Vector2(rect.x + (rect.width - size.x * cellSize) * 0.5f, rect.y + (rect.height - size.y * cellSize) * 0.5f);
            var cells = BlockShapeLibrary.GetCells(shape, rotation);
            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                var cellRect = new Rect(offset.x + cell.x * cellSize, offset.y + (size.y - 1 - cell.y) * cellSize, cellSize - 1f, cellSize - 1f);
                EditorGUI.DrawRect(cellRect, color);
            }
        }

        private void DrawColorSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Color", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            var colors = palette.entries;
            for (var i = 0; i < colors.Length; i++)
            {
                var rect = GUILayoutUtility.GetRect(32f, 32f, GUILayout.Width(32f), GUILayout.Height(32f));
                if (GUI.Button(rect, GUIContent.none))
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
            EditorGUILayout.LabelField(selectedColor.ToString(), EditorStyles.miniLabel);
        }

        private void DrawValidationSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Validation", EditorStyles.boldLabel);
            if (issues.Count == 0)
            {
                EditorGUILayout.HelpBox("Level is valid.", MessageType.Info);
            }

            for (var i = 0; i < issues.Count; i++)
            {
                var messageType = issues[i].severity == LevelIssueSeverity.Error ? MessageType.Error : MessageType.Warning;
                EditorGUILayout.HelpBox(issues[i].message, messageType);
            }

            DrawSolveSection();
        }

        private void DrawSolveSection()
        {
            GUI.enabled = !LevelValidator.HasErrors(issues);
            if (GUILayout.Button("Check Solvable"))
            {
                solveResult = LevelSolver.Solve(level);
            }

            GUI.enabled = true;
            if (!solveResult.HasValue)
            {
                return;
            }

            var result = solveResult.Value;
            switch (result.status)
            {
                case LevelSolveStatus.Solved:
                    EditorGUILayout.HelpBox($"Solvable in about {result.Moves} moves ({result.repositions} repositions before exits).", MessageType.Info);
                    break;
                case LevelSolveStatus.Unsolvable:
                    EditorGUILayout.HelpBox($"Not solvable: {result.exits} of {level.blocks.Count} blocks can leave, the rest are stuck.", MessageType.Error);
                    break;
                default:
                    EditorGUILayout.HelpBox($"Search stopped after {result.exploredStates} states; solvability unknown.", MessageType.Warning);
                    break;
            }
        }

        private void DrawActionSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Save", GUILayout.Height(32f)))
            {
                SaveLevel();
            }

            GUI.enabled = !LevelValidator.HasErrors(issues) && !EditorApplication.isPlayingOrWillChangePlaymode;
            if (GUILayout.Button("Save & Play", GUILayout.Height(32f)))
            {
                PlayLevel();
            }

            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
        }

        private void DrawCanvas()
        {
            var canvas = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            EditorGUI.DrawRect(canvas, CanvasColor);

            if (level == null)
            {
                GUI.Label(canvas, "Create or open a level to start editing.", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            var layout = new LevelEditorLayout(canvas, level.width, level.height, CanvasPadding);
            var currentEvent = Event.current;

            if (currentEvent.type == EventType.Repaint)
            {
                DrawBoard(layout);
                DrawDoors(layout);
                DrawBlocks(layout);
                DrawHover(layout, currentEvent.mousePosition);
            }

            if (currentEvent.type == EventType.MouseUp)
            {
                isDraggingBlock = false;
            }

            if (canvas.Contains(currentEvent.mousePosition))
            {
                HandleCanvasInput(layout, currentEvent);
            }
        }

        private void DrawBoard(LevelEditorLayout layout)
        {
            EditorGUI.DrawRect(layout.BoardRect, WallColor);
            for (var y = 0; y < level.height; y++)
            {
                for (var x = 0; x < level.width; x++)
                {
                    var color = (x + y) % 2 == 0 ? LightCellColor : DarkCellColor;
                    EditorGUI.DrawRect(layout.GetCellRect(new Vector2Int(x, y)), color);
                }
            }
        }

        private void DrawDoors(LevelEditorLayout layout)
        {
            for (var i = 0; i < level.doors.Count; i++)
            {
                var door = level.doors[i];
                DrawDoor(layout, door.side, door.start, door.length, palette.GetColor(door.color));
            }
        }

        private void DrawDoor(LevelEditorLayout layout, BoardSide side, int start, int length, Color color)
        {
            var sideLength = level.GetSideLength(side);
            for (var i = start; i < start + length; i++)
            {
                if (i < 0 || i >= sideLength)
                {
                    continue;
                }

                var rect = layout.GetDoorSlotRect(side, i);
                var inset = layout.cellSize * 0.18f;
                EditorGUI.DrawRect(GetDoorBar(rect, side, inset), color);
            }
        }

        private static Rect GetDoorBar(Rect slot, BoardSide side, float inset)
        {
            var thickness = slot.height * 0.45f;
            return side switch
            {
                BoardSide.Top => new Rect(slot.x + 1f, slot.yMax - thickness - inset * 0.5f, slot.width - 2f, thickness),
                BoardSide.Bottom => new Rect(slot.x + 1f, slot.y + inset * 0.5f, slot.width - 2f, thickness),
                BoardSide.Left => new Rect(slot.xMax - thickness - inset * 0.5f, slot.y + 1f, thickness, slot.height - 2f),
                _ => new Rect(slot.x + inset * 0.5f, slot.y + 1f, thickness, slot.height - 2f)
            };
        }

        private void DrawBlocks(LevelEditorLayout layout)
        {
            for (var blockIndex = 0; blockIndex < level.blocks.Count; blockIndex++)
            {
                var block = level.blocks[blockIndex];
                var color = palette.GetColor(block.color);
                FillBlockCells(block.shape, block.rotation, block.position);
                if (cellBuffer.Count == 0)
                {
                    continue;
                }

                DrawPiece(layout, Darken(color), color, blockIndex == selectedBlockIndex);
                GUI.Label(layout.GetCellRect(cellBuffer[0]), (blockIndex + 1).ToString(), EditorStyles.whiteMiniLabel);
            }
        }

        private void DrawPiece(LevelEditorLayout layout, Color borderColor, Color fillColor, bool isSelected)
        {
            var inset = Mathf.Max(2f, layout.cellSize * 0.08f);
            for (var i = 0; i < cellBuffer.Count; i++)
            {
                var rect = layout.GetCellRect(cellBuffer[i]);
                EditorGUI.DrawRect(rect, borderColor);
            }

            for (var i = 0; i < cellBuffer.Count; i++)
            {
                var cell = cellBuffer[i];
                var rect = layout.GetCellRect(cell);
                var left = cellBuffer.Contains(cell + Vector2Int.left) ? 0f : inset;
                var right = cellBuffer.Contains(cell + Vector2Int.right) ? 0f : inset;
                var top = cellBuffer.Contains(cell + Vector2Int.up) ? 0f : inset;
                var bottom = cellBuffer.Contains(cell + Vector2Int.down) ? 0f : inset;
                EditorGUI.DrawRect(new Rect(rect.x + left, rect.y + top, rect.width - left - right, rect.height - top - bottom), fillColor);
                if (isSelected)
                {
                    EditorGUI.DrawRect(rect, SelectionColor);
                }
            }
        }

        private void DrawHover(LevelEditorLayout layout, Vector2 mousePosition)
        {
            if (tool == EditorTool.Block && layout.TryGetCell(mousePosition, out var cell))
            {
                FillBlockCells(selectedShape, selectedRotation, cell);
                var color = CanPlace(-1, selectedShape, selectedRotation, cell) ? palette.GetColor(selectedColor) * new Color(1f, 1f, 1f, 0.55f) : InvalidColor;
                DrawPiece(layout, color, color, false);
                return;
            }

            if (tool == EditorTool.Door && layout.TryGetDoorSlot(mousePosition, out var side, out var index))
            {
                var color = CanPlaceDoor(side, index, doorLength) || FindDoorAt(side, index) >= 0 ? palette.GetColor(selectedColor) : InvalidColor;
                DrawDoor(layout, side, index, doorLength, color * new Color(1f, 1f, 1f, 0.6f));
                return;
            }

            if (tool == EditorTool.Select && layout.TryGetCell(mousePosition, out cell) && GetBlockAt(cell) >= 0)
            {
                EditorGUI.DrawRect(layout.GetCellRect(cell), HoverColor);
            }
        }

        private void HandleCanvasInput(LevelEditorLayout layout, Event currentEvent)
        {
            switch (currentEvent.type)
            {
                case EventType.MouseMove:
                    Repaint();
                    break;
                case EventType.MouseDown when currentEvent.button == 0:
                    OnPrimaryClick(layout, currentEvent.mousePosition);
                    currentEvent.Use();
                    break;
                case EventType.MouseDown when currentEvent.button == 1:
                    OnSecondaryClick(layout, currentEvent.mousePosition);
                    currentEvent.Use();
                    break;
                case EventType.MouseDrag when isDraggingBlock && currentEvent.button == 0:
                    OnDragBlock(layout, currentEvent.mousePosition);
                    currentEvent.Use();
                    break;
            }
        }

        private void OnPrimaryClick(LevelEditorLayout layout, Vector2 mousePosition)
        {
            switch (tool)
            {
                case EditorTool.Block when layout.TryGetCell(mousePosition, out var cell):
                    PlaceBlock(cell);
                    break;
                case EditorTool.Door when layout.TryGetDoorSlot(mousePosition, out var side, out var index):
                    PlaceOrRepaintDoor(side, index);
                    break;
                case EditorTool.Select:
                    SelectBlockAt(layout, mousePosition);
                    break;
            }
        }

        private void OnSecondaryClick(LevelEditorLayout layout, Vector2 mousePosition)
        {
            if (layout.TryGetCell(mousePosition, out var cell))
            {
                var blockIndex = GetBlockAt(cell);
                if (blockIndex >= 0)
                {
                    DeleteBlock(blockIndex);
                }

                return;
            }

            if (layout.TryGetDoorSlot(mousePosition, out var side, out var index))
            {
                var doorIndex = FindDoorAt(side, index);
                if (doorIndex >= 0)
                {
                    RecordLevel("Delete Door");
                    level.doors.RemoveAt(doorIndex);
                    Refresh();
                }
            }
        }

        private void SelectBlockAt(LevelEditorLayout layout, Vector2 mousePosition)
        {
            selectedBlockIndex = layout.TryGetCell(mousePosition, out var cell) ? GetBlockAt(cell) : -1;
            isDraggingBlock = selectedBlockIndex >= 0;
            if (isDraggingBlock)
            {
                dragOffset = cell - level.blocks[selectedBlockIndex].position;
            }

            Repaint();
        }

        private void OnDragBlock(LevelEditorLayout layout, Vector2 mousePosition)
        {
            if (!layout.TryGetCell(mousePosition, out var cell))
            {
                return;
            }

            var block = level.blocks[selectedBlockIndex];
            var position = cell - dragOffset;
            if (position == block.position || !CanPlace(selectedBlockIndex, block.shape, block.rotation, position))
            {
                return;
            }

            RecordLevel("Move Block");
            block.position = position;
            Refresh();
        }

        private void PlaceBlock(Vector2Int position)
        {
            if (!CanPlace(-1, selectedShape, selectedRotation, position))
            {
                return;
            }

            RecordLevel("Place Block");
            level.blocks.Add(new BlockData
            {
                shape = selectedShape,
                rotation = selectedRotation,
                color = selectedColor,
                position = position
            });
            Refresh();
        }

        private void DeleteBlock(int blockIndex)
        {
            RecordLevel("Delete Block");
            level.blocks.RemoveAt(blockIndex);
            selectedBlockIndex = -1;
            isDraggingBlock = false;
            Refresh();
        }

        private void PlaceOrRepaintDoor(BoardSide side, int index)
        {
            var doorIndex = FindDoorAt(side, index);
            if (doorIndex >= 0)
            {
                RecordLevel("Repaint Door");
                level.doors[doorIndex].color = selectedColor;
                Refresh();
                return;
            }

            if (!CanPlaceDoor(side, index, doorLength))
            {
                return;
            }

            RecordLevel("Place Door");
            level.doors.Add(new DoorData
            {
                side = side,
                start = index,
                length = doorLength,
                color = selectedColor
            });
            Refresh();
        }

        private void HandleShortcuts(Event currentEvent)
        {
            if (level == null || currentEvent.type != EventType.KeyDown || EditorGUIUtility.editingTextField)
            {
                return;
            }

            var keyCode = currentEvent.keyCode;
            if (keyCode >= KeyCode.Alpha1 && keyCode <= KeyCode.Alpha8 && keyCode - KeyCode.Alpha1 < palette.entries.Length)
            {
                SelectColor(palette.entries[keyCode - KeyCode.Alpha1].blockColor);
            }
            else if (keyCode == KeyCode.R)
            {
                Rotate();
            }
            else if (keyCode == KeyCode.B)
            {
                SetTool(EditorTool.Block);
            }
            else if (keyCode == KeyCode.D)
            {
                SetTool(EditorTool.Door);
            }
            else if (keyCode == KeyCode.S)
            {
                SetTool(EditorTool.Select);
            }
            else if ((keyCode == KeyCode.Delete || keyCode == KeyCode.Backspace) && selectedBlockIndex >= 0)
            {
                DeleteBlock(selectedBlockIndex);
            }
            else
            {
                return;
            }

            currentEvent.Use();
            Repaint();
        }

        private void SetTool(EditorTool newTool)
        {
            tool = newTool;
            isDraggingBlock = false;
            if (tool != EditorTool.Select)
            {
                selectedBlockIndex = -1;
            }

            Repaint();
        }

        private void SelectColor(BlockColor color)
        {
            selectedColor = color;
            if (tool != EditorTool.Select || selectedBlockIndex < 0)
            {
                return;
            }

            RecordLevel("Repaint Block");
            level.blocks[selectedBlockIndex].color = color;
            Refresh();
        }

        private void Rotate()
        {
            if (tool != EditorTool.Select || selectedBlockIndex < 0)
            {
                selectedRotation = BlockShapeLibrary.WrapRotation(selectedRotation + 1);
                Repaint();
                return;
            }

            var block = level.blocks[selectedBlockIndex];
            var rotation = BlockShapeLibrary.WrapRotation(block.rotation + 1);
            if (!CanPlace(selectedBlockIndex, block.shape, rotation, block.position))
            {
                return;
            }

            RecordLevel("Rotate Block");
            block.rotation = rotation;
            Refresh();
        }

        private bool CanPlace(int ignoredBlockIndex, BlockShapeType shape, int rotation, Vector2Int position)
        {
            var cells = BlockShapeLibrary.GetCells(shape, rotation);
            for (var i = 0; i < cells.Count; i++)
            {
                var cell = position + cells[i];
                if (!level.IsInside(cell))
                {
                    return false;
                }

                var blockIndex = GetBlockAt(cell);
                if (blockIndex >= 0 && blockIndex != ignoredBlockIndex)
                {
                    return false;
                }
            }

            return true;
        }

        private bool CanPlaceDoor(BoardSide side, int start, int length)
        {
            if (start < 0 || start + length > level.GetSideLength(side))
            {
                return false;
            }

            for (var i = 0; i < level.doors.Count; i++)
            {
                var door = level.doors[i];
                if (door.side == side && start < door.start + door.length && door.start < start + length)
                {
                    return false;
                }
            }

            return true;
        }

        private int FindDoorAt(BoardSide side, int index)
        {
            for (var i = 0; i < level.doors.Count; i++)
            {
                var door = level.doors[i];
                if (door.side == side && index >= door.start && index < door.start + door.length)
                {
                    return i;
                }
            }

            return -1;
        }

        private int GetBlockAt(Vector2Int cell)
        {
            return level.IsInside(cell) ? occupancy[cell.y * level.width + cell.x] : -1;
        }

        private void RebuildOccupancy()
        {
            var size = level.width * level.height;
            if (occupancy == null || occupancy.Length != size)
            {
                occupancy = new int[size];
            }

            for (var i = 0; i < size; i++)
            {
                occupancy[i] = -1;
            }

            for (var blockIndex = 0; blockIndex < level.blocks.Count; blockIndex++)
            {
                var block = level.blocks[blockIndex];
                var cells = BlockShapeLibrary.GetCells(block.shape, block.rotation);
                for (var i = 0; i < cells.Count; i++)
                {
                    var cell = block.position + cells[i];
                    if (level.IsInside(cell) && occupancy[cell.y * level.width + cell.x] < 0)
                    {
                        occupancy[cell.y * level.width + cell.x] = blockIndex;
                    }
                }
            }
        }

        private void FillBlockCells(BlockShapeType shape, int rotation, Vector2Int position)
        {
            cellBuffer.Clear();
            var cells = BlockShapeLibrary.GetCells(shape, rotation);
            for (var i = 0; i < cells.Count; i++)
            {
                var cell = position + cells[i];
                if (level.IsInside(cell))
                {
                    cellBuffer.Add(cell);
                }
            }
        }

        private void SelectLevel(LevelData newLevel)
        {
            level = newLevel;
            selectedBlockIndex = -1;
            isDraggingBlock = false;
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

            RebuildOccupancy();
            LevelValidator.Validate(level, issues);
            solveResult = null;
            Repaint();
        }

        private void RecordLevel(string actionName)
        {
            Undo.RecordObject(level, actionName);
            EditorUtility.SetDirty(level);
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
            EditorUtility.SetDirty(level);
            AssetDatabase.SaveAssets();
        }

        private void PlayLevel()
        {
            if (!File.Exists(GameScenePath))
            {
                EditorUtility.DisplayDialog("Level Editor", $"Game scene not found at {GameScenePath}.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            SaveLevel();
            LevelEditorPlaySession.Begin(AssetDatabase.GetAssetPath(level));
            EditorSceneManager.OpenScene(GameScenePath);
            EditorApplication.EnterPlaymode();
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

        private static Color Darken(Color color)
        {
            return new Color(color.r * 0.7f, color.g * 0.7f, color.b * 0.7f, color.a);
        }

        private static void DrawOutline(Rect rect, Color color, float thickness)
        {
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }
    }
}

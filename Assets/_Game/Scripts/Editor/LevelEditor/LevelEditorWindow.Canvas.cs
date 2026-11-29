using _Game.Scripts.Game.Gameplay.Level;
using UnityEditor;
using UnityEngine;

namespace _Game.Scripts.Editor.LevelEditor
{
    public partial class LevelEditorWindow
    {
        private const float CanvasPadding = 24f;

        private static readonly Color CanvasColor = new(0.149f, 0.133f, 0.345f);
        private static readonly Color FallbackWallColor = new(0.17f, 0.18f, 0.36f);
        private static readonly Color FallbackLightCellColor = new(0.3f, 0.33f, 0.55f);
        private static readonly Color FallbackDarkCellColor = new(0.26f, 0.29f, 0.5f);
        private static readonly Color InvalidColor = new(0.9f, 0.2f, 0.2f, 0.55f);
        private static readonly Color SelectionColor = new(1f, 1f, 1f, 0.35f);
        private static readonly Color HoverColor = new(1f, 1f, 1f, 0.2f);
        private static readonly Color ErrorOutlineColor = new(1f, 0.2f, 0.2f);
        private static readonly Color WarningOutlineColor = new(1f, 0.75f, 0.15f);
        private static readonly Color GhostTint = new(1f, 1f, 1f, 0.55f);

        private LevelEditorLayout layout;
        private Rect canvasRect;
        private bool hasLayout;
        private bool isDraggingBlock;
        private Vector2Int dragOffset;
        private GUIStyle blockLabelStyle;

        private Color WallColor => visualConfig != null ? visualConfig.wallColor : FallbackWallColor;
        private Color LightCellColor => visualConfig != null ? visualConfig.lightCellColor : FallbackLightCellColor;
        private Color DarkCellColor => visualConfig != null ? visualConfig.darkCellColor : FallbackDarkCellColor;

        private void DrawCanvas()
        {
            var canvas = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            var controlId = GUIUtility.GetControlID(FocusType.Passive);
            var currentEvent = Event.current;

            if (level == null)
            {
                hasLayout = false;
                if (currentEvent.type == EventType.Repaint)
                {
                    EditorGUI.DrawRect(canvas, CanvasColor);
                    GUI.Label(canvas, "Create or open a level to start editing.", EditorStyles.centeredGreyMiniLabel);
                }

                return;
            }

            if (currentEvent.type != EventType.Layout)
            {
                canvasRect = canvas;
                layout = new LevelEditorLayout(canvas, level.width, level.height, CanvasPadding);
                hasLayout = true;
            }

            if (!hasLayout)
            {
                return;
            }

            var mousePosition = currentEvent.mousePosition;
            switch (currentEvent.GetTypeForControl(controlId))
            {
                case EventType.Repaint:
                    EditorGUI.DrawRect(canvas, CanvasColor);
                    DrawBoard();
                    DrawDoors();
                    DrawBlocks();
                    if (!isDraggingBlock && IsMouseOverCanvas(mousePosition))
                    {
                        DrawHover(mousePosition);
                    }

                    break;
                case EventType.MouseDown when canvas.Contains(mousePosition):
                    if (currentEvent.button == 0)
                    {
                        OnPrimaryClick(mousePosition);
                        if (isDraggingBlock)
                        {
                            GUIUtility.hotControl = controlId;
                        }
                    }
                    else if (currentEvent.button == 1)
                    {
                        OnSecondaryClick(mousePosition);
                    }

                    currentEvent.Use();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == controlId:
                    if (isDraggingBlock)
                    {
                        OnDragBlock(mousePosition);
                    }

                    currentEvent.Use();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == controlId:
                    GUIUtility.hotControl = 0;
                    isDraggingBlock = false;
                    currentEvent.Use();
                    Repaint();
                    break;
            }
        }

        private bool IsMouseOverCanvas(Vector2 mousePosition)
        {
            return hasLayout && mouseOverWindow == this && canvasRect.Contains(mousePosition);
        }

        private void DrawBoard()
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

        private void DrawDoors()
        {
            var thickness = GetOutlineThickness();
            for (var i = 0; i < level.doors.Count; i++)
            {
                var door = level.doors[i];
                DrawDoor(door.side, door.start, door.length, palette.GetColor(door.color));
                if (!FitsOnSide(door.side, door.start, door.length))
                {
                    continue;
                }

                var doorRect = layout.GetDoorRect(door.side, door.start, door.length);
                if (doorIssueLevels[i] >= 0)
                {
                    DrawOutline(doorRect, GetIssueOutlineColor(doorIssueLevels[i]), thickness);
                }
                else if (i == selectedDoorIndex)
                {
                    DrawOutline(doorRect, Color.white, thickness);
                }
            }
        }

        private bool FitsOnSide(BoardSide side, int start, int length)
        {
            return length > 0 && start >= 0 && start + length <= level.GetSideLength(side);
        }

        private void DrawDoor(BoardSide side, int start, int length, Color color)
        {
            var sideLength = level.GetSideLength(side);
            var inset = layout.cellSize * 0.18f;
            for (var i = start; i < start + length; i++)
            {
                if (i < 0 || i >= sideLength)
                {
                    continue;
                }

                EditorGUI.DrawRect(GetDoorBar(layout.GetDoorSlotRect(side, i), side, inset), color);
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

        private void DrawBlocks()
        {
            var thickness = GetOutlineThickness();
            for (var blockIndex = 0; blockIndex < level.blocks.Count; blockIndex++)
            {
                var block = level.blocks[blockIndex];
                var color = palette.GetColor(block.color);
                FillBlockCells(block.shape, block.rotation, block.position);
                if (cellBuffer.Count == 0)
                {
                    continue;
                }

                var isSelected = blockIndex == selectedBlockIndex;
                DrawPiece(Darken(color), color);
                if (isSelected)
                {
                    FillCells(SelectionColor);
                }

                if (blockIssueLevels[blockIndex] >= 0)
                {
                    DrawPieceOutline(GetIssueOutlineColor(blockIssueLevels[blockIndex]), thickness);
                }
                else if (isSelected)
                {
                    DrawPieceOutline(Color.white, thickness);
                }

                DrawBlockNumber(blockIndex);
            }
        }

        private void DrawPiece(Color borderColor, Color fillColor)
        {
            var inset = Mathf.Max(2f, layout.cellSize * 0.08f);
            FillCells(borderColor);
            for (var i = 0; i < cellBuffer.Count; i++)
            {
                var cell = cellBuffer[i];
                var rect = layout.GetCellRect(cell);
                var left = cellBuffer.Contains(cell + Vector2Int.left) ? 0f : inset;
                var right = cellBuffer.Contains(cell + Vector2Int.right) ? 0f : inset;
                var top = cellBuffer.Contains(cell + Vector2Int.up) ? 0f : inset;
                var bottom = cellBuffer.Contains(cell + Vector2Int.down) ? 0f : inset;
                EditorGUI.DrawRect(new Rect(rect.x + left, rect.y + top, rect.width - left - right, rect.height - top - bottom), fillColor);
            }
        }

        private void FillCells(Color color)
        {
            for (var i = 0; i < cellBuffer.Count; i++)
            {
                EditorGUI.DrawRect(layout.GetCellRect(cellBuffer[i]), color);
            }
        }

        private void DrawPieceOutline(Color color, float thickness)
        {
            for (var i = 0; i < cellBuffer.Count; i++)
            {
                var cell = cellBuffer[i];
                var rect = layout.GetCellRect(cell);
                if (!cellBuffer.Contains(cell + Vector2Int.up))
                {
                    EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
                }

                if (!cellBuffer.Contains(cell + Vector2Int.down))
                {
                    EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
                }

                if (!cellBuffer.Contains(cell + Vector2Int.left))
                {
                    EditorGUI.DrawRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
                }

                if (!cellBuffer.Contains(cell + Vector2Int.right))
                {
                    EditorGUI.DrawRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
                }
            }
        }

        private void DrawBlockNumber(int blockIndex)
        {
            if (blockLabelStyle == null)
            {
                blockLabelStyle = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter };
            }

            var center = Vector2.zero;
            for (var i = 0; i < cellBuffer.Count; i++)
            {
                center += cellBuffer[i];
            }

            center /= cellBuffer.Count;
            var labelCell = cellBuffer[0];
            var bestDistance = float.MaxValue;
            for (var i = 0; i < cellBuffer.Count; i++)
            {
                var distance = (cellBuffer[i] - center).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    labelCell = cellBuffer[i];
                }
            }

            var rect = layout.GetCellRect(labelCell);
            var text = (blockIndex + 1).ToString();
            blockLabelStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(layout.cellSize * 0.4f), 9, 22);
            blockLabelStyle.normal.textColor = new Color(0f, 0f, 0f, 0.6f);
            GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), text, blockLabelStyle);
            blockLabelStyle.normal.textColor = Color.white;
            GUI.Label(rect, text, blockLabelStyle);
        }

        private void DrawHover(Vector2 mousePosition)
        {
            var thickness = GetOutlineThickness();
            if (layout.TryGetCell(mousePosition, out var cell))
            {
                var blockIndex = placement.GetBlockAt(cell);
                if (blockIndex >= 0 && tool != EditorTool.Door)
                {
                    HighlightBlock(blockIndex);
                    return;
                }

                if (tool == EditorTool.Block)
                {
                    FillBlockCells(selectedShape, selectedRotation, cell);
                    var color = placement.CanPlaceBlock(-1, selectedShape, selectedRotation, cell) ? palette.GetColor(selectedColor) * GhostTint : InvalidColor;
                    DrawPiece(color, color);
                }

                return;
            }

            if (!layout.TryGetDoorSlot(mousePosition, out var side, out var index))
            {
                return;
            }

            var doorIndex = placement.FindDoorAt(side, index);
            if (doorIndex >= 0)
            {
                var door = level.doors[doorIndex];
                DrawOutline(layout.GetDoorRect(door.side, door.start, door.length), HoverColor, thickness);
                return;
            }

            if (tool == EditorTool.Door)
            {
                var start = GetDoorStart(side, index);
                var color = placement.CanPlaceDoor(-1, side, start, doorLength) ? palette.GetColor(selectedColor) * GhostTint : InvalidColor;
                DrawDoor(side, start, doorLength, color);
            }
        }

        private void HighlightBlock(int blockIndex)
        {
            var block = level.blocks[blockIndex];
            FillBlockCells(block.shape, block.rotation, block.position);
            FillCells(HoverColor);
        }

        private string GetHoverStatus(Vector2 mousePosition)
        {
            if (level == null)
            {
                return "Create or open a level to start editing.";
            }

            if (isDraggingBlock && selectedBlockIndex >= 0)
            {
                return $"Moving block {selectedBlockIndex + 1}. Release the mouse to drop it.";
            }

            if (IsMouseOverCanvas(mousePosition))
            {
                if (layout.TryGetCell(mousePosition, out var cell))
                {
                    return GetCellStatus(cell);
                }

                if (layout.TryGetDoorSlot(mousePosition, out var side, out var index))
                {
                    return GetSlotStatus(side, index);
                }
            }

            return tool switch
            {
                EditorTool.Block => $"Block tool · {ObjectNames.NicifyVariableName(selectedShape.ToString())} · {selectedColor}",
                EditorTool.Door => $"Door tool · length {doorLength} · {selectedColor}",
                _ => "Select tool"
            };
        }

        private string GetCellStatus(Vector2Int cell)
        {
            var prefix = $"Cell {cell.x}, {cell.y}   ";
            var blockIndex = placement.GetBlockAt(cell);
            if (blockIndex >= 0)
            {
                var block = level.blocks[blockIndex];
                var blockName = $"Block {blockIndex + 1} ({block.color} {ObjectNames.NicifyVariableName(block.shape.ToString())})";
                return tool == EditorTool.Door
                    ? $"{prefix}{blockName}. Right click to delete it."
                    : $"{prefix}{blockName}. Click to select and drag it, right click to delete it.";
            }

            return tool switch
            {
                EditorTool.Block when placement.CanPlaceBlock(-1, selectedShape, selectedRotation, cell) => $"{prefix}Click to place a {selectedColor} {ObjectNames.NicifyVariableName(selectedShape.ToString())}.",
                EditorTool.Block => $"{prefix}The shape does not fit here: it would overlap a block or leave the board.",
                EditorTool.Door => $"{prefix}Doors go on the wall around the board.",
                _ => $"{prefix}Empty cell."
            };
        }

        private string GetSlotStatus(BoardSide side, int index)
        {
            var prefix = $"{side} wall, slot {index}   ";
            var doorIndex = placement.FindDoorAt(side, index);
            if (doorIndex >= 0)
            {
                var door = level.doors[doorIndex];
                var doorName = $"Door {doorIndex + 1} ({door.color}, length {door.length})";
                return tool switch
                {
                    EditorTool.Door when door.color != selectedColor => $"{prefix}{doorName}. Click to repaint it {selectedColor}, right click to delete it.",
                    EditorTool.Block => $"{prefix}{doorName}. Right click to delete it.",
                    _ => $"{prefix}{doorName}. Click to select it, right click to delete it."
                };
            }

            if (tool != EditorTool.Door)
            {
                return $"{prefix}Use the Door tool (D) to place a door here.";
            }

            return placement.CanPlaceDoor(-1, side, GetDoorStart(side, index), doorLength)
                ? $"{prefix}Click to place a {selectedColor} door of length {doorLength}."
                : $"{prefix}A door here would overlap another door.";
        }

        private void OnPrimaryClick(Vector2 mousePosition)
        {
            switch (tool)
            {
                case EditorTool.Block when layout.TryGetCell(mousePosition, out var cell):
                    OnBlockToolClick(cell);
                    break;
                case EditorTool.Door when layout.TryGetDoorSlot(mousePosition, out var side, out var index):
                    OnDoorToolClick(side, index);
                    break;
                case EditorTool.Select:
                    OnSelectToolClick(mousePosition);
                    break;
            }
        }

        private void OnBlockToolClick(Vector2Int cell)
        {
            var existingIndex = placement.GetBlockAt(cell);
            if (existingIndex >= 0)
            {
                SetTool(EditorTool.Select);
                SelectBlock(existingIndex);
                BeginDrag(cell);
                Notify($"Selected block {existingIndex + 1}. Press B to place blocks again.");
                return;
            }

            if (!placement.CanPlaceBlock(-1, selectedShape, selectedRotation, cell))
            {
                Notify("The shape does not fit here");
                return;
            }

            RecordLevel("Place Block");
            level.blocks.Add(new BlockData
            {
                shape = selectedShape,
                rotation = selectedRotation,
                color = selectedColor,
                position = cell
            });
            Refresh();
        }

        private void OnDoorToolClick(BoardSide side, int index)
        {
            var doorIndex = placement.FindDoorAt(side, index);
            if (doorIndex >= 0)
            {
                if (level.doors[doorIndex].color == selectedColor)
                {
                    SetTool(EditorTool.Select);
                    SelectDoor(doorIndex);
                    return;
                }

                RecordLevel("Repaint Door");
                level.doors[doorIndex].color = selectedColor;
                Refresh();
                return;
            }

            var start = GetDoorStart(side, index);
            if (!placement.CanPlaceDoor(-1, side, start, doorLength))
            {
                Notify("The door would overlap another door");
                return;
            }

            RecordLevel("Place Door");
            level.doors.Add(new DoorData
            {
                side = side,
                start = start,
                length = doorLength,
                color = selectedColor
            });
            Refresh();
        }

        private void OnSelectToolClick(Vector2 mousePosition)
        {
            if (layout.TryGetCell(mousePosition, out var cell))
            {
                var blockIndex = placement.GetBlockAt(cell);
                if (blockIndex >= 0)
                {
                    SelectBlock(blockIndex);
                    BeginDrag(cell);
                    return;
                }
            }
            else if (layout.TryGetDoorSlot(mousePosition, out var side, out var index))
            {
                var doorIndex = placement.FindDoorAt(side, index);
                if (doorIndex >= 0)
                {
                    SelectDoor(doorIndex);
                    return;
                }
            }

            ClearSelection();
        }

        private void OnSecondaryClick(Vector2 mousePosition)
        {
            if (layout.TryGetCell(mousePosition, out var cell))
            {
                var blockIndex = placement.GetBlockAt(cell);
                if (blockIndex >= 0)
                {
                    DeleteBlock(blockIndex);
                }

                return;
            }

            if (layout.TryGetDoorSlot(mousePosition, out var side, out var index))
            {
                var doorIndex = placement.FindDoorAt(side, index);
                if (doorIndex >= 0)
                {
                    DeleteDoor(doorIndex);
                }
            }
        }

        private void BeginDrag(Vector2Int cell)
        {
            isDraggingBlock = true;
            dragOffset = cell - level.blocks[selectedBlockIndex].position;
        }

        private void OnDragBlock(Vector2 mousePosition)
        {
            if (selectedBlockIndex < 0 || !layout.TryGetCell(mousePosition, out var cell))
            {
                return;
            }

            var block = level.blocks[selectedBlockIndex];
            var position = cell - dragOffset;
            if (position == block.position || !placement.CanPlaceBlock(selectedBlockIndex, block.shape, block.rotation, position))
            {
                return;
            }

            RecordLevelContinuous("Move Block");
            block.position = position;
            Refresh();
        }

        private void DeleteBlock(int blockIndex)
        {
            RecordLevel("Delete Block");
            level.blocks.RemoveAt(blockIndex);
            selectedBlockIndex = ShiftAfterRemoval(selectedBlockIndex, blockIndex);
            isDraggingBlock = false;
            Refresh();
        }

        private void DeleteDoor(int doorIndex)
        {
            RecordLevel("Delete Door");
            level.doors.RemoveAt(doorIndex);
            selectedDoorIndex = ShiftAfterRemoval(selectedDoorIndex, doorIndex);
            Refresh();
        }

        private static int ShiftAfterRemoval(int selectedIndex, int removedIndex)
        {
            if (selectedIndex == removedIndex)
            {
                return -1;
            }

            return selectedIndex > removedIndex ? selectedIndex - 1 : selectedIndex;
        }

        private void EditSelectedBlock(BlockShapeType shape, BlockColor color)
        {
            var block = level.blocks[selectedBlockIndex];
            if (shape != block.shape && !placement.CanPlaceBlock(selectedBlockIndex, shape, block.rotation, block.position))
            {
                Notify("That shape does not fit here");
                return;
            }

            RecordLevel("Edit Block");
            block.shape = shape;
            block.color = color;
            Refresh();
        }

        private void EditSelectedDoor(BoardSide side, int start, int length, BlockColor color)
        {
            if (!placement.CanPlaceDoor(selectedDoorIndex, side, start, length))
            {
                Notify("The door would overlap another door");
                return;
            }

            RecordLevelContinuous("Edit Door");
            var door = level.doors[selectedDoorIndex];
            door.side = side;
            door.start = start;
            door.length = length;
            door.color = color;
            Refresh();
        }

        private void HandleShortcuts(Event currentEvent)
        {
            if (level == null || currentEvent.type != EventType.KeyDown || EditorGUIUtility.editingTextField)
            {
                return;
            }

            if ((currentEvent.modifiers & (EventModifiers.Control | EventModifiers.Command | EventModifiers.Alt)) != 0)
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
            else if (keyCode == KeyCode.Escape && (selectedBlockIndex >= 0 || selectedDoorIndex >= 0))
            {
                ClearSelection();
            }
            else if ((keyCode == KeyCode.Delete || keyCode == KeyCode.Backspace) && selectedBlockIndex >= 0)
            {
                DeleteBlock(selectedBlockIndex);
            }
            else if ((keyCode == KeyCode.Delete || keyCode == KeyCode.Backspace) && selectedDoorIndex >= 0)
            {
                DeleteDoor(selectedDoorIndex);
            }
            else
            {
                return;
            }

            currentEvent.Use();
            Repaint();
            GUIUtility.ExitGUI();
        }

        private void SetTool(EditorTool newTool)
        {
            tool = newTool;
            isDraggingBlock = false;
            if (tool != EditorTool.Select)
            {
                ClearSelection();
            }

            Repaint();
        }

        private void SelectBlock(int blockIndex)
        {
            selectedBlockIndex = blockIndex;
            selectedDoorIndex = -1;
            Repaint();
        }

        private void SelectDoor(int doorIndex)
        {
            selectedDoorIndex = doorIndex;
            selectedBlockIndex = -1;
            isDraggingBlock = false;
            Repaint();
        }

        private void ClearSelection()
        {
            selectedBlockIndex = -1;
            selectedDoorIndex = -1;
            isDraggingBlock = false;
            Repaint();
        }

        private void SelectColor(BlockColor color)
        {
            selectedColor = color;
            if (selectedBlockIndex >= 0 && level.blocks[selectedBlockIndex].color != color)
            {
                RecordLevel("Repaint Block");
                level.blocks[selectedBlockIndex].color = color;
                Refresh();
            }
            else if (selectedDoorIndex >= 0 && level.doors[selectedDoorIndex].color != color)
            {
                RecordLevel("Repaint Door");
                level.doors[selectedDoorIndex].color = color;
                Refresh();
            }

            Repaint();
        }

        private void Rotate()
        {
            if (selectedBlockIndex < 0)
            {
                selectedRotation = BlockShapeLibrary.WrapRotation(selectedRotation + 1);
                Repaint();
                return;
            }

            var block = level.blocks[selectedBlockIndex];
            var rotation = BlockShapeLibrary.WrapRotation(block.rotation + 1);
            if (!placement.CanPlaceBlock(selectedBlockIndex, block.shape, rotation, block.position))
            {
                Notify("No room to rotate here");
                return;
            }

            RecordLevel("Rotate Block");
            block.rotation = rotation;
            Refresh();
        }

        private int GetDoorStart(BoardSide side, int index)
        {
            return Mathf.Clamp(index, 0, Mathf.Max(0, level.GetSideLength(side) - doorLength));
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

        private float GetOutlineThickness()
        {
            return Mathf.Max(2f, Mathf.Round(layout.cellSize * 0.07f));
        }

        private static Color GetIssueOutlineColor(int severity)
        {
            return severity == (int)LevelIssueSeverity.Error ? ErrorOutlineColor : WarningOutlineColor;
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

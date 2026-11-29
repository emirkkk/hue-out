using _Game.Scripts.Base.Manager;
using _Game.Scripts.Game.Gameplay.Core;
using _Game.Scripts.Game.Gameplay.View;
using UnityEngine;
using UnityEngine.EventSystems;

namespace _Game.Scripts.Game.Gameplay.Interaction
{
    public class BoardInputController : MonoBehaviour
    {
        private static readonly Plane BoardPlane = new(Vector3.up, Vector3.zero);

        [SerializeField] private Camera inputCamera;
        [SerializeField] private BoardView boardView;
        [SerializeField] private float searchRadius = 0.83f;

        private bool isDragging;
        private Vector2 grabOffset;

        private void Update()
        {
            var gameManager = App.GameManager;
            if (gameManager == null || !gameManager.IsEnabled)
            {
                isDragging = false;
                return;
            }

            ReadPointer(out var screenPosition, out var isPressed, out var wasPressedThisFrame, out var pointerId);
            var session = gameManager.Session;

            if (!isDragging)
            {
                if (wasPressedThisFrame && !IsPointerOverUi(pointerId))
                {
                    TryBeginDrag(session, screenPosition);
                }

                return;
            }

            if (!isPressed || session.DraggedBlock == null)
            {
                session.EndDrag();
                isDragging = false;
                return;
            }

            if (TryGetCell(screenPosition, out var cell))
            {
                session.Drag(cell - grabOffset);
            }
        }

        private void TryBeginDrag(LevelSession session, Vector2 screenPosition)
        {
            if (!TryGetCell(screenPosition, out var cell))
            {
                return;
            }

            var block = session.GetBlockAt(new Vector2Int(Mathf.FloorToInt(cell.x + 0.5f), Mathf.FloorToInt(cell.y + 0.5f))) ?? session.FindBlockNear(cell, searchRadius);
            if (block == null || !session.BeginDrag(block))
            {
                return;
            }

            isDragging = true;
            grabOffset = cell - block.Position;
            App.VibrationManager.Light();
        }

        private bool TryGetCell(Vector2 screenPosition, out Vector2 cell)
        {
            var ray = inputCamera.ScreenPointToRay(screenPosition);
            if (!BoardPlane.Raycast(ray, out var distance))
            {
                cell = default;
                return false;
            }

            cell = boardView.Coordinates.WorldToCell(ray.GetPoint(distance));
            return true;
        }

        private static bool IsPointerOverUi(int pointerId)
        {
            var eventSystem = EventSystem.current;
            return eventSystem != null && eventSystem.IsPointerOverGameObject(pointerId);
        }

        private static void ReadPointer(out Vector2 position, out bool isPressed, out bool wasPressedThisFrame, out int pointerId)
        {
            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                pointerId = touch.fingerId;
                position = touch.position;
                wasPressedThisFrame = touch.phase == TouchPhase.Began;
                isPressed = touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled;
                return;
            }

            pointerId = -1;
            position = Input.mousePosition;
            wasPressedThisFrame = Input.GetMouseButtonDown(0);
            isPressed = Input.GetMouseButton(0);
        }
    }
}

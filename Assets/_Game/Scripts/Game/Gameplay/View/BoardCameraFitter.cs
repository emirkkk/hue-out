using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.View
{
    public class BoardCameraFitter : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float pitch = 90f;
        [SerializeField] private float distance = 30f;
        [SerializeField] private float minOrthoSize = 7.94f;
        [SerializeField] private float referenceWidth = 1080f;
        [SerializeField] private float sideReservedPixels = 29f;
        [SerializeField] private float topReservedPixels = 390f;
        [SerializeField] private float bottomReservedPixels = 336f;

        private readonly Vector3[] corners = new Vector3[8];

        private Bounds fittedBounds;
        private bool hasBounds;
        private int fittedWidth;
        private int fittedHeight;
        private Rect fittedSafeArea;

        public void Fit(Bounds bounds)
        {
            fittedBounds = bounds;
            hasBounds = true;
            Refit();
        }

        private void LateUpdate()
        {
            if (hasBounds && (targetCamera.pixelWidth != fittedWidth || targetCamera.pixelHeight != fittedHeight || Screen.safeArea != fittedSafeArea))
            {
                Refit();
            }
        }

        private void Refit()
        {
            fittedWidth = targetCamera.pixelWidth;
            fittedHeight = targetCamera.pixelHeight;
            fittedSafeArea = Screen.safeArea;

            var rotation = Quaternion.Euler(pitch, 0f, 0f);
            var inverse = Quaternion.Inverse(rotation);
            var center = fittedBounds.center;
            FillCorners(fittedBounds);

            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for (var i = 0; i < corners.Length; i++)
            {
                var local = inverse * (corners[i] - center);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }

            var pixelScale = fittedWidth / referenceWidth;
            var leftReserved = sideReservedPixels * pixelScale + Mathf.Max(0f, fittedSafeArea.xMin);
            var rightReserved = sideReservedPixels * pixelScale + Mathf.Max(0f, Screen.width - fittedSafeArea.xMax);
            var topReserved = topReservedPixels * pixelScale + Mathf.Max(0f, Screen.height - fittedSafeArea.yMax);
            var bottomReserved = bottomReservedPixels * pixelScale + Mathf.Max(0f, fittedSafeArea.yMin);

            var availableWidth = Mathf.Max(1f, fittedWidth - leftReserved - rightReserved);
            var availableHeight = Mathf.Max(1f, fittedHeight - topReserved - bottomReserved);
            var unitsPerPixel = Mathf.Max((max.x - min.x) / availableWidth, (max.y - min.y) / availableHeight);
            var orthoSize = Mathf.Max(minOrthoSize, fittedHeight * unitsPerPixel * 0.5f);
            var worldPerPixel = orthoSize * 2f / fittedHeight;
            var bandOffset = new Vector2(leftReserved - rightReserved, bottomReserved - topReserved) * (0.5f * worldPerPixel);
            var focus = (min + max) * 0.5f - bandOffset;

            targetCamera.orthographic = true;
            targetCamera.orthographicSize = orthoSize;
            targetCamera.nearClipPlane = 0.1f;
            targetCamera.farClipPlane = distance * 2f;

            var cameraTransform = targetCamera.transform;
            cameraTransform.rotation = rotation;
            cameraTransform.position = center + rotation * new Vector3(focus.x, focus.y, -distance);
        }

        private void FillCorners(Bounds bounds)
        {
            var min = bounds.min;
            var max = bounds.max;
            for (var i = 0; i < corners.Length; i++)
            {
                corners[i] = new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
            }
        }
    }
}

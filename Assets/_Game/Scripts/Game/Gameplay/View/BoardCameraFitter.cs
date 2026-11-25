using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.View
{
    public class BoardCameraFitter : MonoBehaviour
    {
        private const int SearchIterations = 24;
        private const float MinDistance = 1f;
        private const float MaxDistance = 200f;

        [SerializeField] private Camera targetCamera;
        [SerializeField] private float pitch = 60f;
        [SerializeField] private float leftMargin = 0.05f;
        [SerializeField] private float rightMargin = 0.05f;
        [SerializeField] private float bottomMargin = 0.18f;
        [SerializeField] private float topMargin = 0.16f;

        private readonly Vector3[] corners = new Vector3[8];

        public void Fit(Bounds bounds)
        {
            var cameraTransform = targetCamera.transform;
            cameraTransform.rotation = Quaternion.Euler(pitch, 0f, 0f);
            FillCorners(bounds);

            var forward = cameraTransform.forward;
            var near = MinDistance;
            var far = MaxDistance;
            for (var i = 0; i < SearchIterations; i++)
            {
                var distance = (near + far) * 0.5f;
                cameraTransform.position = bounds.center - forward * distance;
                if (AreCornersVisible())
                {
                    far = distance;
                }
                else
                {
                    near = distance;
                }
            }

            cameraTransform.position = bounds.center - forward * far;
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

        private bool AreCornersVisible()
        {
            for (var i = 0; i < corners.Length; i++)
            {
                var viewport = targetCamera.WorldToViewportPoint(corners[i]);
                if (viewport.z <= 0f || viewport.x < leftMargin || viewport.x > 1f - rightMargin || viewport.y < bottomMargin || viewport.y > 1f - topMargin)
                {
                    return false;
                }
            }

            return true;
        }
    }
}

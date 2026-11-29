using UnityEngine;

namespace _Game.Scripts.UI.Aligning
{
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private Rect appliedSafeArea;
        private int appliedWidth;
        private int appliedHeight;

        private void Start()
        {
            ApplySafeArea();
        }

        private void Update()
        {
            if (Screen.safeArea != appliedSafeArea || Screen.width != appliedWidth || Screen.height != appliedHeight)
            {
                ApplySafeArea();
            }
        }

        private void ApplySafeArea()
        {
            var targetRect = (RectTransform)transform;
            var safeArea = Screen.safeArea;
            appliedSafeArea = safeArea;
            appliedWidth = Screen.width;
            appliedHeight = Screen.height;

            var anchorMin = safeArea.position;
            var anchorMax = safeArea.position + safeArea.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            targetRect.anchorMin = anchorMin;
            targetRect.anchorMax = anchorMax;
            targetRect.offsetMin = Vector2.zero;
            targetRect.offsetMax = Vector2.zero;
        }
    }
}

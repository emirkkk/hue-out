using DG.Tweening;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.View
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class BlockView : MonoBehaviour
    {
        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;
        private Vector3 targetPosition;
        private float followSharpness;
        private bool isExiting;
        private Sequence exitSequence;

        private void Awake()
        {
            meshFilter = GetComponent<MeshFilter>();
            meshRenderer = GetComponent<MeshRenderer>();
        }

        public void Setup(Mesh mesh, Material material, MaterialPropertyBlock propertyBlock, Vector3 position, float sharpness)
        {
            ResetView();
            meshFilter.sharedMesh = mesh;
            meshRenderer.sharedMaterial = material;
            meshRenderer.SetPropertyBlock(propertyBlock);
            followSharpness = sharpness;
            targetPosition = position;
            transform.localPosition = position;
            transform.localScale = Vector3.one;
        }

        public void SetTarget(Vector3 position)
        {
            targetPosition = position;
        }

        public void PlayExit(Vector3 offset, float duration, TweenCallback onComplete)
        {
            isExiting = true;
            exitSequence = DOTween.Sequence()
                .Append(transform.DOLocalMove(targetPosition + offset, duration).SetEase(Ease.InQuad))
                .Join(transform.DOScale(0f, duration).SetEase(Ease.InBack))
                .OnComplete(onComplete);
        }

        public void ResetView()
        {
            exitSequence?.Kill();
            exitSequence = null;
            isExiting = false;
        }

        private void Update()
        {
            if (isExiting)
            {
                return;
            }

            var blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPosition, blend);
        }

        private void OnDestroy()
        {
            exitSequence?.Kill();
        }
    }
}

using System;
using DG.Tweening;
using Lean.Pool;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.View
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class BlockView : MonoBehaviour, IPoolable
    {
        private static readonly int ClipPlaneId = Shader.PropertyToID("_ClipPlane");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock clipBlock;
        private BoardVisualConfig config;
        private Vector3 pivot;
        private Vector3 position;
        private Vector3 targetPosition;
        private Color baseColor = Color.white;
        private float hold;
        private float appliedHold = -1f;
        private bool isFollowing;
        private Tween moveTween;
        private Tween holdTween;
        private Sequence exitSequence;

        private void Awake()
        {
            meshFilter = GetComponent<MeshFilter>();
            meshRenderer = GetComponent<MeshRenderer>();
            clipBlock = new MaterialPropertyBlock();
        }

        public void Setup(Mesh mesh, Material material, MaterialPropertyBlock propertyBlock, Vector3 startPosition, BoardVisualConfig visualConfig)
        {
            ResetView();
            config = visualConfig;
            meshFilter.sharedMesh = mesh;
            meshRenderer.sharedMaterial = material;
            meshRenderer.SetPropertyBlock(propertyBlock);
            baseColor = propertyBlock.GetColor(ColorId);
            pivot = mesh.bounds.center;
            position = startPosition;
            targetPosition = startPosition;
            Apply();
        }

        public void Grab()
        {
            moveTween?.Kill();
            isFollowing = true;
            AnimateHold(1f, config.selectDuration);
        }

        public void SetTarget(Vector3 target)
        {
            targetPosition = target;
        }

        public void Release(Vector3 target)
        {
            isFollowing = false;
            targetPosition = target;
            moveTween?.Kill();
            moveTween = DOTween.To(() => position, value => position = value, target, config.snapDuration).SetEase(Ease.OutQuad);
            AnimateHold(0f, config.releaseDuration);
        }

        public void PlayExit(Vector3 alignedPosition, Vector3 offset, Vector4 clipPlane, Action<float> onTravel, TweenCallback onComplete)
        {
            isFollowing = false;
            moveTween?.Kill();
            AnimateHold(0f, config.releaseDuration);
            meshRenderer.GetPropertyBlock(clipBlock);
            clipBlock.SetVector(ClipPlaneId, clipPlane);
            meshRenderer.SetPropertyBlock(clipBlock);

            var direction = offset.normalized;
            var cellSize = config.cellSize;
            var snapDistance = Vector3.Distance(position, alignedPosition) / cellSize;
            var isPull = snapDistance > config.doorPullThreshold;
            var snapDuration = isPull ? Mathf.Max(config.doorSnapDuration, snapDistance * config.doorPullDurationPerCell) : config.doorSnapDuration;
            exitSequence = DOTween.Sequence()
                .Append(DOTween.To(() => position, value => position = value, alignedPosition, snapDuration).SetEase(isPull ? Ease.OutQuad : Ease.Linear))
                .Append(DOTween.To(() => position, value => position = value, alignedPosition + offset, config.exitDuration)
                    .SetEase(config.exitCurve)
                    .OnUpdate(() => onTravel?.Invoke(Vector3.Dot(position - alignedPosition, direction) / cellSize)))
                .OnComplete(onComplete);
        }

        public void OnSpawn()
        {
            ResetForPool();
        }

        public void OnDespawn()
        {
            ResetForPool();
        }

        public void ResetView()
        {
            moveTween?.Kill();
            holdTween?.Kill();
            exitSequence?.Kill();
            moveTween = null;
            holdTween = null;
            exitSequence = null;
            isFollowing = false;
            hold = 0f;
            appliedHold = -1f;
        }

        private void ResetForPool()
        {
            ResetView();
            config = null;
            meshFilter.sharedMesh = null;
            meshRenderer.SetPropertyBlock(null);
            baseColor = Color.white;
            pivot = Vector3.zero;
            position = Vector3.zero;
            targetPosition = Vector3.zero;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
        }

        private void AnimateHold(float target, float duration)
        {
            holdTween?.Kill();
            holdTween = DOTween.To(() => hold, value => hold = value, target, duration).SetEase(Ease.OutBack, config.selectOvershoot);
        }

        private void LateUpdate()
        {
            if (config == null)
            {
                return;
            }

            if (isFollowing)
            {
                position = ExpSmoothLimited(position, targetPosition, config.dragSmoothTime, config.dragMaxSpeed, Time.deltaTime);
            }

            Apply();
        }

        private void Apply()
        {
            var planar = 1f + (config.selectScale - 1f) * hold;
            var scale = new Vector3(planar, 1f, planar);
            transform.localScale = scale;
            transform.localPosition = position + pivot - Vector3.Scale(pivot, scale) + Vector3.up * (config.selectLift * config.cellSize * Mathf.Max(hold, 0f));
            ApplyTint();
        }

        private void ApplyTint()
        {
            if (Mathf.Approximately(hold, appliedHold))
            {
                return;
            }

            appliedHold = hold;
            meshRenderer.GetPropertyBlock(clipBlock);
            clipBlock.SetColor(ColorId, Color.LerpUnclamped(baseColor, Color.white, config.selectBrighten * Mathf.Max(hold, 0f)));
            meshRenderer.SetPropertyBlock(clipBlock);
        }

        private static Vector3 ExpSmoothLimited(Vector3 current, Vector3 target, float smoothTime, float maxSpeed, float deltaTime)
        {
            var blend = 1f - Mathf.Exp(-deltaTime / Mathf.Max(smoothTime, 0.0001f));
            return current + Vector3.ClampMagnitude((target - current) * blend, maxSpeed * deltaTime);
        }

        private void OnDestroy()
        {
            ResetView();
        }
    }
}

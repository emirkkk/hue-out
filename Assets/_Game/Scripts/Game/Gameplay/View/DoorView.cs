using Lean.Pool;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.View
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class DoorView : MonoBehaviour, IPoolable
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock propertyBlock;

        private void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            propertyBlock = new MaterialPropertyBlock();
        }

        public void Place(Vector3 localPosition, Quaternion localRotation, float scale, Color color)
        {
            transform.localPosition = localPosition;
            transform.localRotation = localRotation;
            transform.localScale = Vector3.one * scale;
            SetColor(color);
        }

        public void SetColor(Color color)
        {
            propertyBlock.SetColor(ColorId, color);
            meshRenderer.SetPropertyBlock(propertyBlock);
        }

        public void OnSpawn()
        {
            ResetView();
        }

        public void OnDespawn()
        {
            ResetView();
        }

        private void ResetView()
        {
            propertyBlock.Clear();
            meshRenderer.SetPropertyBlock(null);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
        }
    }
}

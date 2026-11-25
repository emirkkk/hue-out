using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Game.Scripts.Game.Gameplay.View
{
    public class MeshAssembler
    {
        private const int MaxShortIndexVertices = 65535;

        private readonly List<CombineInstance> instances = new(128);
        private int vertexCount;

        public void Add(Mesh mesh, Vector3 position, Quaternion rotation, float scale)
        {
            if (mesh == null)
            {
                return;
            }

            instances.Add(new CombineInstance
            {
                mesh = mesh,
                transform = Matrix4x4.TRS(position, rotation, new Vector3(scale, scale, scale))
            });
            vertexCount += mesh.vertexCount;
        }

        public void Build(Mesh target)
        {
            target.Clear();
            target.indexFormat = vertexCount > MaxShortIndexVertices ? IndexFormat.UInt32 : IndexFormat.UInt16;
            target.CombineMeshes(instances.ToArray(), true, true);
            target.RecalculateBounds();
            instances.Clear();
            vertexCount = 0;
        }
    }
}

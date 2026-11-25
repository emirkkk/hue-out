using System.Collections.Generic;
using UnityEngine;

namespace _Game.Scripts.Editor.BoardArt
{
    public class BoardArtPiece
    {
        private readonly Vector3[] vertices;
        private readonly Vector3[] normals;
        private readonly Vector2[] uvs;
        private readonly int[] triangles;

        public Bounds Bounds { get; }

        private BoardArtPiece(Vector3[] vertices, Vector3[] normals, Vector2[] uvs, int[] triangles)
        {
            this.vertices = vertices;
            this.normals = normals;
            this.uvs = uvs;
            this.triangles = triangles;

            var bounds = new Bounds(vertices[0], Vector3.zero);
            for (var i = 1; i < vertices.Length; i++)
            {
                bounds.Encapsulate(vertices[i]);
            }

            Bounds = bounds;
        }

        public static BoardArtPiece Read(GameObject model, string pieceName, Vector3 rotation)
        {
            var filter = FindFilter(model, pieceName);
            if (filter == null || filter.sharedMesh == null)
            {
                throw new KeyNotFoundException($"{model.name} has no mesh named {pieceName}");
            }

            var source = filter.sharedMesh;
            var linear = filter.transform.localToWorldMatrix;
            linear.SetColumn(3, new Vector4(0f, 0f, 0f, 1f));
            var matrix = Matrix4x4.Rotate(Quaternion.Euler(rotation)) * linear;
            var normalMatrix = matrix.inverse.transpose;

            var sourceVertices = source.vertices;
            var sourceNormals = source.normals;
            var vertices = new Vector3[sourceVertices.Length];
            var normals = new Vector3[sourceVertices.Length];
            for (var i = 0; i < sourceVertices.Length; i++)
            {
                vertices[i] = matrix.MultiplyPoint3x4(sourceVertices[i]);
                normals[i] = i < sourceNormals.Length ? normalMatrix.MultiplyVector(sourceNormals[i]).normalized : Vector3.up;
            }

            var triangles = new List<int>(source.triangles.Length);
            for (var i = 0; i < source.subMeshCount; i++)
            {
                triangles.AddRange(source.GetTriangles(i));
            }

            return new BoardArtPiece(vertices, normals, source.uv, triangles.ToArray());
        }

        public Mesh Write(Mesh target, Vector3 pivot, float scale)
        {
            var output = new Vector3[vertices.Length];
            for (var i = 0; i < vertices.Length; i++)
            {
                output[i] = (vertices[i] - pivot) * scale;
            }

            target.Clear();
            target.indexFormat = vertices.Length > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            target.vertices = output;
            target.normals = normals;
            if (uvs.Length == vertices.Length)
            {
                target.uv = uvs;
            }

            target.triangles = triangles;
            target.RecalculateBounds();
            return target;
        }

        private static MeshFilter FindFilter(GameObject model, string pieceName)
        {
            var filters = model.GetComponentsInChildren<MeshFilter>(true);
            for (var i = 0; i < filters.Length; i++)
            {
                if (filters[i].name == pieceName)
                {
                    return filters[i];
                }
            }

            return filters.Length == 1 ? filters[0] : null;
        }
    }
}

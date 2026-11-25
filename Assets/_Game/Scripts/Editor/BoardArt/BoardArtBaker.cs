using System.IO;
using _Game.Scripts.Game.Gameplay.View;
using UnityEditor;
using UnityEngine;

namespace _Game.Scripts.Editor.BoardArt
{
    public static class BoardArtBaker
    {
        [MenuItem("_Game/Bake Board Art")]
        private static void BakeFromMenu()
        {
            var guids = AssetDatabase.FindAssets("t:" + nameof(BoardArtProfile));
            if (guids.Length == 0)
            {
                Debug.LogError("BoardArtProfile asset not found");
                return;
            }

            Bake(AssetDatabase.LoadAssetAtPath<BoardArtProfile>(AssetDatabase.GUIDToAssetPath(guids[0])));
        }

        public static void Bake(BoardArtProfile profile)
        {
            var target = profile.target;
            EnsureFolder(profile.outputFolder);

            var center = BoardArtPiece.Read(profile.blockModel, profile.blockCenter, profile.blockRotation);
            var edge = BoardArtPiece.Read(profile.blockModel, profile.blockEdge, profile.blockRotation);
            var outerCorner = BoardArtPiece.Read(profile.blockModel, profile.blockOuterCorner, profile.blockRotation);
            var innerCorner = BoardArtPiece.Read(profile.blockModel, profile.blockInnerCorner, profile.blockRotation);
            var wall = BoardArtPiece.Read(profile.wallModel, profile.wallStraight, profile.wallRotation);
            var wallCorner = BoardArtPiece.Read(profile.wallModel, profile.wallCorner, profile.wallRotation);
            var door = BoardArtPiece.Read(profile.wallModel, profile.door, profile.wallRotation);
            var floor = BoardArtPiece.Read(profile.floorModel, profile.floorTile, profile.floorRotation);

            var blockScale = profile.blockQuadrantSize / center.Bounds.size.x;
            var floorLevel = edge.Bounds.min.y;
            var quadrantPivot = new Vector3(center.Bounds.center.x, floorLevel, center.Bounds.center.z);
            var cornerPivot = new Vector3(center.Bounds.min.x, floorLevel, center.Bounds.min.z);
            var wallScale = target.wallThickness / wall.Bounds.size.x;
            var floorScale = profile.floorFill / floor.Bounds.size.x;

            target.blockCenter = Save(profile, "Block_Center", center, quadrantPivot, blockScale);
            target.blockEdge = Save(profile, "Block_Edge", edge, quadrantPivot, blockScale);
            target.blockOuterCorner = Save(profile, "Block_OuterCorner", outerCorner, quadrantPivot, blockScale);
            target.blockInnerCorner = Save(profile, "Block_InnerCorner", innerCorner, cornerPivot, blockScale);
            target.blockHeight = (Mathf.Max(center.Bounds.max.y, edge.Bounds.max.y) - floorLevel) * blockScale;
            target.wallStraight = Save(profile, "Wall_Straight", wall, Vector3.zero, wallScale);
            target.wallCorner = Save(profile, "Wall_Corner", wallCorner, Vector3.zero, wallScale);
            target.door = Save(profile, "Door", door, Vector3.zero, wallScale);
            target.floorTile = Save(profile, "Floor_Tile", floor, floor.Bounds.center, floorScale);

            EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssets();
            Debug.Log($"Board art baked into {profile.outputFolder}");
        }

        private static Mesh Save(BoardArtProfile profile, string meshName, BoardArtPiece piece, Vector3 pivot, float scale)
        {
            var path = $"{profile.outputFolder}/{meshName}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = meshName };
                piece.Write(mesh, pivot, scale);
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            piece.Write(mesh, pivot, scale);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}

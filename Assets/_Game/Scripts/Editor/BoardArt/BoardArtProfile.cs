using _Game.Scripts.Game.Gameplay.View;
using UnityEngine;

namespace _Game.Scripts.Editor.BoardArt
{
    [CreateAssetMenu(fileName = "BoardArtProfile", menuName = "_Game/Board Art Profile")]
    public class BoardArtProfile : ScriptableObject
    {
        public BoardVisualConfig target;
        public string outputFolder = "Assets/_Game/Art/Generated";

        public GameObject blockModel;
        public Vector3 blockRotation = new(90f, 0f, 0f);
        public float blockQuadrantSize = 0.5f;
        public string blockCenter = "ModularBlock_Center";
        public string blockEdge = "ModularBlock_Edge";
        public string blockOuterCorner = "ModularBlock_OuterCorner";
        public string blockInnerCorner = "ModularBlock_InnerCorner";

        public GameObject wallModel;
        public Vector3 wallRotation = new(180f, 0f, 0f);
        public string wallStraight = "Wall";
        public string wallCorner = "Corner_1";
        public string door = "Door_1x1";

        public GameObject floorModel;
        public Vector3 floorRotation = Vector3.zero;
        public float floorFill = 0.975f;
        public string floorTile = "Grid";
    }
}

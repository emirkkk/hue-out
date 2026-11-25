using _Game.Scripts.Game.Gameplay.Level;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.View
{
    [CreateAssetMenu(fileName = "BoardVisualConfig", menuName = "_Game/Board Visual Config")]
    public class BoardVisualConfig : ScriptableObject
    {
        public BlockColorPalette palette;

        public Mesh blockCenter;
        public Mesh blockEdge;
        public Mesh blockOuterCorner;
        public Mesh blockInnerCorner;
        public Mesh floorTile;
        public Mesh wallStraight;
        public Mesh wallCorner;
        public Mesh door;

        public Material boardMaterial;
        public Material blockMaterial;

        public float cellSize = 1f;
        public float wallThickness = 0.5f;
        public float blockHeight = 0.8f;

        public Color lightCellColor = new(0.42f, 0.47f, 0.62f);
        public Color darkCellColor = new(0.37f, 0.42f, 0.57f);
        public Color wallColor = new(0.24f, 0.27f, 0.4f);

        public float followSharpness = 25f;
        public float exitDuration = 0.35f;

        public bool HasMeshes => blockCenter != null && blockEdge != null && blockOuterCorner != null && blockInnerCorner != null && floorTile != null && wallStraight != null && wallCorner != null && door != null;
    }
}

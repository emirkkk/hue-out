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
        public BlockView blockPrefab;
        public DoorView doorPrefab;
        public BlockDestroyFx blockDestroyFx;

        public float cellSize = 1f;
        public float wallThickness = 0.5f;
        public float blockHeight = 0.8f;

        public Color lightCellColor = new(0.42f, 0.47f, 0.62f);
        public Color darkCellColor = new(0.37f, 0.42f, 0.57f);
        public Color wallColor = new(0.24f, 0.27f, 0.4f);

        public float dragSmoothTime = 0.02f;
        public float dragMaxSpeed = 1040f;
        public float snapDuration = 0.05f;
        public float selectScale = 1.05f;
        public float selectLift = 0.15f;
        public float selectBrighten = 0.15f;
        public float selectDuration = 0.14f;
        public float releaseDuration = 0.16f;
        public float selectOvershoot = 1.6f;
        public float doorSnapDuration = 0.025f;
        public float doorPullThreshold = 0.35f;
        public float doorPullDurationPerCell = 0.14f;
        public float exitDuration = 0.238f;
        public float exitExtraDistance = 0.05f;
        public AnimationCurve exitCurve = new(new Keyframe(0f, 0f, 1.4344f, 1.4344f), new Keyframe(0.2777f, 0.2558f, 0.8185f, 0.8185f), new Keyframe(1f, 1f, 1.3893f, 1.3893f));

        public float exitClipOffset = 0.1f;

        public float exitChunksPerCell = 6f;
        public Vector2 exitChunkOutwardSpeed = new(1.3f, 6f);
        public float exitChunkSideSpeed = 0.8f;
        public Vector2 exitChunkUpSpeed = new(0.5f, 2f);
        public float exitChunkTint = 0.25f;

        public float exitSparklesPerCell = 5f;
        public Vector2 exitSparkleOutwardSpeed = new(0.5f, 4.5f);
        public float exitSparkleSideSpeed = 0.5f;
        public float exitSparkleTint = 0.6f;

        public float exitGlowPerCell = 3f;
        public float exitGlowTint = 0.35f;
        public float exitGlowAlpha = 0.6f;

        public float doorPulseTint = 0.45f;
        public float doorPulseDuration = 0.36f;
        public float doorPulsePeak = 0.17f;

        public bool HasPrefabs => blockPrefab != null && doorPrefab != null;

        public bool HasExitFx => blockDestroyFx != null;

        public bool HasMeshes => blockCenter != null && blockEdge != null && blockOuterCorner != null && blockInnerCorner != null && floorTile != null && wallStraight != null && wallCorner != null && door != null;
    }
}

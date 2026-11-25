using System.Collections.Generic;
using _Game.Scripts.Base.Manager;
using _Game.Scripts.Game.Gameplay.Core;
using _Game.Scripts.Game.Gameplay.Level;
using UnityEngine;
using UnityEngine.Pool;

namespace _Game.Scripts.Game.Gameplay.View
{
    public class BoardView : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private BoardVisualConfig config;

        private readonly List<BlockView> blockViews = new(16);
        private readonly List<MeshRenderer> activeDoors = new(8);
        private readonly MeshAssembler assembler = new();

        private Transform blockRoot;
        private Transform doorRoot;
        private MeshRenderer lightFloor;
        private MeshRenderer darkFloor;
        private MeshRenderer walls;
        private ObjectPool<BlockView> blockPool;
        private ObjectPool<MeshRenderer> doorPool;
        private BlockMeshBuilder blockMeshBuilder;
        private MaterialPropertyBlock propertyBlock;
        private LevelSession session;

        public BoardCoordinates Coordinates { get; private set; }
        public Bounds Bounds => Coordinates.GetBounds(config.wallThickness, config.blockHeight);

        private void Awake()
        {
            if (!config.HasMeshes)
            {
                Log.E($"{config.name} has missing meshes. Run _Game > Bake Board Art.", LogTags.Game);
            }

            propertyBlock = new MaterialPropertyBlock();
            blockMeshBuilder = new BlockMeshBuilder(config);
            blockRoot = CreateRoot("Blocks");
            doorRoot = CreateRoot("Doors");
            lightFloor = CreateStaticRenderer("LightFloor", config.lightCellColor);
            darkFloor = CreateStaticRenderer("DarkFloor", config.darkCellColor);
            walls = CreateStaticRenderer("Walls", config.wallColor);
            blockPool = new ObjectPool<BlockView>(CreateBlockView, OnGetPooled, OnReleaseBlock, Destroy);
            doorPool = new ObjectPool<MeshRenderer>(CreateDoor, OnGetPooled, OnReleasePooled, Destroy);
        }

        public void Bind(LevelSession newSession)
        {
            Unbind();
            session = newSession;
            Coordinates = new BoardCoordinates(session.Board.Width, session.Board.Height, config.cellSize);

            BuildFloor();
            BuildBorder();
            BuildBlocks();

            session.OnBlockMoved += HandleBlockMoved;
            session.OnBlockExited += HandleBlockExited;
        }

        private void Unbind()
        {
            if (session == null)
            {
                return;
            }

            session.OnBlockMoved -= HandleBlockMoved;
            session.OnBlockExited -= HandleBlockExited;
            session = null;

            for (var i = 0; i < activeDoors.Count; i++)
            {
                doorPool.Release(activeDoors[i]);
            }

            activeDoors.Clear();

            for (var i = 0; i < blockViews.Count; i++)
            {
                if (blockViews[i] != null)
                {
                    blockPool.Release(blockViews[i]);
                }
            }

            blockViews.Clear();
        }

        private void BuildFloor()
        {
            for (var parity = 0; parity < 2; parity++)
            {
                for (var y = 0; y < Coordinates.height; y++)
                {
                    for (var x = 0; x < Coordinates.width; x++)
                    {
                        if ((x + y) % 2 == parity)
                        {
                            assembler.Add(config.floorTile, Coordinates.CellToWorld(new Vector2(x, y)), Quaternion.identity, config.cellSize);
                        }
                    }
                }

                assembler.Build(GetMesh(parity == 0 ? lightFloor : darkFloor));
            }
        }

        private void BuildBorder()
        {
            var width = Coordinates.width;
            var height = Coordinates.height;
            var inset = config.wallThickness * 0.5f;
            var low = -0.5f - inset;
            var right = width - 0.5f + inset;
            var top = height - 0.5f + inset;

            AddCorner(low, low, -1, -1);
            AddCorner(right, low, 1, -1);
            AddCorner(right, top, 1, 1);
            AddCorner(low, top, -1, 1);

            BuildSide(BoardSide.Bottom, width, low);
            BuildSide(BoardSide.Top, width, top);
            BuildSide(BoardSide.Left, height, low);
            BuildSide(BoardSide.Right, height, right);

            assembler.Build(GetMesh(walls));
        }

        private void BuildSide(BoardSide side, int length, float offset)
        {
            var isHorizontal = side == BoardSide.Top || side == BoardSide.Bottom;
            var outward = ExitRule.GetOutwardDirection(side);
            var wallRotation = PieceRotation.FacingAxis(outward.y, -outward.x);
            var segmentLength = config.wallThickness;
            var segments = Mathf.RoundToInt(length / segmentLength);

            for (var i = 0; i < segments; i++)
            {
                var along = -0.5f + (i + 0.5f) * segmentLength;
                if (FindDoor(side, Mathf.FloorToInt(along + 0.5f)) != null)
                {
                    continue;
                }

                var cell = isHorizontal ? new Vector2(along, offset) : new Vector2(offset, along);
                assembler.Add(config.wallStraight, Coordinates.CellToWorld(cell), wallRotation, config.cellSize);
            }

            var doors = session.Doors;
            for (var i = 0; i < doors.Count; i++)
            {
                if (doors[i].Side == side)
                {
                    AddDoors(doors[i], isHorizontal, offset, PieceRotation.FacingAxis(outward.x, outward.y));
                }
            }
        }

        private void AddDoors(DoorModel door, bool isHorizontal, float offset, Quaternion rotation)
        {
            propertyBlock.SetColor(ColorId, config.palette.GetColor(door.Color));
            for (var i = 0; i < door.Length; i++)
            {
                var along = door.Start + i;
                var cell = isHorizontal ? new Vector2(along, offset) : new Vector2(offset, along);
                var doorRenderer = doorPool.Get();
                var doorTransform = doorRenderer.transform;
                doorTransform.localPosition = Coordinates.CellToWorld(cell);
                doorTransform.localRotation = rotation;
                doorTransform.localScale = Vector3.one * config.cellSize;
                doorRenderer.SetPropertyBlock(propertyBlock);
                activeDoors.Add(doorRenderer);
            }
        }

        private void AddCorner(float x, float y, int directionX, int directionY)
        {
            var position = Coordinates.CellToWorld(new Vector2(x, y));
            assembler.Add(config.wallCorner, position, PieceRotation.FacingDiagonal(directionX, directionY), config.cellSize);
        }

        private DoorModel FindDoor(BoardSide side, int index)
        {
            var doors = session.Doors;
            for (var i = 0; i < doors.Count; i++)
            {
                var door = doors[i];
                if (door.Side == side && index >= door.Start && index < door.Start + door.Length)
                {
                    return door;
                }
            }

            return null;
        }

        private void BuildBlocks()
        {
            var blocks = session.Blocks;
            for (var i = 0; i < blocks.Count; i++)
            {
                var block = blocks[i];
                var blockView = blockPool.Get();
                propertyBlock.SetColor(ColorId, config.palette.GetColor(block.Color));
                var mesh = blockMeshBuilder.Get(block.Cells);
                blockView.Setup(mesh, config.blockMaterial, propertyBlock, Coordinates.CellToWorld(block.Position), config.followSharpness);
                blockViews.Add(blockView);
            }
        }

        private void HandleBlockMoved(BlockModel block)
        {
            blockViews[block.Id].SetTarget(Coordinates.CellToWorld(block.Position));
        }

        private void HandleBlockExited(BlockModel block, DoorModel door)
        {
            var blockView = blockViews[block.Id];
            blockViews[block.Id] = null;

            var direction = ExitRule.GetOutwardDirection(door.Side);
            var span = direction.x != 0 ? block.Size.x : block.Size.y;
            var offset = Coordinates.DirectionToWorld(direction) * ((span + 1) * config.cellSize);
            blockView.PlayExit(offset, config.exitDuration, () => blockPool.Release(blockView));
        }

        private MeshRenderer CreateStaticRenderer(string rendererName, Color color)
        {
            var target = new GameObject(rendererName);
            target.transform.SetParent(transform, false);
            target.AddComponent<MeshFilter>().sharedMesh = new Mesh { name = rendererName };
            var meshRenderer = target.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = config.boardMaterial;
            propertyBlock.SetColor(ColorId, color);
            meshRenderer.SetPropertyBlock(propertyBlock);
            return meshRenderer;
        }

        private static Mesh GetMesh(MeshRenderer meshRenderer)
        {
            return meshRenderer.GetComponent<MeshFilter>().sharedMesh;
        }

        private MeshRenderer CreateDoor()
        {
            var door = new GameObject("Door");
            door.transform.SetParent(doorRoot, false);
            door.AddComponent<MeshFilter>().sharedMesh = config.door;
            var doorRenderer = door.AddComponent<MeshRenderer>();
            doorRenderer.sharedMaterial = config.boardMaterial;
            return doorRenderer;
        }

        private BlockView CreateBlockView()
        {
            var block = new GameObject("Block", typeof(MeshFilter), typeof(MeshRenderer));
            block.transform.SetParent(blockRoot, false);
            return block.AddComponent<BlockView>();
        }

        private Transform CreateRoot(string rootName)
        {
            var root = new GameObject(rootName).transform;
            root.SetParent(transform, false);
            return root;
        }

        private static void OnGetPooled(Component component)
        {
            component.gameObject.SetActive(true);
        }

        private static void OnReleasePooled(Component component)
        {
            component.gameObject.SetActive(false);
        }

        private static void OnReleaseBlock(BlockView blockView)
        {
            blockView.ResetView();
            blockView.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            Unbind();
            blockMeshBuilder?.Dispose();
            DestroyStaticMesh(lightFloor);
            DestroyStaticMesh(darkFloor);
            DestroyStaticMesh(walls);
        }

        private static void DestroyStaticMesh(MeshRenderer meshRenderer)
        {
            if (meshRenderer != null)
            {
                Destroy(GetMesh(meshRenderer));
            }
        }
    }
}

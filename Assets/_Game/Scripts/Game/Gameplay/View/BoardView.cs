using System.Collections.Generic;
using _Game.Scripts.Base.Manager;
using _Game.Scripts.Game.Gameplay.Core;
using _Game.Scripts.Game.Gameplay.Level;
using DG.Tweening;
using Lean.Pool;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.View
{
    public class BoardView : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private BoardVisualConfig config;

        private readonly List<BlockView> blockViews = new(16);
        private readonly List<DoorView> activeDoors = new(8);
        private readonly Dictionary<DoorModel, int> doorRendererStarts = new(8);
        private readonly Dictionary<DoorModel, Tween> doorPulses = new(8);
        private readonly MeshAssembler assembler = new();

        private Transform blockRoot;
        private Transform doorRoot;
        private MeshRenderer lightFloor;
        private MeshRenderer darkFloor;
        private MeshRenderer walls;
        private LeanGameObjectPool blockPool;
        private LeanGameObjectPool doorPool;
        private LeanGameObjectPool fxPool;
        private BlockMeshBuilder blockMeshBuilder;
        private MaterialPropertyBlock propertyBlock;
        private IReadOnlyLevelSession session;
        private Transform fxRoot;
        private System.Action<BlockDestroyFx> onFxFinished;
        private System.Action<BlockExitTracker> onExitFinished;

        public BoardCoordinates Coordinates { get; private set; }
        public Bounds Bounds => Coordinates.GetBounds(config.wallThickness, config.blockHeight);

        private void Awake()
        {
            if (!config.HasMeshes)
            {
                Log.E($"{config.name} has missing meshes. Run _Game > Bake Board Art.", LogTags.Game);
            }

            if (!config.HasPrefabs)
            {
                Log.E($"{config.name} has missing block or door prefabs. Run _Game > Create Board Prefabs.", LogTags.Game);
            }

            if (!config.HasExitFx)
            {
                Log.E($"{config.name} has no block destroy fx. Run _Game > Create Board Prefabs.", LogTags.Game);
            }

            propertyBlock = new MaterialPropertyBlock();
            blockMeshBuilder = new BlockMeshBuilder(config);
            blockRoot = CreateRoot("Blocks");
            doorRoot = CreateRoot("Doors");
            fxRoot = CreateRoot("Fx");
            onExitFinished = HandleExitFinished;
            onFxFinished = HandleFxFinished;
            lightFloor = CreateStaticRenderer("LightFloor", config.lightCellColor);
            darkFloor = CreateStaticRenderer("DarkFloor", config.darkCellColor);
            walls = CreateStaticRenderer("Walls", config.wallColor);
            blockPool = CreatePool("BlockPool", config.blockPrefab);
            doorPool = CreatePool("DoorPool", config.doorPrefab);
            fxPool = CreatePool("BlockDestroyFxPool", config.blockDestroyFx);
        }

        public void Bind(IReadOnlyLevelSession newSession)
        {
            Unbind(true);
            session = newSession;
            Coordinates = new BoardCoordinates(session.Width, session.Height, config.cellSize);

            BuildFloor();
            BuildBorder();
            BuildBlocks();

            session.OnBlockGrabbed += HandleBlockGrabbed;
            session.OnBlockMoved += HandleBlockMoved;
            session.OnBlockReleased += HandleBlockReleased;
            session.OnBlockExited += HandleBlockExited;
        }

        private void Unbind(bool despawnViews)
        {
            if (session == null)
            {
                return;
            }

            session.OnBlockGrabbed -= HandleBlockGrabbed;
            session.OnBlockMoved -= HandleBlockMoved;
            session.OnBlockReleased -= HandleBlockReleased;
            session.OnBlockExited -= HandleBlockExited;
            session = null;

            foreach (var pulse in doorPulses.Values)
            {
                pulse.Kill();
            }

            doorPulses.Clear();
            doorRendererStarts.Clear();

            if (despawnViews)
            {
                for (var i = 0; i < activeDoors.Count; i++)
                {
                    Despawn(doorPool, activeDoors[i]);
                }

                for (var i = 0; i < blockViews.Count; i++)
                {
                    Despawn(blockPool, blockViews[i]);
                }
            }

            activeDoors.Clear();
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
            var color = config.palette.GetColor(door.Color);
            doorRendererStarts[door] = activeDoors.Count;
            for (var i = 0; i < door.Length; i++)
            {
                var along = door.Start + i;
                var cell = isHorizontal ? new Vector2(along, offset) : new Vector2(offset, along);
                var doorView = Spawn<DoorView>(doorPool, doorRoot);
                if (doorView == null)
                {
                    continue;
                }

                doorView.Place(Coordinates.CellToWorld(cell), rotation, config.cellSize, color);
                activeDoors.Add(doorView);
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
                var blockView = Spawn<BlockView>(blockPool, blockRoot);
                if (blockView == null)
                {
                    blockViews.Add(null);
                    continue;
                }

                propertyBlock.SetColor(ColorId, config.palette.GetColor(block.Color));
                var mesh = blockMeshBuilder.Get(block.Cells);
                blockView.Setup(mesh, config.blockMaterial, propertyBlock, Coordinates.CellToWorld(block.Position), config);
                blockViews.Add(blockView);
            }
        }

        private void HandleBlockGrabbed(IBlockState block)
        {
            var blockView = blockViews[block.Id];
            if (blockView != null)
            {
                blockView.Grab();
            }
        }

        private void HandleBlockMoved(IBlockState block)
        {
            var blockView = blockViews[block.Id];
            if (blockView == null)
            {
                return;
            }

            var position = block == session.DraggedBlock ? session.DragPosition : (Vector2)block.Position;
            blockView.SetTarget(Coordinates.CellToWorld(position));
        }

        private void HandleBlockReleased(IBlockState block)
        {
            var blockView = blockViews[block.Id];
            if (blockView != null)
            {
                blockView.Release(Coordinates.CellToWorld(block.Position));
            }
        }

        private void HandleBlockExited(IBlockState block, DoorModel door)
        {
            var blockView = blockViews[block.Id];
            blockViews[block.Id] = null;
            if (blockView == null)
            {
                return;
            }

            var direction = ExitRule.GetOutwardDirection(door.Side);
            var isVertical = direction.y != 0;
            var outward = Coordinates.DirectionToWorld(direction);
            var span = isVertical ? block.Size.y : block.Size.x;
            var offset = outward * ((span + config.exitClipOffset + config.exitExtraDistance) * config.cellSize);
            var edge = GetExitEdge(door.Side);
            var origin = Coordinates.CellToWorld(isVertical ? new Vector2(0f, edge) : new Vector2(edge, 0f));
            var side = isVertical ? Vector3.right : Vector3.forward;

            var tracker = LeanClassPool<BlockExitTracker>.Spawn() ?? new BlockExitTracker();
            tracker.Begin(config, onExitFinished, blockView, block, direction, outward, side, config.palette.GetColor(block.Color));
            var fx = Spawn<BlockDestroyFx>(fxPool, fxRoot);
            if (fx != null)
            {
                fx.Begin(origin + side * (tracker.LateralCenter * config.cellSize), config.cellSize, onFxFinished);
                tracker.AttachFx(fx);
            }

            var worldNormal = transform.TransformDirection(outward).normalized;
            var worldPoint = transform.TransformPoint(origin);
            var clipPlane = new Vector4(worldNormal.x, worldNormal.y, worldNormal.z, Vector3.Dot(worldNormal, worldPoint));
            blockView.PlayExit(Coordinates.CellToWorld(block.Position), offset, clipPlane, tracker.OnTravel, tracker.OnComplete);
            PulseDoor(door);
        }

        private void HandleExitFinished(BlockExitTracker tracker)
        {
            Despawn(blockPool, tracker.View);
            LeanClassPool<BlockExitTracker>.Despawn(tracker);
        }

        private void HandleFxFinished(BlockDestroyFx fx)
        {
            Despawn(fxPool, fx);
        }

        private LeanGameObjectPool CreatePool(string poolName, Component prefab)
        {
            if (prefab == null)
            {
                return null;
            }

            var poolObject = new GameObject(poolName);
            poolObject.transform.SetParent(transform, false);
            var pool = poolObject.AddComponent<LeanGameObjectPool>();
            pool.Notification = LeanGameObjectPool.NotificationType.IPoolable;
            pool.Prefab = prefab.gameObject;
            return pool;
        }

        private static T Spawn<T>(LeanGameObjectPool pool, Transform parent) where T : Component
        {
            if (pool == null)
            {
                return null;
            }

            var clone = pool.Spawn(parent);
            return clone != null ? clone.GetComponent<T>() : null;
        }

        private static void Despawn(LeanGameObjectPool pool, Component clone)
        {
            if (pool != null && clone != null)
            {
                pool.Despawn(clone.gameObject);
            }
        }

        private float GetExitEdge(BoardSide side)
        {
            return side switch
            {
                BoardSide.Top => Coordinates.height - 0.5f + config.exitClipOffset,
                BoardSide.Bottom => -0.5f - config.exitClipOffset,
                BoardSide.Left => -0.5f - config.exitClipOffset,
                _ => Coordinates.width - 0.5f + config.exitClipOffset
            };
        }

        private void PulseDoor(DoorModel door)
        {
            if (!doorRendererStarts.TryGetValue(door, out var start))
            {
                return;
            }

            if (doorPulses.TryGetValue(door, out var running))
            {
                running.Kill();
            }

            var baseColor = config.palette.GetColor(door.Color);
            var peakColor = Color.Lerp(baseColor, Color.white, config.doorPulseTint);
            var peak = Mathf.Clamp(config.doorPulsePeak / Mathf.Max(config.doorPulseDuration, 0.0001f), 0.01f, 0.99f);
            var time = 0f;
            doorPulses[door] = DOTween.To(() => time, value =>
                {
                    time = value;
                    var amount = time < peak ? time / peak : 1f - (time - peak) / (1f - peak);
                    SetDoorColor(door, start, Color.Lerp(baseColor, peakColor, amount * amount * (3f - 2f * amount)));
                }, 1f, config.doorPulseDuration)
                .SetEase(Ease.Linear);
        }

        private void SetDoorColor(DoorModel door, int start, Color color)
        {
            var end = Mathf.Min(start + door.Length, activeDoors.Count);
            for (var i = start; i < end; i++)
            {
                activeDoors[i].SetColor(color);
            }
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

        private Transform CreateRoot(string rootName)
        {
            var root = new GameObject(rootName).transform;
            root.SetParent(transform, false);
            return root;
        }

        private void OnDestroy()
        {
            Unbind(false);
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

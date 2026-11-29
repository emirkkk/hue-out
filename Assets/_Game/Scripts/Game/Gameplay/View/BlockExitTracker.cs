using System;
using _Game.Scripts.Game.Gameplay.Core;
using DG.Tweening;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.View
{
    public class BlockExitTracker
    {
        private const int Capacity = 16;
        private const float CellExtent = 0.45f;

        private readonly float[] depths = new float[Capacity];
        private readonly float[] laterals = new float[Capacity];
        private readonly float[] chunkCarry = new float[Capacity];
        private readonly float[] sparkleCarry = new float[Capacity];
        private BoardVisualConfig config;
        private Action<BlockExitTracker> onFinished;

        private int count;
        private float travelled;
        private float maxDepth;
        private float height;
        private Color color;
        private Vector3 outward;
        private Vector3 side;

        public BlockView View { get; private set; }
        public BlockDestroyFx Fx { get; private set; }
        public Action<float> OnTravel { get; }
        public TweenCallback OnComplete { get; }

        public BlockExitTracker()
        {
            OnTravel = Advance;
            OnComplete = Finish;
        }

        public void Begin(BoardVisualConfig visualConfig, Action<BlockExitTracker> finished, BlockView view, IBlockState block, Vector2Int direction, Vector3 outwardDirection, Vector3 sideDirection, Color blockColor)
        {
            config = visualConfig;
            onFinished = finished;
            View = view;
            Fx = null;
            outward = outwardDirection;
            side = sideDirection;
            color = blockColor;
            height = config.blockHeight / Mathf.Max(config.cellSize, 0.0001f);
            travelled = 0f;
            maxDepth = 0f;

            var cells = block.Cells;
            var size = block.Size;
            var isVertical = direction.y != 0;
            count = Mathf.Min(cells.Count, Capacity);
            LateralMin = float.MaxValue;
            LateralMax = float.MinValue;
            for (var i = 0; i < count; i++)
            {
                var cell = cells[i];
                depths[i] = direction.y > 0 ? size.y - 1 - cell.y
                    : direction.y < 0 ? cell.y
                    : direction.x > 0 ? size.x - 1 - cell.x
                    : cell.x;
                laterals[i] = isVertical ? block.Position.x + cell.x : block.Position.y + cell.y;
                chunkCarry[i] = 0f;
                sparkleCarry[i] = 0f;
                maxDepth = Mathf.Max(maxDepth, depths[i]);
                LateralMin = Mathf.Min(LateralMin, laterals[i]);
                LateralMax = Mathf.Max(LateralMax, laterals[i]);
            }
        }

        public float LateralMin { get; private set; }
        public float LateralMax { get; private set; }
        public float LateralCenter => (LateralMin + LateralMax) * 0.5f;

        public void AttachFx(BlockDestroyFx fx)
        {
            Fx = fx;
            if (fx == null || count == 0)
            {
                return;
            }

            var width = LateralMax - LateralMin + 1f;
            var extent = Mathf.Max(0f, width * 0.5f - 0.3f);
            var glows = Mathf.Max(1, Mathf.RoundToInt(width * config.exitGlowPerCell));
            var tint = Color.Lerp(color, Color.white, config.exitGlowTint);
            tint.a = config.exitGlowAlpha;
            for (var i = 0; i < glows; i++)
            {
                var along = glows > 1 ? Mathf.Lerp(-extent, extent, (i + UnityEngine.Random.Range(0.25f, 0.75f)) / glows) : 0f;
                fx.EmitGlow(side * along + Vector3.up * (0.5f * height), tint);
            }
        }

        private void Advance(float distance)
        {
            if (Fx == null || config == null || distance <= travelled)
            {
                return;
            }

            var center = LateralCenter;
            for (var i = 0; i < count; i++)
            {
                var start = depths[i] + config.exitClipOffset;
                var overlap = Mathf.Clamp01(distance - start) - Mathf.Clamp01(travelled - start);
                if (overlap <= 0f)
                {
                    continue;
                }

                var lateral = laterals[i] - center;

                chunkCarry[i] += overlap * config.exitChunksPerCell;
                var chunks = (int)chunkCarry[i];
                chunkCarry[i] -= chunks;
                for (var c = 0; c < chunks; c++)
                {
                    EmitChunk(lateral);
                }

                sparkleCarry[i] += overlap * config.exitSparklesPerCell;
                var sparkles = (int)sparkleCarry[i];
                sparkleCarry[i] -= sparkles;
                for (var s = 0; s < sparkles; s++)
                {
                    EmitSparkle(lateral);
                }
            }

            travelled = distance;
        }

        private void EmitChunk(float lateral)
        {
            var position = side * (lateral + UnityEngine.Random.Range(-CellExtent, CellExtent)) + Vector3.up * (UnityEngine.Random.Range(0.15f, 0.85f) * height);
            var velocity = outward * UnityEngine.Random.Range(config.exitChunkOutwardSpeed.x, config.exitChunkOutwardSpeed.y)
                           + side * UnityEngine.Random.Range(-config.exitChunkSideSpeed, config.exitChunkSideSpeed)
                           + Vector3.up * UnityEngine.Random.Range(config.exitChunkUpSpeed.x, config.exitChunkUpSpeed.y);
            Fx.EmitChunk(position, velocity, Color.Lerp(color, Color.white, UnityEngine.Random.Range(0f, config.exitChunkTint)));
        }

        private void EmitSparkle(float lateral)
        {
            var position = side * (lateral + UnityEngine.Random.Range(-CellExtent, CellExtent)) + Vector3.up * (UnityEngine.Random.Range(0.3f, 1.1f) * height);
            var velocity = outward * UnityEngine.Random.Range(config.exitSparkleOutwardSpeed.x, config.exitSparkleOutwardSpeed.y)
                           + side * UnityEngine.Random.Range(-config.exitSparkleSideSpeed, config.exitSparkleSideSpeed);
            Fx.EmitSparkle(position, velocity, Color.Lerp(color, Color.white, config.exitSparkleTint));
        }

        private void Finish()
        {
            if (config != null)
            {
                Advance(maxDepth + 1f + config.exitClipOffset);
            }

            if (Fx != null)
            {
                Fx.StopEmitting();
            }

            count = 0;
            var finished = onFinished;
            onFinished = null;
            finished?.Invoke(this);
            View = null;
            Fx = null;
            config = null;
        }
    }
}

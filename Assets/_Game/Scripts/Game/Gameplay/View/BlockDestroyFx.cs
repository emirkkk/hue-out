using System;
using Lean.Pool;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.View
{
    public class BlockDestroyFx : MonoBehaviour, IPoolable
    {
        [SerializeField] private ParticleSystem chunks;
        [SerializeField] private ParticleSystem sparkles;
        [SerializeField] private ParticleSystem glows;

        private ParticleSystem.EmitParams emitParams;
        private Action<BlockDestroyFx> onFinished;
        private bool isDraining;

        public void Begin(Vector3 localPosition, float scale, Action<BlockDestroyFx> finished)
        {
            ResetState();
            transform.localPosition = localPosition;
            transform.localScale = Vector3.one * scale;
            onFinished = finished;
            Play(chunks);
            Play(sparkles);
            Play(glows);
        }

        public void EmitChunk(Vector3 position, Vector3 velocity, Color color)
        {
            Emit(chunks, position, velocity, color);
        }

        public void EmitSparkle(Vector3 position, Vector3 velocity, Color color)
        {
            Emit(sparkles, position, velocity, color);
        }

        public void EmitGlow(Vector3 position, Color color)
        {
            Emit(glows, position, Vector3.zero, color);
        }

        public void StopEmitting()
        {
            isDraining = true;
            Stop(chunks, ParticleSystemStopBehavior.StopEmitting);
            Stop(sparkles, ParticleSystemStopBehavior.StopEmitting);
            Stop(glows, ParticleSystemStopBehavior.StopEmitting);
        }

        public void OnSpawn()
        {
            ResetState();
        }

        public void OnDespawn()
        {
            ResetState();
        }

        public void ResetState()
        {
            isDraining = false;
            onFinished = null;
            Stop(chunks, ParticleSystemStopBehavior.StopEmittingAndClear);
            Stop(sparkles, ParticleSystemStopBehavior.StopEmittingAndClear);
            Stop(glows, ParticleSystemStopBehavior.StopEmittingAndClear);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (!isDraining || IsAlive(chunks) || IsAlive(sparkles) || IsAlive(glows))
            {
                return;
            }

            isDraining = false;
            var finished = onFinished;
            onFinished = null;
            finished?.Invoke(this);
        }

        private void Emit(ParticleSystem system, Vector3 position, Vector3 velocity, Color color)
        {
            if (system == null)
            {
                return;
            }

            emitParams.position = position;
            emitParams.velocity = velocity;
            emitParams.startColor = color;
            system.Emit(emitParams, 1);
        }

        private static void Play(ParticleSystem system)
        {
            if (system != null)
            {
                system.Play(false);
            }
        }

        private static void Stop(ParticleSystem system, ParticleSystemStopBehavior behavior)
        {
            if (system != null)
            {
                system.Stop(false, behavior);
                if (behavior == ParticleSystemStopBehavior.StopEmittingAndClear)
                {
                    system.Clear(false);
                }
            }
        }

        private static bool IsAlive(ParticleSystem system)
        {
            return system != null && system.IsAlive(false);
        }
    }
}

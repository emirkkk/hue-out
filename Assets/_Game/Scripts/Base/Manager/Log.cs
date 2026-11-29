using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace _Game.Scripts.Base.Manager
{
    public static class Log
    {
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void D(string message, string tag)
        {
            Debug.Log($"[{tag}] {message}");
        }

        public static void W(string message, string tag)
        {
            Debug.LogWarning($"[{tag}] {message}");
        }

        public static void E(string message, string tag)
        {
            Debug.LogError($"[{tag}] {message}");
        }
    }
}

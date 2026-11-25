using UnityEditor;
using UnityEngine;

namespace _Game.Scripts.Editor.BoardArt
{
    [CustomEditor(typeof(BoardArtProfile))]
    public class BoardArtProfileEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            if (GUILayout.Button("Bake", GUILayout.Height(32f)))
            {
                BoardArtBaker.Bake((BoardArtProfile)target);
            }
        }
    }
}

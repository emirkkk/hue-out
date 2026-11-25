using System;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.Level
{
    [CreateAssetMenu(fileName = "BlockColorPalette", menuName = "_Game/Block Color Palette")]
    public class BlockColorPalette : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public BlockColor blockColor;
            public Color color;
        }

        public Entry[] entries = Array.Empty<Entry>();

        public Color GetColor(BlockColor blockColor)
        {
            return entries[(int)blockColor].color;
        }

        private void OnValidate()
        {
            var colors = (BlockColor[])Enum.GetValues(typeof(BlockColor));
            if (entries.Length != colors.Length)
            {
                Array.Resize(ref entries, colors.Length);
            }

            for (var i = 0; i < colors.Length; i++)
            {
                entries[i].blockColor = colors[i];
            }
        }
    }
}

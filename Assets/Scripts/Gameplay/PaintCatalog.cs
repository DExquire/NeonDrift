using NeonDrift.Core;
using UnityEngine;

namespace NeonDrift.Gameplay
{
    /// <summary>Cosmetic car paints unlocked by total stars.</summary>
    public static class PaintCatalog
    {
        public static readonly string[] Names = { "Cyber Cyan", "Hot Magenta", "Acid Lime", "Solar Gold", "Ultra Violet" };
        public static readonly Color[] Colors = { Palette.Cyan, Palette.Magenta, Palette.Lime, Palette.Yellow, Palette.Purple };
        public static readonly int[] RequiredStars = { 0, 5, 12, 20, 30 };

        public static int Count { get { return Names.Length; } }

        public static bool IsUnlocked(int index)
        {
            return SaveSystem.TotalStars >= RequiredStars[index];
        }

        public static Color Current
        {
            get
            {
                int i = Mathf.Clamp(SaveSystem.Data.Paint, 0, Count - 1);
                return IsUnlocked(i) ? Colors[i] : Colors[0];
            }
        }
    }
}

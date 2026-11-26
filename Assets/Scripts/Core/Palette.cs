using UnityEngine;

namespace NeonDrift.Core
{
    /// <summary>Synthwave palette shared by world, FX and UI so everything reads as one style.</summary>
    public static class Palette
    {
        public static readonly Color Night = Hex(0x0B0620);
        public static readonly Color DeepPurple = Hex(0x1A0B3D);
        public static readonly Color Panel = new Color(0.07f, 0.04f, 0.16f, 0.92f);
        public static readonly Color PanelLight = Hex(0x2A1660);
        public static readonly Color Magenta = Hex(0xFF2BD6);
        public static readonly Color Cyan = Hex(0x22E6FF);
        public static readonly Color Yellow = Hex(0xFFD23F);
        public static readonly Color Orange = Hex(0xFF7A2B);
        public static readonly Color Purple = Hex(0x8B3DFF);
        public static readonly Color Lime = Hex(0x7CFF4F);
        public static readonly Color Red = Hex(0xFF3355);
        public static readonly Color PoliceBlue = Hex(0x2F6BFF);
        public static readonly Color Text = Hex(0xF4ECFF);
        public static readonly Color TextDim = Hex(0x9C8CC8);
        public static readonly Color Asphalt = Hex(0x15131F);
        public static readonly Color Sidewalk = Hex(0x2B2740);

        public static readonly Color[] NeonSet = { Magenta, Cyan, Yellow, Purple, Lime, Orange };

        public static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}

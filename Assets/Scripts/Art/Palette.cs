using UnityEngine;

namespace CockroachCannon
{
    /// <summary>Flat, saturated Flash-era palette. One dark "ink" colour is used for every outline.</summary>
    public static class Palette
    {
        static Color Hex(uint rgb, float a = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, a);

        public static readonly Color Ink = Hex(0x2B1B12);
        public static readonly Color Sky = Hex(0x86CFF2);
        public static readonly Color Cream = Hex(0xFFF3D6);
        public static readonly Color CreamDark = Hex(0xE9D3A6);
        public static readonly Color Yellow = Hex(0xFFD23F);
        public static readonly Color Orange = Hex(0xFF8A2B);
        public static readonly Color Red = Hex(0xE5483B);
        public static readonly Color Green = Hex(0x5DBB46);
        public static readonly Color GreenDark = Hex(0x3F8F2F);
        public static readonly Color Blue = Hex(0x3E8EDE);
        public static readonly Color White = Hex(0xFFFDF7);

        public static readonly Color RoachShell = Hex(0x8B4A1F);
        public static readonly Color RoachShellDark = Hex(0x63320F);
        public static readonly Color RoachHead = Hex(0xA35C2A);
        public static readonly Color RoachLeg = Hex(0x4E2A10);
        public static readonly Color RoachHighlight = Hex(0xB9733B);

        public static readonly Color Wood = Hex(0xC98B4A);
        public static readonly Color WoodDark = Hex(0x8F5A2A);
        public static readonly Color WoodLight = Hex(0xE0AE6E);
        public static readonly Color Steel = Hex(0x47536B);
        public static readonly Color SteelDark = Hex(0x2F384A);
        public static readonly Color SteelLight = Hex(0x7D8BA6);
        public static readonly Color Silver = Hex(0xD3D8E0);
        public static readonly Color SilverDark = Hex(0xA4ADBB);
        public static readonly Color Brick = Hex(0xB9472F);
        public static readonly Color Mortar = Hex(0xE8D8C0);

        public static readonly Color Grass = Hex(0x6CC24A);
        public static readonly Color GrassDark = Hex(0x4E9B33);
        public static readonly Color Dirt = Hex(0x9A6B3F);
        public static readonly Color DirtDark = Hex(0x7A5230);
        public static readonly Color Goo = Hex(0xC4D64A);
    }
}

using UnityEngine;

namespace DrownedTalcum.EditorTools
{
    public enum Shape { Box, Cylinder, Limb }
    public enum Group { Frame, Slide, Magazine, RightHand, LeftHand, Suppressor, LongMagazine }
    public enum Tint { Metal, DarkMetal, Grip, Skin, Sleeve, Glove }

    /// <summary>
    /// Кирпичик заглушки. Метры, ствол смотрит по +Z, начало координат в верхней части рукояти.
    /// Box: центр, размер, поворот. Cylinder: центр, (диаметр, длина, диаметр), поворот. Limb: от точки a к точке b, диаметр в size.x.
    /// </summary>
    public readonly struct Part
    {
        public readonly string name;
        public readonly Group group;
        public readonly Shape shape;
        public readonly Tint tint;
        public readonly Vector3 a, b, size;

        public Part(string name, Group group, Shape shape, Tint tint, Vector3 a, Vector3 b, Vector3 size)
        {
            this.name = name;
            this.group = group;
            this.shape = shape;
            this.tint = tint;
            this.a = a;
            this.b = b;
            this.size = size;
        }
    }

    public static class Blockout
    {
        public static readonly Vector3 Muzzle = new Vector3(0f, 0.03f, 0.15f);
        public static readonly Vector3 Sight = new Vector3(0f, 0.053f, -0.045f);

        // Для Box и Cylinder: a = центр, b = поворот в градусах.
        public static readonly Part[] Parts =
        {
            new Part("Slide", Group.Slide, Shape.Box, Tint.Metal, V(0f, 0.03f, 0.045f), V(0f, 0f, 0f), V(0.028f, 0.03f, 0.195f)),
            new Part("RearSightLeft", Group.Slide, Shape.Box, Tint.DarkMetal, V(-0.007f, 0.049f, -0.045f), V(0f, 0f, 0f), V(0.006f, 0.009f, 0.008f)),
            new Part("RearSightRight", Group.Slide, Shape.Box, Tint.DarkMetal, V(0.007f, 0.049f, -0.045f), V(0f, 0f, 0f), V(0.006f, 0.009f, 0.008f)),
            new Part("FrontSight", Group.Slide, Shape.Box, Tint.DarkMetal, V(0f, 0.049f, 0.135f), V(0f, 0f, 0f), V(0.004f, 0.009f, 0.008f)),

            new Part("Barrel", Group.Frame, Shape.Cylinder, Tint.DarkMetal, V(0f, 0.03f, 0.1f), V(90f, 0f, 0f), V(0.014f, 0.095f, 0.014f)),
            new Part("Frame", Group.Frame, Shape.Box, Tint.DarkMetal, V(0f, 0.006f, 0.04f), V(0f, 0f, 0f), V(0.026f, 0.02f, 0.175f)),
            new Part("Grip", Group.Frame, Shape.Box, Tint.Grip, V(0f, -0.045f, -0.03f), V(14f, 0f, 0f), V(0.028f, 0.105f, 0.045f)),
            new Part("GuardFront", Group.Frame, Shape.Box, Tint.DarkMetal, V(0f, -0.018f, 0.052f), V(0f, 0f, 0f), V(0.008f, 0.034f, 0.005f)),
            new Part("GuardBottom", Group.Frame, Shape.Box, Tint.DarkMetal, V(0f, -0.034f, 0.024f), V(0f, 0f, 0f), V(0.008f, 0.005f, 0.06f)),
            new Part("Trigger", Group.Frame, Shape.Box, Tint.Metal, V(0f, -0.014f, 0.022f), V(-12f, 0f, 0f), V(0.006f, 0.022f, 0.005f)),

            new Part("MagazineBody", Group.Magazine, Shape.Box, Tint.DarkMetal, V(0f, -0.05f, -0.031f), V(14f, 0f, 0f), V(0.02f, 0.105f, 0.034f)),
            new Part("MagazineBase", Group.Magazine, Shape.Box, Tint.Metal, V(0f, -0.1f, -0.044f), V(14f, 0f, 0f), V(0.03f, 0.009f, 0.05f)),
            new Part("LongBody", Group.LongMagazine, Shape.Box, Tint.DarkMetal, V(0f, -0.122f, -0.049f), V(14f, 0f, 0f), V(0.024f, 0.05f, 0.04f)),
            new Part("LongBase", Group.LongMagazine, Shape.Box, Tint.Metal, V(0f, -0.147f, -0.055f), V(14f, 0f, 0f), V(0.03f, 0.009f, 0.05f)),

            new Part("SuppressorBody", Group.Suppressor, Shape.Cylinder, Tint.DarkMetal, V(0f, 0.03f, 0.21f), V(90f, 0f, 0f), V(0.034f, 0.13f, 0.034f)),

            new Part("RightPalm", Group.RightHand, Shape.Box, Tint.Glove, V(0.021f, -0.04f, -0.043f), V(14f, 0f, 0f), V(0.022f, 0.08f, 0.055f)),
            new Part("RightWeb", Group.RightHand, Shape.Box, Tint.Glove, V(0.002f, -0.012f, -0.062f), V(14f, 0f, 0f), V(0.04f, 0.026f, 0.022f)),
            new Part("RightThumb", Group.RightHand, Shape.Limb, Tint.Skin, V(-0.019f, -0.008f, -0.055f), V(-0.022f, 0f, -0.002f), V(0.017f, 0f, 0f)),
            new Part("RightIndex", Group.RightHand, Shape.Limb, Tint.Skin, V(0.024f, -0.012f, -0.02f), V(0.012f, -0.014f, 0.03f), V(0.016f, 0f, 0f)),
            new Part("RightMiddle", Group.RightHand, Shape.Limb, Tint.Skin, V(0.024f, -0.038f, -0.014f), V(-0.014f, -0.038f, 0.006f), V(0.017f, 0f, 0f)),
            new Part("RightRing", Group.RightHand, Shape.Limb, Tint.Skin, V(0.024f, -0.056f, -0.018f), V(-0.014f, -0.056f, 0.001f), V(0.017f, 0f, 0f)),
            new Part("RightPinky", Group.RightHand, Shape.Limb, Tint.Skin, V(0.022f, -0.073f, -0.022f), V(-0.012f, -0.073f, -0.004f), V(0.015f, 0f, 0f)),
            new Part("RightWrist", Group.RightHand, Shape.Limb, Tint.Glove, V(0.018f, -0.045f, -0.06f), V(0.04f, -0.075f, -0.13f), V(0.05f, 0f, 0f)),
            new Part("RightSleeve", Group.RightHand, Shape.Limb, Tint.Sleeve, V(0.04f, -0.078f, -0.125f), V(0.12f, -0.2f, -0.4f), V(0.085f, 0f, 0f)),

            new Part("LeftPalm", Group.LeftHand, Shape.Box, Tint.Glove, V(-0.031f, -0.045f, -0.02f), V(14f, 12f, 0f), V(0.022f, 0.075f, 0.055f)),
            new Part("LeftThumb", Group.LeftHand, Shape.Limb, Tint.Skin, V(-0.033f, -0.016f, -0.025f), V(-0.025f, -0.002f, 0.04f), V(0.017f, 0f, 0f)),
            new Part("LeftIndex", Group.LeftHand, Shape.Limb, Tint.Skin, V(-0.03f, -0.044f, 0.012f), V(0.02f, -0.044f, 0.02f), V(0.016f, 0f, 0f)),
            new Part("LeftMiddle", Group.LeftHand, Shape.Limb, Tint.Skin, V(-0.03f, -0.061f, 0.008f), V(0.02f, -0.061f, 0.015f), V(0.017f, 0f, 0f)),
            new Part("LeftRing", Group.LeftHand, Shape.Limb, Tint.Skin, V(-0.03f, -0.078f, 0.003f), V(0.018f, -0.078f, 0.009f), V(0.016f, 0f, 0f)),
            new Part("LeftWrist", Group.LeftHand, Shape.Limb, Tint.Glove, V(-0.038f, -0.06f, -0.035f), V(-0.075f, -0.09f, -0.1f), V(0.05f, 0f, 0f)),
            new Part("LeftSleeve", Group.LeftHand, Shape.Limb, Tint.Sleeve, V(-0.073f, -0.092f, -0.095f), V(-0.24f, -0.22f, -0.36f), V(0.085f, 0f, 0f)),
        };

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    }
}

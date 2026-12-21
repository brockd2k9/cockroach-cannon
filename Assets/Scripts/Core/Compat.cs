using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// Small helpers that hide Rigidbody2D API renames between Unity 2022 LTS and Unity 6
    /// (velocity -> linearVelocity, drag -> linearDamping, angularDrag -> angularDamping).
    /// </summary>
    public static class Rb2DCompat
    {
        public static Vector2 GetVelocity(this Rigidbody2D rb)
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        public static void SetVelocity(this Rigidbody2D rb, Vector2 v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }

        public static void SetLinearDamping(this Rigidbody2D rb, float v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearDamping = v;
#else
            rb.drag = v;
#endif
        }

        public static void SetAngularDamping(this Rigidbody2D rb, float v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.angularDamping = v;
#else
            rb.angularDrag = v;
#endif
        }
    }

    public static class BuiltinFont
    {
        static Font font;

        public static Font Get()
        {
            if (font != null) return font;
#if UNITY_2022_2_OR_NEWER
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
            return font;
        }
    }
}

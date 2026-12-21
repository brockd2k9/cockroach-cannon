using System;
using System.Collections.Generic;
using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// Placeholder cartoon artwork, painted at runtime and cached. Replace any entry with an imported
    /// sprite later by swapping the sprite on the relevant SpriteRenderer/Image; nothing depends on
    /// these being procedural.
    /// </summary>
    public static class ProceduralArt
    {
        public const float ObjectPPU = 100f;
        public const float ScenePPU = 50f;

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Color Ink = Palette.Ink;

        static Sprite Get(string key, Func<Sprite> build)
        {
            if (cache.TryGetValue(key, out Sprite s) && s != null) return s;
            s = build();
            cache[key] = s;
            return s;
        }

        static Color A(Color c, float a) { c.a = a; return c; }
        static Vector2 V(float x, float y) => new Vector2(x, y);

        // ------------------------------------------------------------------ Cockroach
        public static Sprite RoachBody => Get("roach_body", () =>
        {
            var p = new Painter(140, 84);
            p.Fill(Sd.Ellipse(70, 42, 63, 33), Palette.RoachShell, Ink, 3.5f);
            // wing seam and rear segments
            p.Fill(Sd.Segment(26, 44, 124, 44, 1.6f), Palette.RoachShellDark);
            p.Fill(Sd.Segment(30, 44, 70, 64, 1.4f), Palette.RoachShellDark);
            p.Fill(Sd.Segment(30, 44, 70, 24, 1.4f), Palette.RoachShellDark);
            for (int i = 0; i < 3; i++)
                p.Fill(Sd.Segment(14 + i * 7, 30, 14 + i * 7, 56, 1.3f), Palette.RoachShellDark);
            // flat cartoon highlight
            p.Fill(Sd.Ellipse(88, 60, 22, 6), A(Palette.RoachHighlight, 0.9f));
            return p.ToSprite("roach_body", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite RoachHead => Get("roach_head", () =>
        {
            var p = new Painter(64, 64);
            p.Fill(Sd.Circle(32, 32, 27), Palette.RoachHead, Ink, 3.5f);
            p.Fill(Sd.Ellipse(40, 44, 8, 4), A(Palette.RoachHighlight, 0.9f));
            return p.ToSprite("roach_head", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite RoachEye => Get("roach_eye", () =>
        {
            var p = new Painter(42, 50);
            p.Fill(Sd.Ellipse(21, 25, 17, 21), Palette.White, Ink, 3f);
            return p.ToSprite("roach_eye", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite RoachEyeX => Get("roach_eye_x", () =>
        {
            var p = new Painter(42, 50);
            p.Fill(Sd.Ellipse(21, 25, 17, 21), Palette.White, Ink, 3f);
            p.Fill(Sd.Segment(13, 16, 29, 34, 2.6f), Ink);
            p.Fill(Sd.Segment(13, 34, 29, 16, 2.6f), Ink);
            return p.ToSprite("roach_eye_x", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite RoachPupil => Get("roach_pupil", () =>
        {
            var p = new Painter(20, 20);
            p.Fill(Sd.Circle(10, 10, 7.5f), Ink);
            p.Fill(Sd.Circle(12.5f, 12.5f, 2.2f), Palette.White);
            return p.ToSprite("roach_pupil", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite MouthSmile => Get("mouth_smile", () =>
        {
            var p = new Painter(44, 28);
            Sdf arc = Sd.Intersect(Sd.Shell(Sd.Circle(22, 30, 15), 2.4f), Sd.Below(24));
            p.Fill(arc, Ink);
            return p.ToSprite("mouth_smile", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite MouthO => Get("mouth_o", () =>
        {
            var p = new Painter(34, 38);
            p.Fill(Sd.Ellipse(17, 19, 11, 14), new Color(0.45f, 0.06f, 0.06f), Ink, 3f);
            p.Fill(Sd.Ellipse(17, 11, 6, 4), new Color(1f, 0.5f, 0.55f));
            return p.ToSprite("mouth_o", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite MouthGrimace => Get("mouth_grimace", () =>
        {
            var p = new Painter(46, 26);
            p.Fill(Sd.Box(23, 13, 19, 9, 5), Palette.White, Ink, 2.6f);
            p.Fill(Sd.Segment(6, 13, 40, 13, 1.1f), Ink);
            for (int i = 1; i < 4; i++) p.Fill(Sd.Segment(5 + i * 9, 6, 5 + i * 9, 20, 1.1f), Ink);
            return p.ToSprite("mouth_grimace", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite MouthTongue => Get("mouth_tongue", () =>
        {
            var p = new Painter(44, 40);
            p.Fill(Sd.Ellipse(26, 16, 8, 11), new Color(1f, 0.45f, 0.55f), Ink, 2.5f);
            Sdf arc = Sd.Intersect(Sd.Shell(Sd.Circle(22, 42, 15), 2.4f), Sd.Below(36));
            p.Fill(arc, Ink);
            return p.ToSprite("mouth_tongue", V(0.5f, 0.65f), ObjectPPU);
        });

        public static Sprite RoachThigh => Get("roach_thigh", () =>
        {
            var p = new Painter(16, 34);
            p.Fill(Sd.Segment(8, 28, 8, 7, 5f), Palette.RoachLeg, Ink, 2.2f);
            return p.ToSprite("roach_thigh", V(0.5f, 28f / 34f), ObjectPPU);
        });

        public static Sprite RoachShin => Get("roach_shin", () =>
        {
            var p = new Painter(18, 38);
            p.Fill(Sd.Segment(9, 32, 9, 8, 3.8f), Palette.RoachLeg, Ink, 2f);
            p.Fill(Sd.Ellipse(11, 6, 6, 3.5f), Palette.RoachLeg, Ink, 2f);
            return p.ToSprite("roach_shin", V(0.5f, 32f / 38f), ObjectPPU);
        });

        public static Sprite RoachAntenna => Get("roach_antenna", () =>
        {
            var p = new Painter(12, 42);
            p.Fill(Sd.Segment(6, 4, 6, 36, 2.6f), Palette.RoachLeg, Ink, 1.6f);
            return p.ToSprite("roach_antenna", V(0.5f, 4f / 42f), ObjectPPU);
        });

        // ------------------------------------------------------------------ Cannon
        public static Sprite CannonBarrel => Get("cannon_barrel", () =>
        {
            var p = new Painter(300, 116);
            p.Fill(Sd.Circle(24, 58, 24), Palette.SteelDark, Ink, 4f); // breech knob
            p.Fill(Sd.Box(150, 58, 128, 40, 18), Palette.Steel, Ink, 4.5f);
            p.Fill(Sd.Box(282, 58, 14, 50, 8), Palette.SteelDark, Ink, 4.5f); // muzzle ring
            p.Fill(Sd.Box(100, 58, 7, 45, 4), Palette.SteelDark, Ink, 3.5f);
            p.Fill(Sd.Box(190, 58, 7, 45, 4), Palette.SteelDark, Ink, 3.5f);
            p.Fill(Sd.Box(150, 82, 105, 4, 3), A(Palette.SteelLight, 0.9f)); // flat highlight
            // skull-and-crossbones-free decal: a little yellow star
            p.Fill(Sd.Polygon(Sd.Star(145, 54, 5, 15, 6.5f)), Palette.Yellow, Ink, 2.5f);
            return p.ToSprite("cannon_barrel", V(60f / 300f, 0.5f), ObjectPPU);
        });

        public static Sprite CannonWheel => Get("cannon_wheel", () =>
        {
            var p = new Painter(124, 124);
            p.Fill(Sd.Circle(62, 62, 56), Palette.WoodDark, Ink, 4.5f);
            p.Fill(Sd.Circle(62, 62, 40), Palette.Wood, Ink, 3.5f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                p.Fill(Sd.Segment(62, 62, 62 + Mathf.Cos(a) * 46, 62 + Mathf.Sin(a) * 46, 4.5f), Palette.WoodDark, Ink, 2f);
            }
            p.Fill(Sd.Circle(62, 62, 12), Palette.SteelDark, Ink, 3f);
            return p.ToSprite("cannon_wheel", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite CannonCarriage => Get("cannon_carriage", () =>
        {
            var p = new Painter(220, 110);
            p.Fill(Sd.Polygon(V(10, 8), V(210, 8), V(160, 100), V(60, 100)), Palette.Wood, Ink, 4.5f);
            p.Fill(Sd.Segment(40, 30, 180, 30, 2f), Palette.WoodDark);
            p.Fill(Sd.Circle(110, 84, 12), Palette.SteelDark, Ink, 3f);
            return p.ToSprite("cannon_carriage", V(0.5f, 0f), ObjectPPU);
        });

        public static Sprite AimArc => Get("aim_arc", () =>
        {
            var p = new Painter(260, 260);
            Sdf quarter = Sd.Intersect(Sd.Shell(Sd.Circle(10, 10, 236), 3.5f), Sd.Intersect(Sd.Above(10), Sd.RightOf(10)));
            p.Fill(quarter, A(Palette.White, 0.85f), A(Ink, 0.6f), 1.5f);
            for (int i = 0; i <= 6; i++)
            {
                float a = i * 15f * Mathf.Deg2Rad;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                p.Fill(Sd.Segment(10 + c * 222, 10 + s * 222, 10 + c * 248, 10 + s * 248, 2.5f), A(Palette.White, 0.85f));
            }
            return p.ToSprite("aim_arc", V(10f / 260f, 10f / 260f), ObjectPPU);
        });

        public static Sprite Dot => Get("dot", () =>
        {
            var p = new Painter(24, 24);
            p.Fill(Sd.Circle(12, 12, 9), Palette.White, Ink, 3f);
            return p.ToSprite("dot", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite AimMarker => Get("aim_marker", () =>
        {
            var p = new Painter(34, 34);
            p.Fill(Sd.Circle(17, 17, 13), Palette.Yellow, Ink, 3.5f);
            return p.ToSprite("aim_marker", V(0.5f, 0.5f), ObjectPPU);
        });

        // ------------------------------------------------------------------ Interactive objects
        public static Sprite TntCrate => Get("tnt", () =>
        {
            var p = new Painter(130, 130);
            p.Fill(Sd.Box(65, 65, 61, 61, 6), Palette.Wood, Ink, 4.5f);
            p.Fill(Sd.Box(65, 65, 50, 50, 3), Palette.WoodLight, Palette.WoodDark, 3f);
            p.Fill(Sd.Segment(20, 20, 110, 110, 5f), Palette.Wood, Palette.WoodDark, 2.5f);
            p.Fill(Sd.Box(65, 65, 46, 22, 6), Palette.Red, Ink, 3.5f);
            Color w = Palette.White;
            const float r = 3.2f;
            // T
            p.Fill(Sd.Segment(30, 77, 46, 77, r), w); p.Fill(Sd.Segment(38, 77, 38, 53, r), w);
            // N
            p.Fill(Sd.Segment(56, 53, 56, 77, r), w); p.Fill(Sd.Segment(56, 77, 72, 53, r), w); p.Fill(Sd.Segment(72, 53, 72, 77, r), w);
            // T
            p.Fill(Sd.Segment(82, 77, 98, 77, r), w); p.Fill(Sd.Segment(90, 77, 90, 53, r), w);
            return p.ToSprite("tnt", V(0.5f, 0f), ObjectPPU);
        });

        public static Sprite TrampolineFrame => Get("trampoline_frame", () =>
        {
            var p = new Painter(270, 80);
            p.Fill(Sd.Segment(40, 50, 22, 6, 6f), Palette.SteelDark, Ink, 2.5f);
            p.Fill(Sd.Segment(230, 50, 248, 6, 6f), Palette.SteelDark, Ink, 2.5f);
            p.Fill(Sd.Segment(135, 50, 135, 6, 6f), Palette.SteelDark, Ink, 2.5f);
            for (int i = 0; i < 7; i++)
            {
                float x = 30 + i * 35;
                p.Fill(Sd.Polyline(2.2f, V(x, 50), V(x + 6, 58), V(x - 6, 64), V(x + 6, 70), V(x, 76)), Palette.SilverDark);
            }
            p.Fill(Sd.Box(135, 50, 128, 9, 8), Palette.Red, Ink, 3.5f);
            return p.ToSprite("trampoline_frame", V(0.5f, 0f), ObjectPPU);
        });

        public static Sprite TrampolineMat => Get("trampoline_mat", () =>
        {
            var p = new Painter(250, 30);
            p.Fill(Sd.Ellipse(125, 15, 118, 10), new Color(0.16f, 0.17f, 0.28f), Ink, 3f);
            p.Fill(Sd.Ellipse(125, 18, 90, 3), new Color(0.32f, 0.34f, 0.5f));
            return p.ToSprite("trampoline_mat", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite Spikes => Get("spikes", () =>
        {
            var p = new Painter(250, 96);
            for (int i = 0; i < 5; i++)
            {
                float x0 = 9 + i * 46.5f;
                p.Fill(Sd.Polygon(V(x0, 20), V(x0 + 46, 20), V(x0 + 23, 90)), Palette.Silver, Ink, 3.5f);
                p.Fill(Sd.Polygon(V(x0 + 24, 25), V(x0 + 40, 25), V(x0 + 24, 76)), Palette.SilverDark);
            }
            p.Fill(Sd.Box(125, 13, 122, 12, 3), Palette.SteelDark, Ink, 3.5f);
            for (int i = 0; i < 8; i++)
            {
                float x = 18 + i * 30;
                p.Fill(Sd.Polygon(V(x, 5), V(x + 12, 5), V(x + 22, 21), V(x + 10, 21)), Palette.Yellow);
            }
            return p.ToSprite("spikes", V(0.5f, 0f), ObjectPPU);
        });

        public static Sprite GlovePost => Get("glove_post", () =>
        {
            var p = new Painter(90, 180);
            p.Fill(Sd.Box(45, 8, 40, 8, 4), Palette.SteelDark, Ink, 3f);
            p.Fill(Sd.Segment(45, 10, 45, 140, 10f), Palette.Wood, Ink, 3.5f);
            p.Fill(Sd.Box(45, 150, 30, 26, 6), Palette.Steel, Ink, 4f);
            p.Fill(Sd.Circle(45, 150, 9), Palette.SteelDark, Ink, 2.5f);
            return p.ToSprite("glove_post", V(0.5f, 0f), ObjectPPU);
        });

        public static Sprite Glove => Get("glove", () =>
        {
            var p = new Painter(120, 96);
            p.Fill(Sd.Box(18, 48, 14, 26, 5), Palette.White, Ink, 3.5f);
            p.Fill(Sd.Box(68, 48, 44, 40, 30), Palette.Red, Ink, 4.5f);
            p.Fill(Sd.Ellipse(56, 82, 20, 11), Palette.Red, Ink, 4f);
            p.Fill(Sd.Segment(82, 30, 82, 66, 2f), new Color(0.6f, 0.08f, 0.06f));
            p.Fill(Sd.Ellipse(80, 72, 16, 5), new Color(1f, 0.55f, 0.5f));
            return p.ToSprite("glove", V(0.1f, 0.5f), ObjectPPU);
        });

        public static Sprite Spring => Get("spring", () =>
        {
            var p = new Painter(100, 36);
            var pts = new Vector2[11];
            for (int i = 0; i < pts.Length; i++) pts[i] = V(2 + i * 9.6f, (i % 2 == 0) ? 7 : 29);
            p.Fill(Sd.Polyline(3.2f, pts), Palette.SilverDark, Ink, 1.5f);
            return p.ToSprite("spring", V(0f, 0.5f), ObjectPPU);
        });

        public static Sprite FanStand => Get("fan_stand", () =>
        {
            var p = new Painter(190, 210);
            p.Fill(Sd.Box(95, 9, 70, 9, 4), Palette.SteelDark, Ink, 3.5f);
            p.Fill(Sd.Segment(95, 12, 95, 100, 8f), Palette.Steel, Ink, 3f);
            p.Fill(Sd.Circle(95, 120, 84), A(Palette.SteelLight, 0.35f));
            p.Fill(Sd.Shell(Sd.Circle(95, 120, 84), 4f), Palette.SteelDark, Ink, 2f);
            return p.ToSprite("fan_stand", V(0.5f, 0f), ObjectPPU);
        });

        public static Sprite FanBlades => Get("fan_blades", () =>
        {
            var p = new Painter(160, 160);
            for (int i = 0; i < 3; i++)
                p.Fill(Sd.Rotate(Sd.Ellipse(80, 118, 22, 36), 80, 80, i * 120f), Palette.Blue, Ink, 3.5f);
            p.Fill(Sd.Circle(80, 80, 15), Palette.SteelDark, Ink, 3f);
            return p.ToSprite("fan_blades", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite FanGrill => Get("fan_grill", () =>
        {
            var p = new Painter(180, 180);
            Color g = A(Palette.SteelDark, 0.85f);
            for (int i = 0; i < 4; i++)
                p.Fill(Sd.Intersect(Sd.Rotate(Sd.Segment(0, 90, 180, 90, 1.8f), 90, 90, i * 45f), Sd.Circle(90, 90, 83)), g);
            p.Fill(Sd.Shell(Sd.Circle(90, 90, 52), 1.8f), g);
            p.Fill(Sd.Circle(90, 90, 9), Palette.Steel, Ink, 2.5f);
            return p.ToSprite("fan_grill", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite WindStreak => Get("wind_streak", () =>
        {
            var p = new Painter(16, 90);
            p.Fill(Sd.Segment(8, 8, 8, 82, 4f), A(Palette.White, 0.75f));
            return p.ToSprite("wind_streak", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite WoodBox => Get("wood_box", () =>
        {
            var p = new Painter(104, 104);
            p.Fill(Sd.Box(52, 52, 49, 49, 5), Palette.WoodLight, Ink, 4.5f);
            p.Fill(Sd.Shell(Sd.Box(52, 52, 37, 37, 2), 3f), Palette.Wood);
            p.Fill(Sd.Segment(18, 18, 86, 86, 5f), Palette.Wood, Palette.WoodDark, 2f);
            return p.ToSprite("wood_box", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite BrickWall => Get("brick_wall", () =>
        {
            var p = new Painter(84, 304);
            p.Fill(Sd.Box(42, 152, 40, 150, 3), Palette.Mortar, Ink, 4.5f);
            for (int row = 0; row < 12; row++)
            {
                float y = 16 + row * 24.5f;
                float off = (row % 2 == 0) ? 0f : 17f;
                for (int col = -1; col < 3; col++)
                {
                    float cx = 22 + off + col * 34f;
                    Sdf brick = Sd.Intersect(Sd.Box(cx, y, 15, 10, 2), Sd.Box(42, 152, 36, 146, 0));
                    p.Fill(brick, Palette.Brick);
                }
            }
            return p.ToSprite("brick_wall", V(0.5f, 0f), ObjectPPU);
        });

        // ------------------------------------------------------------------ Scenery
        public static Sprite GroundGrass => Get("ground_grass", () =>
        {
            var p = new Painter(128, 44);
            Sdf top = (x, y) => y - (34f + 3f * Mathf.Sin(x * Mathf.PI * 2f / 32f));
            p.Fill(top, Palette.Grass, Ink, 3.5f);
            p.Fill((x, y) => y - (18f + 2f * Mathf.Sin(x * Mathf.PI * 2f / 64f + 1f)), Palette.GrassDark);
            p.Fill((x, y) => y - 8f, Palette.Dirt);
            return p.ToSprite("ground_grass", V(0.5f, 1f), 64f, default, true);
        });

        public static Sprite GroundDirt => Get("ground_dirt", () =>
        {
            var p = new Painter(128, 128);
            p.Fill(Sd.Box(64, 64, 70, 70), Palette.Dirt);
            var rng = new System.Random(7);
            for (int i = 0; i < 9; i++)
            {
                float x = 12 + (float)rng.NextDouble() * 104, y = 12 + (float)rng.NextDouble() * 104;
                p.Fill(Sd.Ellipse(x, y, 5 + (float)rng.NextDouble() * 5, 3 + (float)rng.NextDouble() * 3), Palette.DirtDark);
            }
            return p.ToSprite("ground_dirt", V(0.5f, 1f), 64f, default, true);
        });

        public static Sprite Cloud(int variant) => Get("cloud_" + variant, () =>
        {
            var p = new Painter(280, 140);
            var rng = new System.Random(100 + variant);
            int n = 4 + variant;
            var parts = new Sdf[n + 1];
            parts[0] = Sd.Box(140, 40, 110, 26, 26);
            for (int i = 0; i < n; i++)
            {
                float x = 50 + i * (180f / (n - 1));
                float r = 28 + (float)rng.NextDouble() * 20;
                parts[i + 1] = Sd.Circle(x, 44 + r * 0.5f, r);
            }
            p.Fill(Sd.Union(parts), Palette.White, new Color(0.55f, 0.72f, 0.86f), 3.5f);
            return p.ToSprite("cloud_" + variant, V(0.5f, 0.5f), ScenePPU);
        });

        public static Sprite House(int variant) => Get("house_" + variant, () =>
        {
            Color[] walls = { new Color(1f, 0.86f, 0.5f), new Color(0.62f, 0.8f, 0.95f), new Color(0.98f, 0.7f, 0.72f), new Color(0.7f, 0.9f, 0.7f) };
            Color[] roofs = { Palette.Red, new Color(0.36f, 0.3f, 0.45f), new Color(0.55f, 0.3f, 0.2f), new Color(0.25f, 0.45f, 0.6f) };
            Color wall = walls[variant % walls.Length], roof = roofs[variant % roofs.Length];
            bool wide = variant % 2 == 1;
            float hw = wide ? 130 : 100;
            var p = new Painter(320, 320);
            p.Fill(Sd.Box(variant % 2 == 0 ? 210 : 220, 250, 14, 34, 2), Palette.Brick, Ink, 3.5f); // chimney
            p.Fill(Sd.Box(160, 95, hw, 95, 3), wall, Ink, 4f);
            p.Fill(Sd.Polygon(V(160 - hw - 22, 186), V(160 + hw + 22, 186), V(160, 300)), roof, Ink, 4.5f);
            p.Fill(Sd.Box(160, 50, 22, 50, 4), Palette.WoodDark, Ink, 3.5f); // door
            p.Fill(Sd.Circle(172, 50, 3.5f), Palette.Yellow);
            Vector2[] windows = wide
                ? new[] { V(80, 130), V(240, 130), V(80, 60), V(240, 60) }
                : new[] { V(105, 125), V(215, 125) };
            foreach (Vector2 w in windows)
            {
                p.Fill(Sd.Box(w.x, w.y, 24, 24, 3), new Color(0.75f, 0.92f, 1f), Ink, 3.5f);
                p.Fill(Sd.Segment(w.x, w.y - 22, w.x, w.y + 22, 1.8f), Ink);
                p.Fill(Sd.Segment(w.x - 22, w.y, w.x + 22, w.y, 1.8f), Ink);
            }
            return p.ToSprite("house_" + variant, V(0.5f, 0f), ScenePPU);
        });

        public static Sprite Tree(int variant) => Get("tree_" + variant, () =>
        {
            var p = new Painter(200, 300);
            var rng = new System.Random(300 + variant);
            p.Fill(Sd.Box(100, 70, 14, 70, 4), Palette.WoodDark, Ink, 4f);
            p.Fill(Sd.Segment(100, 110, 130, 150, 6f), Palette.WoodDark, Ink, 3f);
            Color leaf = variant % 2 == 0 ? Palette.Green : new Color(0.45f, 0.7f, 0.3f);
            var blobs = new Sdf[5];
            for (int i = 0; i < blobs.Length; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                blobs[i] = Sd.Circle(100 + Mathf.Cos(a) * 42, 200 + Mathf.Sin(a) * 36, 44 + (float)rng.NextDouble() * 14);
            }
            p.Fill(Sd.Union(blobs), leaf, Ink, 4f);
            p.Fill(Sd.Circle(80, 225, 16), A(Color.white, 0.18f));
            return p.ToSprite("tree_" + variant, V(0.5f, 0f), ScenePPU);
        });

        public static Sprite Fence => Get("fence", () =>
        {
            var p = new Painter(200, 90);
            p.Fill(Sd.Box(100, 30, 100, 5, 2), Palette.CreamDark, Ink, 3f);
            p.Fill(Sd.Box(100, 62, 100, 5, 2), Palette.CreamDark, Ink, 3f);
            for (int i = 0; i < 6; i++)
            {
                float x = 17 + i * 33.3f;
                p.Fill(Sd.Polygon(V(x - 11, 0), V(x + 11, 0), V(x + 11, 72), V(x, 86), V(x - 11, 72)), Palette.White, Ink, 3.5f);
            }
            return p.ToSprite("fence", V(0.5f, 0f), ScenePPU);
        });

        public static Sprite Bush => Get("bush", () =>
        {
            var p = new Painter(150, 80);
            p.Fill(Sd.Union(Sd.Circle(40, 30, 28), Sd.Circle(75, 42, 34), Sd.Circle(112, 30, 28), Sd.Box(75, 12, 60, 12, 6)), Palette.GreenDark, Ink, 3.5f);
            p.Fill(Sd.Circle(66, 54, 7), Palette.Red, Ink, 2f);
            p.Fill(Sd.Circle(106, 40, 6), Palette.Yellow, Ink, 2f);
            return p.ToSprite("bush", V(0.5f, 0f), ScenePPU);
        });

        public static Sprite Sun => Get("sun", () =>
        {
            var p = new Painter(170, 170);
            p.Fill(Sd.Polygon(Sd.Star(85, 85, 12, 82, 62)), new Color(1f, 0.85f, 0.35f, 0.6f));
            p.Fill(Sd.Circle(85, 85, 55), Palette.Yellow, Palette.Orange, 4f);
            return p.ToSprite("sun", V(0.5f, 0.5f), ScenePPU);
        });

        // ------------------------------------------------------------------ FX
        public static Sprite Burst => Get("fx_burst", () =>
        {
            var p = new Painter(256, 256);
            p.Fill(Sd.Polygon(Sd.Star(128, 128, 12, 124, 78, 7f)), Palette.Orange, Ink, 5f);
            p.Fill(Sd.Polygon(Sd.Star(128, 128, 10, 84, 52, 20f)), Palette.Yellow);
            p.Fill(Sd.Circle(128, 128, 36), Palette.White);
            return p.ToSprite("fx_burst", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite Smoke => Get("fx_smoke", () =>
        {
            var p = new Painter(100, 100);
            p.Fill(Sd.Circle(50, 50, 45), new Color(0.9f, 0.9f, 0.9f), new Color(0.55f, 0.55f, 0.58f), 4f);
            p.Fill(Sd.Circle(38, 62, 12), new Color(1f, 1f, 1f, 0.7f));
            return p.ToSprite("fx_smoke", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite Spark => Get("fx_spark", () =>
        {
            var p = new Painter(40, 40);
            p.Fill(Sd.Polygon(Sd.Star(20, 20, 4, 18, 6)), Palette.Yellow, Palette.Orange, 2.5f);
            return p.ToSprite("fx_spark", V(0.5f, 0.5f), ObjectPPU);
        });

        public static Sprite Splat => Get("fx_splat", () =>
        {
            var p = new Painter(160, 120);
            var rng = new System.Random(42);
            var blobs = new Sdf[9];
            blobs[0] = Sd.Ellipse(80, 60, 46, 30);
            for (int i = 1; i < blobs.Length; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                float d = 46 + (float)rng.NextDouble() * 12;
                blobs[i] = Sd.Circle(80 + Mathf.Cos(a) * d, 60 + Mathf.Sin(a) * d * 0.65f, 9 + (float)rng.NextDouble() * 7);
            }
            p.Fill(Sd.Union(blobs), Palette.Goo, Ink, 3.5f);
            p.Fill(Sd.Ellipse(66, 70, 14, 6), new Color(1f, 1f, 0.8f, 0.7f));
            return p.ToSprite("fx_splat", V(0.5f, 0.5f), ObjectPPU);
        });

        // ------------------------------------------------------------------ UI
        /// <summary>9-sliced rounded panel with ink outline (white so it can be tinted).</summary>
        public static Sprite UiRounded => Get("ui_round", () =>
        {
            var p = new Painter(72, 72);
            p.Fill(Sd.Box(36, 36, 34, 34, 20), Color.white, Ink, 5f);
            return p.ToSprite("ui_round", V(0.5f, 0.5f), 100f, new Vector4(28, 28, 28, 28));
        });

        public static Sprite UiRoundedFlat => Get("ui_round_flat", () =>
        {
            var p = new Painter(72, 72);
            p.Fill(Sd.Box(36, 36, 34, 34, 20), Color.white);
            return p.ToSprite("ui_round_flat", V(0.5f, 0.5f), 100f, new Vector4(28, 28, 28, 28));
        });

        public static Sprite UiCircle => Get("ui_circle", () =>
        {
            var p = new Painter(96, 96);
            p.Fill(Sd.Circle(48, 48, 44), Color.white, Ink, 6f);
            return p.ToSprite("ui_circle", V(0.5f, 0.5f), 100f);
        });

        public static Sprite UiPixel => Get("ui_pixel", () =>
        {
            var p = new Painter(4, 4);
            p.Fill(Sd.Box(2, 2, 4, 4), Color.white);
            return p.ToSprite("ui_pixel", V(0.5f, 0.5f), 100f);
        });
    }
}

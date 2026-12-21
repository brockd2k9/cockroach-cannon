using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CockroachCannon
{
    /// <summary>
    /// Builds the cockroach GameObject hierarchy (physics root + sprite rig). Acts as the
    /// "prefab" for the prototype; it can be replaced by a real prefab with the same components.
    /// </summary>
    public static class CockroachFactory
    {
        public const int SortingOrder = 20;

        /// <summary>Uniform scale of the whole cockroach (visuals and collider). It's a GIANT roach.</summary>
        public const float Scale = 1.35f;

        public static CockroachController Create(GameConfig cfg, Transform parent)
        {
            var root = new GameObject("Cockroach");
            root.transform.SetParent(parent, false);
            root.transform.localScale = new Vector3(Scale, Scale, 1f);

            var rb = root.AddComponent<Rigidbody2D>();
            var col = root.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(1.25f, 0.72f);
            col.offset = new Vector2(0.08f, -0.04f);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            var group = visual.AddComponent<SortingGroup>();
            group.sortingOrder = SortingOrder;

            var rig = new CockroachAnimationController.Rig { visualRoot = visual.transform };
            var tinted = new List<SpriteRenderer>();

            // legs (back set first so they render behind the body)
            float[] legX = { 0.28f, 0f, -0.28f };
            float[] thighRest = { 30f, 0f, -35f };
            float[] shinRest = { 25f, 10f, -30f };
            for (int i = 0; i < 6; i++)
            {
                int pair = i / 2;
                bool front = i % 2 == 0;
                float x = legX[pair] + (front ? 0f : 0.07f);
                var thigh = Sprite(visual.transform, "Thigh" + i, ProceduralArt.RoachThigh, new Vector2(x, -0.18f), front ? 4 : 0, tinted);
                var shin = Sprite(thigh.transform, "Shin" + i, ProceduralArt.RoachShin, new Vector2(0f, -0.21f), front ? 4 : 0, tinted);
                if (!front)
                {
                    thigh.color = new Color(0.8f, 0.8f, 0.8f);
                    shin.color = new Color(0.8f, 0.8f, 0.8f);
                }
                rig.thighs[i] = thigh.transform;
                rig.shins[i] = shin.transform;
                rig.thighRest[i] = thighRest[pair];
                rig.shinRest[i] = shinRest[pair];
            }

            // antennae
            float[] antX = { 0.62f, 0.5f };
            float[] antRest = { -38f, -18f };
            for (int i = 0; i < 2; i++)
            {
                var a = Sprite(visual.transform, "Antenna" + i, ProceduralArt.RoachAntenna, new Vector2(antX[i], 0.42f), 1, tinted);
                var tip = Sprite(a.transform, "AntennaTip" + i, ProceduralArt.RoachAntenna, new Vector2(0f, 0.32f), 1, tinted);
                tip.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
                rig.antennaBase[i] = a.transform;
                rig.antennaTip[i] = tip.transform;
                rig.antennaRest[i] = antRest[i];
            }

            rig.body = Sprite(visual.transform, "Body", ProceduralArt.RoachBody, Vector2.zero, 2, tinted);
            rig.head = Sprite(visual.transform, "Head", ProceduralArt.RoachHead, new Vector2(0.5f, 0.06f), 3, tinted);

            // oversized eyes (not soot-tinted so they stay readable)
            Vector2[] eyePos = { new Vector2(0.5f, 0.33f), new Vector2(0.72f, 0.29f) };
            for (int i = 0; i < 2; i++)
            {
                var eye = Sprite(visual.transform, "Eye" + i, ProceduralArt.RoachEye, eyePos[i], 5 + i * 2, null);
                var pupil = Sprite(eye.transform, "Pupil" + i, ProceduralArt.RoachPupil, new Vector2(0.03f, -0.02f), 6 + i * 2, null);
                rig.eyes[i] = eye;
                rig.pupils[i] = pupil.transform;
            }
            rig.mouth = Sprite(visual.transform, "Mouth", ProceduralArt.MouthGrimace, new Vector2(0.67f, -0.07f), 9, null);
            rig.mouth.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);

            rig.allRenderers = tinted.ToArray();

            var anim = root.AddComponent<CockroachAnimationController>();
            anim.Setup(rig, rb);
            var controller = root.AddComponent<CockroachController>();
            controller.Init(cfg, anim);
            return controller;
        }

        static SpriteRenderer Sprite(Transform parent, string name, Sprite sprite, Vector2 localPos, int order, List<SpriteRenderer> collect)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            collect?.Add(sr);
            return sr;
        }
    }
}

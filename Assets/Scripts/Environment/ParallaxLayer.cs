using System.Collections.Generic;
using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// Endless, recycled row of scenery sprites. An item with layer coordinate L is drawn at
    /// world x = L + cameraX * parallax (0 = fixed in the world, 1 = glued to the camera).
    /// Items that scroll off the left edge are moved past the right-most item with a new random variant,
    /// so a handful of renderers cover an unlimited distance.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class ParallaxLayer : MonoBehaviour
    {
        public float parallax = 0.5f;
        public float minGap = 2f;
        public float maxGap = 6f;
        public float baseY;
        public float yJitter;
        public float minScale = 1f;
        public float maxScale = 1f;

        Sprite[] variants;
        readonly List<SpriteRenderer> items = new List<SpriteRenderer>();
        readonly List<float> layerX = new List<float>();
        readonly List<float> itemY = new List<float>();
        Camera cam;
        System.Random rng;

        public void Init(Camera camera, Sprite[] spriteVariants, int count, int sortingOrder, int seed, Color tint)
        {
            cam = camera;
            variants = spriteVariants;
            rng = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Item" + i);
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = sortingOrder;
                sr.color = tint;
                items.Add(sr);
                layerX.Add(0f);
                itemY.Add(0f);
            }
        }

        float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        float HalfWidth => cam.orthographicSize * cam.aspect;

        public void ResetLayer()
        {
            float camX = cam.transform.position.x;
            float x = camX - HalfWidth - 4f - camX * parallax;
            for (int i = 0; i < items.Count; i++)
            {
                Randomize(i);
                float w = ItemWidth(i);
                x += w * 0.5f;
                layerX[i] = x;
                x += w * 0.5f + Range(minGap, maxGap);
            }
            Position();
        }

        float ItemWidth(int i)
        {
            SpriteRenderer sr = items[i];
            return sr.sprite != null ? sr.sprite.bounds.size.x * Mathf.Abs(sr.transform.localScale.x) : 1f;
        }

        void Randomize(int i)
        {
            SpriteRenderer sr = items[i];
            sr.sprite = variants[rng.Next(variants.Length)];
            float s = Range(minScale, maxScale);
            sr.transform.localScale = new Vector3(s, s, 1f);
            itemY[i] = baseY + Range(-yJitter, yJitter);
        }

        void LateUpdate()
        {
            if (cam == null) return;
            float camX = cam.transform.position.x;
            float left = camX - HalfWidth - 6f;
            int rightMost = 0;
            for (int i = 1; i < items.Count; i++) if (layerX[i] > layerX[rightMost]) rightMost = i;

            for (int i = 0; i < items.Count; i++)
            {
                float w = ItemWidth(i);
                float worldX = layerX[i] + camX * parallax;
                if (worldX + w * 0.5f < left)
                {
                    float prevRight = layerX[rightMost] + ItemWidth(rightMost) * 0.5f;
                    Randomize(i);
                    float nw = ItemWidth(i);
                    layerX[i] = prevRight + Range(minGap, maxGap) + nw * 0.5f;
                    rightMost = i;
                }
            }
            Position();
        }

        void Position()
        {
            float camX = cam.transform.position.x;
            for (int i = 0; i < items.Count; i++)
                items[i].transform.position = new Vector3(layerX[i] + camX * parallax, itemY[i], 0f);
        }
    }
}

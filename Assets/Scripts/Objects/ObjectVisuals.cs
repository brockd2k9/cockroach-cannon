using UnityEngine;

namespace CockroachCannon
{
    public static class ObjectVisuals
    {
        public const int ObjectOrder = 10;

        public static SpriteRenderer Sprite(Transform parent, string name, Sprite sprite, Vector2 localPos, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }
    }
}

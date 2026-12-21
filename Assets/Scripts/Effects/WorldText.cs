using UnityEngine;

namespace CockroachCannon
{
    /// <summary>World-space cartoon text (TextMesh + a dark drop-shadow copy).</summary>
    public static class WorldText
    {
        public static TextMesh Create(Transform parent, string name, float size, Color color, int sortingOrder)
        {
            Font font = BuiltinFont.Get();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            TextMesh main = Make(go, font, size, color, sortingOrder);

            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(go.transform, false);
            shadowGo.transform.localPosition = new Vector3(0.05f, -0.05f, 0.01f);
            Make(shadowGo, font, size, Palette.Ink, sortingOrder - 1);
            go.AddComponent<TextShadowSync>().Bind(main, shadowGo.GetComponent<TextMesh>());
            return main;
        }

        static TextMesh Make(GameObject go, Font font, float size, Color color, int order)
        {
            var tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = size * 0.1f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            if (font != null) mr.sharedMaterial = font.material;
            mr.sortingOrder = order;
            return tm;
        }
    }

    /// <summary>Keeps the shadow copy's text in sync with the main TextMesh.</summary>
    public sealed class TextShadowSync : MonoBehaviour
    {
        TextMesh main;
        TextMesh shadow;
        string last;

        public void Bind(TextMesh m, TextMesh s)
        {
            main = m;
            shadow = s;
        }

        void LateUpdate()
        {
            if (main == null || shadow == null) return;
            if (!ReferenceEquals(main.text, last))
            {
                last = main.text;
                shadow.text = last;
            }
            Color c = Palette.Ink;
            c.a = main.color.a;
            shadow.color = c;
        }
    }
}

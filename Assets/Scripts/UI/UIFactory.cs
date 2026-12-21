using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CockroachCannon
{
    /// <summary>Builds uGUI widgets in code with a consistent flat-cartoon style (thick ink outline + hard drop shadow).</summary>
    public static class UIFactory
    {
        /// <summary>Invoked on every button press (hooked to the click sound).</summary>
        public static Action ButtonClicked;

        public static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color color, bool sliced = true)
        {
            RectTransform rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            return img;
        }

        /// <summary>A rounded "card" with outline and hard shadow.</summary>
        public static RectTransform Card(Transform parent, string name, Color color)
        {
            Image img = Image(parent, name, ProceduralArt.UiRounded, color);
            var shadow = img.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(Palette.Ink.r, Palette.Ink.g, Palette.Ink.b, 0.55f);
            shadow.effectDistance = new Vector2(0f, -10f);
            return img.rectTransform;
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool outline = true)
        {
            RectTransform rt = NewRect("Label", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = BuiltinFont.Get();
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (outline)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = Palette.Ink;
                o.effectDistance = new Vector2(Mathf.Max(2f, size * 0.06f), -Mathf.Max(2f, size * 0.06f));
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = Palette.Ink;
                s.effectDistance = new Vector2(0f, -Mathf.Max(3f, size * 0.1f));
            }
            return t;
        }

        public static Button Button(Transform parent, string label, Color color, int fontSize, Action onClick)
        {
            Image img = Image(parent, "Button_" + label, ProceduralArt.UiRounded, color);
            var shadow = img.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Palette.Ink;
            shadow.effectDistance = new Vector2(0f, -8f);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 1f, 0.92f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.8f);
            cb.fadeDuration = 0.05f;
            btn.colors = cb;
            img.gameObject.AddComponent<ButtonJuice>();

            Text t = Label(img.transform, label, fontSize, Color.white);
            Stretch(t.rectTransform, 8, 6, 8, 0);
            btn.onClick.AddListener(() =>
            {
                ButtonClicked?.Invoke();
                onClick?.Invoke();
            });
            return btn;
        }

        public static Slider Slider(Transform parent, float min, float max, float value, bool whole, Color fillColor, float height = 84f)
        {
            RectTransform root = NewRect("Slider", parent);
            var slider = root.gameObject.AddComponent<Slider>();

            Image bg = Image(root, "Background", ProceduralArt.UiRounded, Palette.CreamDark);
            Stretch(bg.rectTransform, 0, height * 0.22f, 0, height * 0.22f);

            RectTransform fillArea = NewRect("Fill Area", root);
            Stretch(fillArea, height * 0.18f, height * 0.3f, height * 0.18f, height * 0.3f);
            Image fill = Image(fillArea, "Fill", ProceduralArt.UiRoundedFlat, fillColor);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;
            fill.raycastTarget = false;

            RectTransform handleArea = NewRect("Handle Slide Area", root);
            Stretch(handleArea, height * 0.5f, 0, height * 0.5f, 0);
            Image handle = Image(handleArea, "Handle", ProceduralArt.UiCircle, Palette.Yellow, false);
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);
            handle.rectTransform.sizeDelta = new Vector2(height, 0f);
            var hs = handle.gameObject.AddComponent<Shadow>();
            hs.effectColor = new Color(Palette.Ink.r, Palette.Ink.g, Palette.Ink.b, 0.6f);
            hs.effectDistance = new Vector2(0f, -5f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = whole;
            slider.SetValueWithoutNotify(value);
            return slider;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            // Project uses the new Input System only: add its UI module without a hard package dependency.
            Type t = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (t != null) es.AddComponent(t);
            else Debug.LogError("Input System UI module not found. Set Active Input Handling to 'Both' or 'Input Manager (Old)'.");
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }
    }

    /// <summary>Squishy press feedback for buttons.</summary>
    public sealed class ButtonJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        float target = 1f;
        float current = 1f;

        public void OnPointerDown(PointerEventData e) => target = 0.92f;
        public void OnPointerUp(PointerEventData e) => target = 1f;
        public void OnPointerExit(PointerEventData e) => target = 1f;

        void OnDisable()
        {
            target = current = 1f;
            transform.localScale = Vector3.one;
        }

        void Update()
        {
            current = Mathf.MoveTowards(current, target, Time.unscaledDeltaTime * 3f);
            transform.localScale = new Vector3(current, current, 1f);
        }
    }

    /// <summary>Pulsing scale on an element (NEW RECORD!, title).</summary>
    public sealed class UIPulse : MonoBehaviour
    {
        public float speed = 6f;
        public float amount = 0.08f;
        public float wobbleDegrees = 0f;

        void Update()
        {
            float t = Time.unscaledTime * speed;
            float s = 1f + Mathf.Sin(t) * amount;
            transform.localScale = new Vector3(s, s, 1f);
            if (wobbleDegrees != 0f) transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f) * wobbleDegrees);
        }
    }
}

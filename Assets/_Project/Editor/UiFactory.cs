using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ProjectNexus.EditorTools
{
    /// <summary>Builds the uGUI widgets used by the generated scenes.</summary>
    public static class UiFactory
    {
        private const int UiLayer = 5;
        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        public static Canvas Canvas(string name, int sortingOrder = 0)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = UiLayer;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static void EventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = UiLayer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static RectTransform Stretch(Transform parent, string name)
        {
            var rect = Rect(parent, name, Center, Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static Image Panel(Transform parent, string name, Color color)
        {
            var image = Stretch(parent, name).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Image Box(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var image = Rect(parent, name, anchor, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string content, float fontSize, Vector2 anchor,
            Vector2 position, Vector2 size, TextAlignmentOptions alignment = TextAlignmentOptions.Center, Color? color = null)
        {
            var text = Rect(parent, name, anchor, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color ?? MaterialLibrary.Ice;
            text.raycastTarget = false;
            return text;
        }

        public static Button Button(Transform parent, string name, string label, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = Rect(parent, name, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = MaterialLibrary.Gunmetal;
            colors.highlightedColor = MaterialLibrary.Steel;
            // The selected state must stay clearly visible for keyboard navigation.
            colors.selectedColor = new Color(0f, 0.45f, 0.62f);
            colors.pressedColor = MaterialLibrary.Cyan;
            colors.disabledColor = new Color(0.1f, 0.12f, 0.14f, 0.6f);
            button.colors = colors;
            Text(rect, "Label", label, Mathf.Min(32f, size.y * 0.45f), Center, Vector2.zero, size);
            return button;
        }
    }
}

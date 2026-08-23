using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SwarmToM
{
    public static class UiBuilder
    {
        public static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;

            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();

            Debug.Log("[UiBuilder] Created the scene's EventSystem; the control panels " +
                      "would be unclickable without one.");
        }

        public static Canvas CreateCanvas(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();

            return canvas;
        }

        public static RectTransform CreatePanel(
            Transform parent, string name, bool anchorLeft, bool anchorBottom,
            float width, Vector2 margin, Color background, RectOffset padding, float spacing,
            bool centerHorizontally = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rect = go.AddComponent<RectTransform>();
            var pivot = new Vector2(centerHorizontally ? 0.5f : (anchorLeft ? 0f : 1f),
                                    anchorBottom ? 0f : 1f);
            rect.anchorMin = pivot;
            rect.anchorMax = pivot;
            rect.pivot = pivot;
            rect.sizeDelta = new Vector2(width, 0f);
            rect.anchoredPosition = new Vector2(
                centerHorizontally ? 0f : (anchorLeft ? margin.x : -margin.x),
                anchorBottom ? margin.y : -margin.y);

            var image = go.AddComponent<Image>();
            image.color = background;

            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.padding = padding;
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            var fitter = go.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            return rect;
        }

        public static Text CreateText(
            Transform parent, string name, string content, Font font,
            int fontSize, Color color, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();

            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.color = color;
            text.text = content;
            text.fontStyle = style;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            return text;
        }

        public static Button CreateButton(
            Transform parent, string name, string label, Font font, int fontSize,
            Color background, Color labelColor, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();

            var image = go.AddComponent<Image>();
            image.color = background;

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);
            button.colors = colors;

            var element = go.AddComponent<LayoutElement>();
            element.minHeight = height;
            element.preferredHeight = height;

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);

            var labelRect = labelGo.AddComponent<RectTransform>();
            Stretch(labelRect);

            var text = labelGo.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.color = labelColor;
            text.text = label;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;

            return button;
        }

        public static Dropdown CreateDropdown(
            Transform parent, string name, Font font, int fontSize,
            Color background, Color labelColor, Color itemBackground, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();

            var image = go.AddComponent<Image>();
            image.color = background;

            var dropdown = go.AddComponent<Dropdown>();
            dropdown.targetGraphic = image;

            var colors = dropdown.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            dropdown.colors = colors;

            var element = go.AddComponent<LayoutElement>();
            element.minHeight = height;
            element.preferredHeight = height;

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            var labelRect = labelGo.AddComponent<RectTransform>();
            Stretch(labelRect);
            labelRect.offsetMin = new Vector2(12f, 3f);
            labelRect.offsetMax = new Vector2(-28f, -3f);

            var captionText = labelGo.AddComponent<Text>();
            captionText.font = font;
            captionText.fontSize = fontSize;
            captionText.color = labelColor;
            captionText.alignment = TextAnchor.MiddleLeft;
            captionText.raycastTarget = false;
            captionText.horizontalOverflow = HorizontalWrapMode.Overflow;

            var arrowGo = new GameObject("Arrow");
            arrowGo.transform.SetParent(go.transform, false);
            var arrowRect = arrowGo.AddComponent<RectTransform>();
            arrowRect.anchorMin = new Vector2(1f, 0.5f);
            arrowRect.anchorMax = new Vector2(1f, 0.5f);
            arrowRect.pivot = new Vector2(1f, 0.5f);
            arrowRect.sizeDelta = new Vector2(18f, height);
            arrowRect.anchoredPosition = new Vector2(-8f, 0f);

            var arrowText = arrowGo.AddComponent<Text>();
            arrowText.font = font;
            arrowText.fontSize = fontSize;
            arrowText.color = labelColor;
            arrowText.text = "▼";
            arrowText.alignment = TextAnchor.MiddleCenter;
            arrowText.raycastTarget = false;

            var templateGo = new GameObject("Template");
            templateGo.transform.SetParent(go.transform, false);

            var templateRect = templateGo.AddComponent<RectTransform>();
            templateRect.anchorMin = new Vector2(0f, 0f);
            templateRect.anchorMax = new Vector2(1f, 0f);
            templateRect.pivot = new Vector2(0.5f, 1f);
            templateRect.anchoredPosition = new Vector2(0f, 2f);
            templateRect.sizeDelta = new Vector2(0f, 150f);

            var templateImage = templateGo.AddComponent<Image>();
            templateImage.color = itemBackground;

            var scroll = templateGo.AddComponent<ScrollRect>();

            var viewportGo = new GameObject("Viewport");
            viewportGo.transform.SetParent(templateGo.transform, false);
            var viewportRect = viewportGo.AddComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.pivot = new Vector2(0f, 1f);
            viewportRect.sizeDelta = Vector2.zero;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;

            var viewportImage = viewportGo.AddComponent<Image>();
            viewportImage.color = itemBackground;

            var mask = viewportGo.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var contentGo = new GameObject("Content");
            contentGo.transform.SetParent(viewportGo.transform, false);
            var contentRect = contentGo.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, height);

            var itemGo = new GameObject("Item");
            itemGo.transform.SetParent(contentGo.transform, false);
            var itemRect = itemGo.AddComponent<RectTransform>();
            itemRect.anchorMin = new Vector2(0f, 0.5f);
            itemRect.anchorMax = new Vector2(1f, 0.5f);
            itemRect.pivot = new Vector2(0.5f, 0.5f);
            itemRect.sizeDelta = new Vector2(0f, height);

            var itemToggle = itemGo.AddComponent<Toggle>();

            var itemBackgroundGo = new GameObject("Item Background");
            itemBackgroundGo.transform.SetParent(itemGo.transform, false);
            var itemBackgroundRect = itemBackgroundGo.AddComponent<RectTransform>();
            Stretch(itemBackgroundRect);
            var itemBackgroundImage = itemBackgroundGo.AddComponent<Image>();
            itemBackgroundImage.color = itemBackground;

            var checkmarkGo = new GameObject("Item Checkmark");
            checkmarkGo.transform.SetParent(itemGo.transform, false);
            var checkmarkRect = checkmarkGo.AddComponent<RectTransform>();
            Stretch(checkmarkRect);
            var checkmarkImage = checkmarkGo.AddComponent<Image>();
            checkmarkImage.color = new Color(1f, 1f, 1f, 0.16f);

            var itemLabelGo = new GameObject("Item Label");
            itemLabelGo.transform.SetParent(itemGo.transform, false);
            var itemLabelRect = itemLabelGo.AddComponent<RectTransform>();
            Stretch(itemLabelRect);
            itemLabelRect.offsetMin = new Vector2(12f, 1f);
            itemLabelRect.offsetMax = new Vector2(-10f, -2f);

            var itemText = itemLabelGo.AddComponent<Text>();
            itemText.font = font;
            itemText.fontSize = fontSize;
            itemText.color = labelColor;
            itemText.alignment = TextAnchor.MiddleLeft;
            itemText.raycastTarget = false;
            itemText.horizontalOverflow = HorizontalWrapMode.Overflow;

            itemToggle.targetGraphic = itemBackgroundImage;
            itemToggle.graphic = checkmarkImage;
            itemToggle.isOn = true;

            scroll.content = contentRect;
            scroll.viewport = viewportRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 20f;

            dropdown.template = templateRect;
            dropdown.captionText = captionText;
            dropdown.itemText = itemText;

            templateGo.SetActive(false);

            return dropdown;
        }

        public static void CreateSpacer(Transform parent, float height)
        {
            var go = new GameObject("Spacer");
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();

            var element = go.AddComponent<LayoutElement>();
            element.minHeight = height;
            element.preferredHeight = height;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}

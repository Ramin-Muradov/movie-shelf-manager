using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Menyular ucun sade uGUI qurucu komekcileri (her shey kodla yaranir).
public static class UIFactory
{
    public static Font Font =>
        font != null ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    static Font font;

    public static Canvas MakeCanvas(string name, int sortOrder)
    {
        var go = new GameObject(name);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static Image MakePanel(Transform parent, Color color)
    {
        var go = new GameObject("Panel");
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return img;
    }

    public static Text MakeText(Transform parent, string txt, int size, TextAnchor align,
                                Vector2 anchor, Vector2 pos, Vector2 dim, Color color)
    {
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = Font;
        t.fontSize = size;
        t.alignment = align;
        t.text = txt;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = dim;
        return t;
    }

    public static InputField MakeInput(Transform parent, string placeholder, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject("Input");
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0.12f);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var field = go.AddComponent<InputField>();
        field.targetGraphic = img;
        field.characterLimit = 10;

        var text = MakeText(go.transform, "", 30, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, size, Color.white);
        var ph = MakeText(go.transform, placeholder, 30, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, size, new Color(1f, 1f, 1f, 0.35f));
        field.textComponent = text;
        field.placeholder = ph;
        return field;
    }

    public static Button MakeButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size,
                                    UnityAction onClick, Color bg)
    {
        var go = new GameObject($"Btn_{label}");
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = bg;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        var txt = MakeText(go.transform, label, 26, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, size, Color.white);
        return btn;
    }
}

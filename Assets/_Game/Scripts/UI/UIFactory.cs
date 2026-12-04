using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Ayudantes para armar la interfaz por código (canvas, paneles, textos y botones).
public static class UIFactory
{
    public static readonly Color Gold = new Color(1f, 0.84f, 0.35f);
    public static readonly Color Red = new Color(0.75f, 0.12f, 0.15f);
    public static readonly Color Green = new Color(0.2f, 0.55f, 0.25f);
    public static readonly Color PanelColor = new Color(0.04f, 0.06f, 0.14f, 0.88f);

    static Font font;
    public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

    public static Canvas CreateCanvas(string name)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        EnsureEventSystem();
        return canvas;
    }

    public static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem", typeof(EventSystem));
        var module = es.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();
    }

    // anchor: punto de la pantalla (0..1) donde se ancla; pos: desplazamiento en píxeles de referencia.
    public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Stretch(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Image Panel(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color, string name = "Panel")
    {
        var rt = Rect(name, parent, anchor, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    public static Text Label(Transform parent, string text, int fontSize, Color color, TextAnchor align,
                             Vector2 anchor, Vector2 pos, Vector2 size, FontStyle style = FontStyle.Normal)
    {
        var rt = Rect("Texto", parent, anchor, pos, size);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.text = text;
        t.fontSize = fontSize;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var shadow = rt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        shadow.effectDistance = new Vector2(2f, -2f);
        return t;
    }

    public static Button Button(Transform parent, string label, Action onClick, Vector2 anchor, Vector2 pos, Vector2 size, Color? color = null)
    {
        var img = Panel(parent, anchor, pos, size, color ?? Red, "Boton_" + label);
        var button = img.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.9f, 0.6f);
        colors.pressedColor = new Color(0.8f, 0.7f, 0.5f);
        colors.selectedColor = new Color(1f, 0.95f, 0.8f);
        button.colors = colors;
        var outline = img.gameObject.AddComponent<Outline>();
        outline.effectColor = Gold;
        outline.effectDistance = new Vector2(2f, -2f);

        var text = Label(img.transform, label, 30, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        text.fontStyle = FontStyle.Bold;

        button.onClick.AddListener(() =>
        {
            AudioFX.Play(AudioFX.Sfx.Click);
            onClick?.Invoke();
        });
        return button;
    }

    // Barra horizontal: devuelve el relleno; su anchorMax.x es el valor (0..1).
    public static RectTransform Bar(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color fillColor)
    {
        var bg = Panel(parent, anchor, pos, size, new Color(0f, 0f, 0f, 0.6f), "Barra_" + label);
        var fill = Stretch("Relleno", bg.transform);
        fill.gameObject.AddComponent<Image>().color = fillColor;
        fill.anchorMax = new Vector2(0f, 1f);
        Label(bg.transform, label, 20, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(size.x, size.y));
        return fill;
    }

    public static void SetBar(RectTransform fill, float value)
    {
        fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
    }
}

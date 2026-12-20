using System;
using UnityEngine;
using UnityEngine.UI;

namespace MultiSun.Dyson;

// A small button that cycles through the suns of a system, added to a window of the game from code.
internal sealed class SunPicker
{
    // The size of the sun button in a window.
    internal static readonly Vector2 ButtonSize = new(260, 24);

    private readonly Button _button;
    private readonly Text _label;

    private SunPicker(Button button, Text label)
    {
        _button = button;
        _label = label;
    }

    public bool IsAlive => _button != null;

    // A button as a child of parent, its corner at anchoredPosition from the parent's top left.
    public static SunPicker Create(RectTransform parent, Font font, Vector2 anchoredPosition, Vector2 size, Action onClick)
    {
        var buttonObject = new GameObject("MultiSun sun picker", typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = (RectTransform)buttonObject.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        var image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.12f, 0.2f, 0.3f, 0.85f);
        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => onClick());

        var labelObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
        var labelRect = (RectTransform)labelObject.transform;
        labelRect.SetParent(rect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(6, 0);
        labelRect.offsetMax = new Vector2(-6, 0);
        var label = labelObject.GetComponent<Text>();
        label.font = font;
        label.fontSize = 14;
        label.alignment = TextAnchor.MiddleLeft;
        label.color = Color.white;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.raycastTarget = false;
        return new SunPicker(button, label);
    }

    public void Show(bool visible)
    {
        if (_button != null && _button.gameObject.activeSelf != visible)
            _button.gameObject.SetActive(visible);
    }

    public void SetLabel(string text)
    {
        if (_label != null && _label.text != text)
            _label.text = text;
    }
}

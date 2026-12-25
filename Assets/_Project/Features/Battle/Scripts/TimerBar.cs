using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class TimerBar : VisualElement
{
    private readonly VisualElement _backLeft;
    private readonly VisualElement _backMid;
    private readonly VisualElement _backRight;

    private readonly VisualElement _fillContainer;
    private readonly VisualElement _fillLeft;
    private readonly VisualElement _fillMid;
    private readonly VisualElement _fillRight;

    private readonly Label _label;

    [UxmlAttribute] public Sprite BackLeft { get => _backLeft.style.backgroundImage.value.sprite; set => SetBg(_backLeft, value); }
    [UxmlAttribute] public Sprite BackMid { get => _backMid.style.backgroundImage.value.sprite; set => SetBg(_backMid, value); }
    [UxmlAttribute] public Sprite BackRight { get => _backRight.style.backgroundImage.value.sprite; set => SetBg(_backRight, value); }

    [UxmlAttribute] public Sprite FillLeft { get => _fillLeft.style.backgroundImage.value.sprite; set => SetBg(_fillLeft, value); }
    [UxmlAttribute] public Sprite FillMid { get => _fillMid.style.backgroundImage.value.sprite; set => SetBg(_fillMid, value); }
    [UxmlAttribute] public Sprite FillRight { get => _fillRight.style.backgroundImage.value.sprite; set => SetBg(_fillRight, value); }

    [UxmlAttribute]
    public Color FillTint
    {
        get => _fillMid.style.unityBackgroundImageTintColor.value;
        set
        {
            _fillLeft.style.unityBackgroundImageTintColor = value;
            _fillMid.style.unityBackgroundImageTintColor = value;
            _fillRight.style.unityBackgroundImageTintColor = value;
        }
    }

    public TimerBar()
    {
        AddToClassList("timer-bar");
        pickingMode = PickingMode.Ignore;

        // Couche de fond (gauche / milieu / droite)
        var backLayer = new VisualElement();
        backLayer.AddToClassList("health-bar__layer");
        backLayer.AddToClassList("health-bar__back");
        backLayer.pickingMode = PickingMode.Ignore;

        _backLeft = CreatePart("health-bar__cap");
        _backMid = CreatePart("health-bar__mid");
        _backRight = CreatePart("health-bar__cap");
        backLayer.Add(_backLeft);
        backLayer.Add(_backMid);
        backLayer.Add(_backRight);

        // Couche de remplissage (gauche / milieu / droite)
        _fillContainer = new VisualElement();
        _fillContainer.AddToClassList("health-bar__layer");
        _fillContainer.AddToClassList("timer-bar__fill");
        _fillContainer.pickingMode = PickingMode.Ignore;

        _fillLeft = CreatePart("health-bar__cap");
        _fillMid = CreatePart("health-bar__mid");
        _fillRight = CreatePart("health-bar__cap");
        _fillContainer.Add(_fillLeft);
        _fillContainer.Add(_fillMid);
        _fillContainer.Add(_fillRight);

        // Temps restant
        _label = new Label("20.0s");
        _label.AddToClassList("health-bar__label");
        _label.AddToClassList("timer-bar__label");
        _label.pickingMode = PickingMode.Ignore;

        Add(backLayer);
        Add(_fillContainer);
        Add(_label);
    }

    public void SetTime(float remaining, float total)
    {
        float ratio = total > 0f ? Mathf.Clamp01(remaining / total) : 0f;
        _fillContainer.style.width = Length.Percent(ratio * 100f);
        _label.text = $"{Mathf.Max(0f, remaining):0.0}s";
    }

    private static VisualElement CreatePart(string className)
    {
        var el = new VisualElement();
        el.AddToClassList(className);
        el.pickingMode = PickingMode.Ignore;
        return el;
    }

    private static void SetBg(VisualElement el, Sprite sprite)
    {
        el.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : StyleKeyword.Null;
    }
}
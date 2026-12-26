using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class HealthBar : VisualElement
{
    private readonly VisualElement _backLeft;
    private readonly VisualElement _backMid;
    private readonly VisualElement _backRight;

    private readonly VisualElement _fillContainer;
    private readonly VisualElement _fillLeft;
    private readonly VisualElement _fillMid;
    private readonly VisualElement _fillRight;

    private readonly Label _label;

    // Permet d'assigner les 6 sprites directement dans UI Builder
    [UxmlAttribute] public Sprite BackLeft { get => _backLeft.style.backgroundImage.value.sprite; set => SetBg(_backLeft, value); }
    [UxmlAttribute] public Sprite BackMid { get => _backMid.style.backgroundImage.value.sprite; set => SetBg(_backMid, value); }
    [UxmlAttribute] public Sprite BackRight { get => _backRight.style.backgroundImage.value.sprite; set => SetBg(_backRight, value); }

    [UxmlAttribute] public Sprite FillLeft { get => _fillLeft.style.backgroundImage.value.sprite; set => SetBg(_fillLeft, value); }
    [UxmlAttribute] public Sprite FillMid { get => _fillMid.style.backgroundImage.value.sprite; set => SetBg(_fillMid, value); }
    [UxmlAttribute] public Sprite FillRight { get => _fillRight.style.backgroundImage.value.sprite; set => SetBg(_fillRight, value); }

    // Optionnel : teinter la barre verte en rouge pour l'ennemi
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

    public HealthBar()
    {
        AddToClassList("health-bar");

        // Couche de fond
        var backLayer = new VisualElement();
        backLayer.AddToClassList("health-bar__layer");
        backLayer.AddToClassList("health-bar__back");

        _backLeft = CreatePart("health-bar__cap");
        _backMid = CreatePart("health-bar__mid");
        _backRight = CreatePart("health-bar__cap");
        backLayer.Add(_backLeft);
        backLayer.Add(_backMid);
        backLayer.Add(_backRight);

        // Couche de remplissage
        _fillContainer = new VisualElement();
        _fillContainer.AddToClassList("health-bar__layer");
        _fillContainer.AddToClassList("health-bar__fill");

        _fillLeft = CreatePart("health-bar__cap");
        _fillMid = CreatePart("health-bar__mid");
        _fillRight = CreatePart("health-bar__cap");
        _fillContainer.Add(_fillLeft);
        _fillContainer.Add(_fillMid);
        _fillContainer.Add(_fillRight);

        // Texte par-dessus (ex: "30/30")
        _label = new Label("30/30");
        _label.AddToClassList("health-bar__label");

        Add(backLayer);
        Add(_fillContainer);
        Add(_label);
    }

    public void SetHealth(int current, int max)
    {
        float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
        _fillContainer.style.width = Length.Percent(ratio * 100f);
        _label.text = $"{current}/{max}";
    }

    private static VisualElement CreatePart(string className)
    {
        var el = new VisualElement();
        el.AddToClassList(className);
        return el;
    }

    private static void SetBg(VisualElement el, Sprite sprite)
    {
        el.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : StyleKeyword.Null;
    }
}
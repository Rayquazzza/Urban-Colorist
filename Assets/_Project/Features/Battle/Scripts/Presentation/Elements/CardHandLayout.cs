using System.Collections.Generic;
using UnityEngine.UIElements;
using UnityEngine;

[UxmlElement]
public partial class CardHandLayout : VisualElement
{
    [UxmlAttribute]
    public float Spacing { get; set; } = 140f;

    [UxmlAttribute]
    public float CurveHeight { get; set; } = 60f;

    [UxmlAttribute]
    public float RotationPerCard { get; set; } = 4f;

    [UxmlAttribute]
    public bool AnimateTransition { get; set; } = true;

    [UxmlAttribute]
    public float TransitionDuration { get; set; } = 0.25f;

    public CardHandLayout()
    {
        // On centre les cartes autour du milieu du conteneur
        style.flexDirection = FlexDirection.Row;
        style.justifyContent = Justify.Center;
        style.alignItems = Align.Center;
    }

    public void ArrangeCards(List<CardView> cards)
    {
        int count = cards.Count;
        if (count == 0) return;

        float middle = (count - 1) / 2f;

        for (int i = 0; i < count; i++)
        {
            float offset = i - middle;
            float normalizedOffset = middle > 0 ? offset / middle : 0f;

            float x = offset * Spacing;
            float y = CurveHeight * (normalizedOffset * normalizedOffset);
            float zRotation = offset * RotationPerCard;

            cards[i].SetArrangedTransform(
                new Vector2(x, y),
                zRotation,
                AnimateTransition,
                TransitionDuration
            );
        }
    }
}
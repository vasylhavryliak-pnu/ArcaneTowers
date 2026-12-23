using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CardSlotUI : MonoBehaviour, IPointerClickHandler
{
    [Header("References")]
    [SerializeField] private Image artworkImage;
    [SerializeField] private Image frameImage;
    [SerializeField] private TMP_Text costText;

    [Header("Visual States")]
    [SerializeField] private bool isNextPreview;
    [SerializeField] private float selectedScale = 1.08f;
    [SerializeField] private Color normalFrameColor = Color.white;
    [SerializeField] private Color selectedFrameColor = new Color(1f, 0.92f, 0.45f, 1f);
    [SerializeField] private Color unaffordableArtworkColor = new Color(0.45f, 0.45f, 0.45f, 1f);
    [SerializeField] private Color nextPreviewTint = new Color(0.75f, 0.75f, 0.75f, 1f);
    [SerializeField] private Color unaffordableCostColor = new Color(1f, 0.4f, 0.4f, 1f);

    public CardData CurrentCard { get; private set; }
    private int slotIndex;
    private Action<int> onClicked;

    public void Initialize(int index, Action<int> clickCallback)
    {
        slotIndex = index;
        onClicked = clickCallback;
    }

    public void SetCard(CardData card)
    {
        CurrentCard = card;
        if (card == null) return;

        if (artworkImage != null) artworkImage.sprite = card.artwork;
        if (costText != null) costText.text = card.cost.ToString();

        if (isNextPreview && artworkImage != null)
        {
            artworkImage.color = nextPreviewTint;
        }
    }

    public void SetState(bool canAfford, bool isSelected)
    {
        if (isNextPreview) return;

        transform.localScale = isSelected ? Vector3.one * selectedScale : Vector3.one;

        if (frameImage != null)
        {
            frameImage.color = isSelected ? selectedFrameColor : normalFrameColor;
        }

        if (artworkImage != null)
        {
            artworkImage.color = canAfford ? Color.white : unaffordableArtworkColor;
        }

        if (costText != null)
        {
            costText.color = canAfford ? Color.white : unaffordableCostColor;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (isNextPreview || eventData.button != PointerEventData.InputButton.Left) return;
        onClicked?.Invoke(slotIndex);
    }
}
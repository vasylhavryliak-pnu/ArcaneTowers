using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ManaBarUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image barFill;
    [SerializeField] private TMP_Text manaValueText;

    [Header("Segments")]
    [SerializeField] private int segmentCount = 10;
    [SerializeField] private float dividerWidth = 2f;
    [SerializeField] private Color dividerColor = new Color(0.05f, 0.08f, 0.14f, 0.9f);

    [Header("Fill Colors")]
    [SerializeField] private Color normalFillColor = new Color(0.165f, 0.659f, 1f, 1f);
    [SerializeField] private Color doubleManaFillColor = new Color(0.75f, 0.35f, 1f, 1f);

    private int lastShownMana = -1;

    private void Awake()
    {
        BuildDividers();
    }

    private void BuildDividers()
    {
        if (barFill == null || segmentCount <= 1) return;

        Transform barParent = barFill.transform.parent;
        if (barParent.Find("Dividers") != null) return;

        RectTransform fillRect = barFill.rectTransform;

        GameObject containerObj = new GameObject("Dividers", typeof(RectTransform));
        RectTransform containerRect = containerObj.GetComponent<RectTransform>();
        containerRect.SetParent(barParent, false);
        containerRect.anchorMin = fillRect.anchorMin;
        containerRect.anchorMax = fillRect.anchorMax;
        containerRect.offsetMin = fillRect.offsetMin;
        containerRect.offsetMax = fillRect.offsetMax;
        containerRect.pivot = fillRect.pivot;

        containerObj.transform.SetSiblingIndex(barFill.transform.GetSiblingIndex() + 1);

        for (int i = 1; i < segmentCount; i++)
        {
            float normalizedX = (float)i / segmentCount;

            GameObject lineObj = new GameObject($"Divider_{i}", typeof(RectTransform), typeof(Image));
            RectTransform lineRect = lineObj.GetComponent<RectTransform>();
            lineRect.SetParent(containerRect, false);
            lineRect.anchorMin = new Vector2(normalizedX, 0f);
            lineRect.anchorMax = new Vector2(normalizedX, 1f);
            lineRect.pivot = new Vector2(0.5f, 0.5f);
            lineRect.anchoredPosition = Vector2.zero;
            lineRect.sizeDelta = new Vector2(dividerWidth, 0f);

            Image lineImage = lineObj.GetComponent<Image>();
            lineImage.color = dividerColor;
            lineImage.raycastTarget = false;
        }
    }

    public void UpdateDisplay(float currentMana, float maxMana, bool isDoubleMana)
    {
        if (barFill != null && maxMana > 0f)
        {
            barFill.fillAmount = Mathf.Clamp01(currentMana / maxMana);
            barFill.color = isDoubleMana ? doubleManaFillColor : normalFillColor;
        }

        if (manaValueText != null)
        {
            int shownMana = Mathf.FloorToInt(currentMana);
            if (shownMana != lastShownMana)
            {
                lastShownMana = shownMana;
                manaValueText.text = shownMana.ToString();
            }
        }
    }
}
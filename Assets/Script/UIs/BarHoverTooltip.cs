using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 체력바/스태미나바 등에 마우스를 올렸을 때만 "현재 / 최대" 수치를 바 바로 위에 표시
// 사용법: BarHoverTooltip.Attach(hpBar.gameObject, () => $"HP {cur} / {max}");
public class BarHoverTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    // 스태미나바와 체력바 사이 간격(25px) 안에 들어가는 크기
    private const float fontSize = 20f;
    private const float gap = 2f;

    private Func<string> getText;
    private GameObject tooltip;
    private TextMeshProUGUI tooltipText;
    private bool isHovering = false;

    public static BarHoverTooltip Attach(GameObject target, Func<string> getText)
    {
        BarHoverTooltip barTooltip = target.GetComponent<BarHoverTooltip>();
        if (null == barTooltip)
            barTooltip = target.AddComponent<BarHoverTooltip>();

        barTooltip.getText = getText;
        barTooltip.Build();

        return barTooltip;
    }

    private void Build()
    {
        if (null != tooltip)
            return;

        // 바 바로 위쪽에 배경 없이 글자만 표시
        tooltip = new GameObject("HoverTooltip", typeof(RectTransform), typeof(Canvas), typeof(TextMeshProUGUI));
        tooltip.transform.SetParent(transform, false);

        RectTransform rect = tooltip.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, gap);
        rect.sizeDelta = new Vector2(0f, fontSize + 2f);

        // 다른 UI보다 위에 그려지도록
        Canvas canvas = tooltip.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 500;

        tooltipText = tooltip.GetComponent<TextMeshProUGUI>();
        tooltipText.fontSize = fontSize;
        tooltipText.fontStyle = FontStyles.Bold;
        tooltipText.color = Color.white;
        tooltipText.alignment = TextAlignmentOptions.Bottom;
        tooltipText.textWrappingMode = TextWrappingModes.NoWrap;
        tooltipText.raycastTarget = false;

        // 배경이 없어도 잘 보이도록 검은 외곽선
        tooltipText.outlineWidth = 0.25f;
        tooltipText.outlineColor = new Color32(0, 0, 0, 255);

        tooltip.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;
        Refresh();
        tooltip.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        tooltip.SetActive(false);
    }

    private void OnDisable()
    {
        isHovering = false;
        if (null != tooltip)
            tooltip.SetActive(false);
    }

    // 마우스를 올려둔 동안에는 수치가 실시간으로 갱신되도록
    private void LateUpdate()
    {
        if (isHovering)
            Refresh();
    }

    private void Refresh()
    {
        if (null != getText)
            tooltipText.text = getText();
    }
}

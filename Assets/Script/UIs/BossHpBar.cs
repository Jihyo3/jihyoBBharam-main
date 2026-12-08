using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 보스 체력창 꾸미기 + 피해 잔상 효과
// - 금색 둥근 테두리, 둥근 빨간 체력 바(위쪽 광택)
// - 맞으면 빨간 바는 바로 줄고, 뒤의 금색 잔상이 잠깐 머물렀다가 부드럽게 따라 줄어듦
// - 보스 이름/퍼센트 글자는 흰색 굵은 글씨 + 검은 외곽선
// 구조(MainUICanvas/BossStatusUI): HPSlider(Background, Fill Area/Fill), BossName, HPPecentNum, HPPecentSign
public class BossHpBar : MonoBehaviour
{
    private static readonly Color barBackground = new Color(0.05f, 0.05f, 0.07f, 0.9f);
    private static readonly Color hpColor = new Color(0.86f, 0.16f, 0.16f, 1f);
    private static readonly Color trailColor = new Color(0.98f, 0.78f, 0.32f, 0.9f);   // 금색 잔상
    private static readonly Color shineColor = new Color(1f, 1f, 1f, 0.18f);

    private const float trailHoldTime = 0.35f;   // 맞은 뒤 잔상이 머무는 시간
    private const float trailSpeed = 0.6f;       // 잔상이 줄어드는 속도 (초당 체력 비율)

    private Slider slider;
    private RectTransform trail;
    private float trailValue = 1f;
    private float lastValue = 1f;
    private float holdTimer = 0f;

    public static void Attach(Slider slider, TextMeshProUGUI hpText, TextMeshProUGUI nameText)
    {
        if (null == slider || null != slider.GetComponent<BossHpBar>())
            return;

        BossHpBar bar = slider.gameObject.AddComponent<BossHpBar>();
        bar.slider = slider;
        bar.Build(hpText, nameText);
    }

    private void Build(TextMeshProUGUI hpText, TextMeshProUGUI nameText)
    {
        // 바깥: 금색 둥근 테두리 + 어두운 바탕
        Transform background = slider.transform.Find("Background");
        Image backgroundImage = (null != background) ? background.GetComponent<Image>() : null;
        if (null != backgroundImage)
            RuntimeUI.StyleBordered(backgroundImage, UITheme.GoldBorder, barBackground, 1.6f);

        // 체력 바: 둥근 빨간 바 + 위쪽 절반 광택
        Image fillImage = (null != slider.fillRect) ? slider.fillRect.GetComponent<Image>() : null;
        if (null != fillImage)
        {
            RuntimeUI.MakeRounded(fillImage, 2.2f);
            fillImage.color = hpColor;

            RectTransform shine = RuntimeUI.CreateRect("Shine", fillImage.transform, Vector2.zero, Vector2.zero);
            shine.anchorMin = new Vector2(0f, 0.5f);
            shine.anchorMax = new Vector2(1f, 1f);
            shine.offsetMin = new Vector2(3f, 0f);
            shine.offsetMax = new Vector2(-3f, -2f);
            Image shineImage = shine.gameObject.AddComponent<Image>();
            RuntimeUI.MakeRounded(shineImage, 4f);
            shineImage.color = shineColor;
            shineImage.raycastTarget = false;

            // 피해 잔상: 체력 바와 같은 영역(Fill Area)에서 체력 바 뒤에 그림
            trail = RuntimeUI.CreateRect("DamageTrail", slider.fillRect.parent, Vector2.zero, Vector2.zero);
            trail.anchorMin = Vector2.zero;
            trail.anchorMax = new Vector2(slider.normalizedValue, 1f);
            trail.offsetMin = Vector2.zero;
            trail.offsetMax = Vector2.zero;
            Image trailImage = trail.gameObject.AddComponent<Image>();
            RuntimeUI.MakeRounded(trailImage, 2.2f);
            trailImage.color = trailColor;
            trailImage.raycastTarget = false;
            trail.SetAsFirstSibling();
        }

        // 글자: 이름, 퍼센트 숫자, "%" 기호 (모두 한 줄로)
        StyleText(nameText);
        StyleText(hpText);
        if (null != hpText && null != hpText.transform.parent)
        {
            Transform percentSign = hpText.transform.parent.Find("HPPecentSign");
            if (null != percentSign)
                StyleText(percentSign.GetComponent<TextMeshProUGUI>());
        }

        FitNameInsideBar(nameText, hpText);

        trailValue = lastValue = slider.normalizedValue;
    }

    // 레벨+보스 이름("Lv.3 Skeleton")을 무조건 체력바 안에 한 줄로 표시
    // - 이름 글자를 체력바의 자식으로 옮겨서 바 영역 안에 갇히게 함 (체력 바보다 앞에 그림)
    // - 바 안쪽 왼쪽 끝부터 퍼센트 숫자 앞까지를 이름 영역으로, 왼쪽 정렬
    // - 글자 크기는 바 안쪽 높이에 꽉 차게, 이름이 길면 영역에 들어갈 때까지 자동으로 작아짐
    private const float namePaddingLeft = 12f;
    private const float namePaddingVertical = 3f;
    private const float percentReserve = 34f;     // 퍼센트 숫자 중심에서 왼쪽으로 비워둘 폭
    private const float nameHeightRatio = 0.8f;   // 바 안쪽 높이 대비 글자 크기 (1에 가까울수록 꽉 참)

    private void FitNameInsideBar(TextMeshProUGUI text, TextMeshProUGUI hpText)
    {
        if (null == text)
            return;

        RectTransform barRect = (RectTransform)slider.transform;
        float barWidth = barRect.rect.width;
        float barHeight = barRect.rect.height;

        // 오른쪽 끝: 퍼센트 숫자 왼쪽 (같은 부모 기준 x 좌표를 바 기준으로 변환)
        float rightPadding = barWidth * 0.45f;
        if (null != hpText && hpText.transform.parent == barRect.parent)
        {
            float barLeft = barRect.anchoredPosition.x - barWidth * barRect.pivot.x;
            float percentLeft = hpText.rectTransform.anchoredPosition.x - percentReserve;
            rightPadding = Mathf.Clamp(barWidth - (percentLeft - barLeft), namePaddingLeft, barWidth * 0.6f);
        }

        RectTransform rect = text.rectTransform;
        rect.SetParent(barRect, false);
        rect.SetAsLastSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(namePaddingLeft, namePaddingVertical);
        rect.offsetMax = new Vector2(-rightPadding, -namePaddingVertical);

        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;   // 극단적으로 길어도 바 밖으로 넘치지 않음
        text.margin = Vector4.zero;
        text.enableAutoSizing = true;
        text.fontSizeMax = Mathf.Max(10f, (barHeight - namePaddingVertical * 2f) * nameHeightRatio);
        text.fontSizeMin = 8f;
    }

    private static void StyleText(TextMeshProUGUI text)
    {
        if (null == text)
            return;

        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.color = Color.white;
        text.fontStyle = FontStyles.Bold;
        text.outlineWidth = 0.25f;
        text.outlineColor = new Color32(0, 0, 0, 255);
    }

    private void Update()
    {
        if (null == trail)
            return;

        float value = slider.normalizedValue;

        // 새로 맞으면 잔상이 잠깐 머무르도록 대기 시간 초기화
        if (value < lastValue)
            holdTimer = 0f;
        lastValue = value;

        if (value < trailValue)
        {
            holdTimer += Time.deltaTime;
            if (holdTimer >= trailHoldTime)
                trailValue = Mathf.MoveTowards(trailValue, value, trailSpeed * Time.deltaTime);
        }
        else
        {
            // 회복 등으로 늘어나면 잔상도 바로 맞춤
            trailValue = value;
        }

        trail.anchorMax = new Vector2(trailValue, 1f);
    }
}

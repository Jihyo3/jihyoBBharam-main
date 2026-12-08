using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 화면 중앙에 "STAGE CLEAR" 배너를 띄웠다가 사라지게 함
// 사용법: StageClearBanner.Show("STAGE 1 CLEAR", "+1000 Gold");
public class StageClearBanner : MonoBehaviour
{
    private static StageClearBanner instance;

    private const float appearTime = 0.35f;
    private const float disappearTime = 0.4f;
    private const float startScale = 1.4f;

    private CanvasGroup canvasGroup;
    private RectTransform content;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI subtitleText;
    private Coroutine showCoroutine;

    public static void Show(string title, string subtitle, float duration = 2.5f)
    {
        if (null == instance)
            instance = Create();

        instance.ShowBanner(title, subtitle, duration);
    }

    private static StageClearBanner Create()
    {
        GameObject root = new GameObject("StageClearBanner", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        DontDestroyOnLoad(root);

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900; // GamePopup(1000)보다는 아래

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        CanvasGroup group = root.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        // 화면 가로 전체를 가로지르는 반투명 띠
        GameObject band = new GameObject("Band", typeof(RectTransform), typeof(Image));
        band.transform.SetParent(root.transform, false);

        RectTransform bandRect = band.GetComponent<RectTransform>();
        bandRect.anchorMin = new Vector2(0f, 0.5f);
        bandRect.anchorMax = new Vector2(1f, 0.5f);
        bandRect.sizeDelta = new Vector2(0f, 240f);

        Image bandImage = band.GetComponent<Image>();
        bandImage.color = new Color(0f, 0f, 0f, 0.55f);
        bandImage.raycastTarget = false;

        // 크기 연출용 컨테이너
        GameObject contentObj = new GameObject("Content", typeof(RectTransform));
        contentObj.transform.SetParent(band.transform, false);

        RectTransform contentRect = contentObj.GetComponent<RectTransform>();
        contentRect.anchorMin = Vector2.zero;
        contentRect.anchorMax = Vector2.one;
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;

        TextMeshProUGUI title = CreateText("Title", contentRect, 110f, new Color(1f, 0.85f, 0.3f), new Vector2(0f, 0.35f), new Vector2(1f, 1f));
        title.fontStyle = FontStyles.Bold;
        title.outlineWidth = 0.2f;
        title.outlineColor = new Color32(60, 30, 0, 255);

        TextMeshProUGUI subtitle = CreateText("Subtitle", contentRect, 48f, Color.white, new Vector2(0f, 0f), new Vector2(1f, 0.38f));

        StageClearBanner banner = root.AddComponent<StageClearBanner>();
        banner.canvasGroup = group;
        banner.content = contentRect;
        banner.titleText = title;
        banner.subtitleText = subtitle;

        return banner;
    }

    private static TextMeshProUGUI CreateText(string name, RectTransform parent, float fontSize, Color color, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject textObj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(parent, false);

        RectTransform rect = textObj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = textObj.GetComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        return text;
    }

    private void ShowBanner(string title, string subtitle, float duration)
    {
        titleText.text = title;
        subtitleText.text = subtitle;
        subtitleText.gameObject.SetActive(!string.IsNullOrEmpty(subtitle));

        if (null != showCoroutine)
            StopCoroutine(showCoroutine);

        showCoroutine = StartCoroutine(ShowRoutine(duration));
    }

    // 슬로모션(timeScale 변경) 영향을 받지 않도록 unscaled 시간 사용
    private IEnumerator ShowRoutine(float duration)
    {
        // 크게 시작해서 제자리로 줄어들며 나타남
        float time = 0f;
        while (time < appearTime)
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / appearTime);
            float ease = 1f - Mathf.Pow(1f - k, 3f);

            canvasGroup.alpha = k;
            content.localScale = Vector3.one * Mathf.Lerp(startScale, 1f, ease);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        content.localScale = Vector3.one;

        yield return new WaitForSecondsRealtime(duration);

        time = 0f;
        while (time < disappearTime)
        {
            time += Time.unscaledDeltaTime;
            canvasGroup.alpha = 1f - Mathf.Clamp01(time / disappearTime);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        showCoroutine = null;
    }
}

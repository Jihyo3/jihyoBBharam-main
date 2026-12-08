using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 게임 화면에 잠깐 떴다가 사라지는 알림창
// 사용법: GamePopup.Show("회복이 필요하지 않습니다.");
public class GamePopup : MonoBehaviour
{
    private static GamePopup instance;
    private static TMP_FontAsset koreanFont;
    private static bool isFontLoaded = false;

    // 기본 TMP 폰트(LiberationSans)에는 한글이 없어서 OS 한글 폰트를 사용
    private static readonly string[] koreanFontFamilies =
    {
        "Malgun Gothic",
        "Apple SD Gothic Neo",
        "Noto Sans CJK KR",
        "NanumGothic"
    };

    // 보이는 시간: 따로 정하지 않으면 글자 수에 맞춰 자동 (읽기 전에 사라지지 않도록)
    private const float minReadingTime = 2.5f;
    private const float maxReadingTime = 7f;
    private const float secondsPerCharacter = 0.07f;
    private const float fadeTime = 0.2f;
    private const float slideDistance = 18f;   // 나타날 때 위에서 내려오는 거리
    private static readonly Vector2 panelSize = new Vector2(760f, 120f);

    private CanvasGroup canvasGroup;
    private TextMeshProUGUI messageText;
    private RectTransform panelRect;
    private Coroutine showCoroutine;

    // duration을 생략(또는 0 이하)하면 글자 수에 맞춰 자동으로 정함
    public static void Show(string message, float duration = -1f)
    {
        if (null == instance)
            instance = Create();

        if (0f >= duration)
            duration = GetReadingTime(message);

        instance.ShowMessage(message, duration);
    }

    // 서식 태그(<color> 등)를 뺀 글자 수 기준: 기본 2.5초 + 글자당 0.07초, 최대 7초
    public static float GetReadingTime(string message)
    {
        if (string.IsNullOrEmpty(message))
            return minReadingTime;

        string plain = System.Text.RegularExpressions.Regex.Replace(message, "<[^>]+>", string.Empty);
        return Mathf.Clamp(minReadingTime + plain.Length * secondsPerCharacter, minReadingTime, maxReadingTime);
    }

    private static GamePopup Create()
    {
        GameObject root = new GameObject("GamePopup", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        DontDestroyOnLoad(root);

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        CanvasGroup group = root.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        // 조작법/슬롯 선택창과 같은 스타일: 금색 둥근 테두리 + 어두운 바탕
        RuntimeUI.RoundedBox panel = RuntimeUI.CreateRoundedBox("Panel", root.transform, Vector2.zero, panelSize, UITheme.GoldBorder, UITheme.PopupFill);
        panel.rect.anchorMin = new Vector2(0.5f, 0.75f);
        panel.rect.anchorMax = new Vector2(0.5f, 0.75f);
        panel.border.raycastTarget = false;

        // 왼쪽 금색 원 + "!"
        RectTransform badgeRect = RuntimeUI.CreateRect("Badge", panel.rect, new Vector2(24f, 0f), new Vector2(56f, 56f));
        badgeRect.anchorMin = new Vector2(0f, 0.5f);
        badgeRect.anchorMax = new Vector2(0f, 0.5f);
        badgeRect.pivot = new Vector2(0f, 0.5f);
        Image badge = badgeRect.gameObject.AddComponent<Image>();
        badge.sprite = RuntimeUI.GetCircleSprite();
        badge.color = UITheme.Gold;
        badge.raycastTarget = false;

        TextMeshProUGUI mark = RuntimeUI.CreateText("Mark", badgeRect, "!", 32f, TextAlignmentOptions.Center);
        RuntimeUI.SetOffsets(mark.rectTransform, 0f, 0f);
        mark.fontStyle = FontStyles.Bold;
        mark.color = UITheme.DarkText;

        // 메시지 (아이콘 오른쪽)
        RectTransform textArea = RuntimeUI.CreateRect("Message", panel.rect, Vector2.zero, Vector2.zero);
        textArea.anchorMin = Vector2.zero;
        textArea.anchorMax = Vector2.one;
        textArea.offsetMin = new Vector2(96f, 12f);
        textArea.offsetMax = new Vector2(-28f, -12f);

        // 스킬 설명처럼 긴 문구도 상자 안에 들어가도록 자동으로 글자 크기 축소 (CreateText 기본 설정)
        TextMeshProUGUI text = RuntimeUI.CreateText("Text", textArea, string.Empty, 34f, TextAlignmentOptions.MidlineLeft);
        RuntimeUI.SetOffsets(text.rectTransform, 0f, 0f);
        text.fontSizeMin = 20f;

        GamePopup popup = root.AddComponent<GamePopup>();
        popup.canvasGroup = group;
        popup.messageText = text;
        popup.panelRect = panel.rect;

        return popup;
    }

    // 슬롯 선택창, ESC 메뉴 등 한글을 쓰는 다른 UI에서도 사용
    public static TMP_FontAsset GetKoreanFont()
    {
        if (isFontLoaded)
            return koreanFont;

        isFontLoaded = true;

        foreach (string family in koreanFontFamilies)
        {
            koreanFont = TMP_FontAsset.CreateFontAsset(family, "Regular");
            if (null != koreanFont)
                break;
        }

        if (null == koreanFont)
            Debug.LogWarning("[GamePopup] 한글 폰트를 찾지 못해 기본 폰트를 사용합니다. 한글이 깨질 수 있습니다.");

        return koreanFont;
    }

    private void ShowMessage(string message, float duration)
    {
        messageText.text = message;

        if (null != showCoroutine)
            StopCoroutine(showCoroutine);

        showCoroutine = StartCoroutine(ShowRoutine(duration));
    }

    // 일시정지(timeScale = 0) 중에도 동작하도록 unscaled 시간 사용
    private IEnumerator ShowRoutine(float duration)
    {
        // 위에서 살짝 내려오며 커지면서 나타남
        float time0 = 0f;
        float startAlpha = canvasGroup.alpha;
        while (time0 < fadeTime)
        {
            time0 += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time0 / fadeTime);
            float ease = 1f - Mathf.Pow(1f - k, 3f);

            canvasGroup.alpha = Mathf.Lerp(startAlpha, 1f, k);
            panelRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(slideDistance, 0f, ease));
            panelRect.localScale = Vector3.one * Mathf.Lerp(0.96f, 1f, ease);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.localScale = Vector3.one;

        float time = 0f;
        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            yield return null;
        }

        yield return Fade(1f, 0f);

        showCoroutine = null;
    }

    private IEnumerator Fade(float from, float to)
    {
        float time = 0f;
        while (time < fadeTime)
        {
            time += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, time / fadeTime);
            yield return null;
        }

        canvasGroup.alpha = to;
    }
}

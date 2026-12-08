using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 시작 화면 하트 버튼
// - 가만히 있을 때: 심장 박동처럼 "두근, 두근" 살짝 뜀 (누를 수 있다는 표시)
// - 마우스를 올리면: 커지고 뒤에 분홍빛이 켜짐
// - 누르면: 꾹 눌렸다가 툭 튀어 오르며 분홍빛이 퍼짐 → 잠시 뒤 슬롯 선택창 열림
public class StartBtn : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public AudioClip titleBGM;

    [Header("Heart Motion")]
    [SerializeField] private float beatInterval = 1.2f;       // 박동 주기 (초)
    [SerializeField] private float beatScale = 0.08f;         // 박동할 때 커지는 정도
    [SerializeField] private float hoverScale = 1.15f;        // 마우스를 올렸을 때 크기
    [SerializeField] private float pressDelay = 0.35f;        // 누른 뒤 슬롯 창이 열리기까지
    [SerializeField] private Color glowColor = new Color(1f, 0.45f, 0.6f, 0.75f);

    private Image glow;
    private bool isHovered = false;
    private bool isStarting = false;
    private float hoverAmount = 0f;    // 0 = 평소, 1 = 마우스 올림 (부드럽게 변함)
    private float pressScale = 1f;     // 누를 때 연출용 크기 배율
    private float glowBurst = 0f;      // 누를 때 퍼지는 빛 (0~1)

    private void Start()
    {
        AudioManager.instance?.PlayBGM(titleBGM);

        // 기본 버튼 색 변화(누르면 살짝 회색)는 끄고 직접 연출
        Button button = GetComponent<Button>();
        if (null != button)
            button.transition = Selectable.Transition.None;

        CreateGlow();
        SaveSlotMenu.OnClosed += OnSlotMenuClosed;

        // 시작 화면 배경 연출 (반딧불이, 잎, 빛줄기, 안개, 나비, 새, 타이틀 움직임, 마우스 시차)
        Canvas canvas = GetComponentInParent<Canvas>();
        if (null != canvas)
        {
            ForestAmbience.AttachToIntro(canvas.rootCanvas);
            CreateQuitButton(canvas.rootCanvas.transform);
        }
    }

    private void OnDestroy()
    {
        SaveSlotMenu.OnClosed -= OnSlotMenuClosed;
    }

    // 화면 오른쪽 아래 "게임 종료" 버튼 (시작 화면이라 저장할 진행 상황이 없어 바로 종료)
    private static void CreateQuitButton(Transform canvas)
    {
        RuntimeUI.RoundedBox box = RuntimeUI.CreateRoundedBox("QuitButton", canvas, new Vector2(-30f - 95f, 30f + 30f), new Vector2(190f, 60f), UITheme.GoldBorder, UITheme.ButtonFill);
        box.rect.anchorMin = new Vector2(1f, 0f);
        box.rect.anchorMax = new Vector2(1f, 0f);
        box.rect.SetAsLastSibling();
        RuntimeUI.CreateRoundedButton(box, 1.05f, SaveSystem.QuitGame);

        TMPro.TextMeshProUGUI text = RuntimeUI.CreateText("Text", box.rect, "게임 종료", 26f, TMPro.TextAlignmentOptions.Center);
        text.fontStyle = TMPro.FontStyles.Bold;
    }

    // 하트 뒤 분홍빛 (하트보다 넓고 부드럽게)
    // 자식으로 넣으면 하트 위에 그려지므로, 같은 부모 아래 하트 바로 앞 순서(=뒤쪽)에 둠
    private void CreateGlow()
    {
        RectTransform heart = (RectTransform)transform;
        RectTransform glowRect = RuntimeUI.CreateRect("HeartGlow", heart.parent, heart.anchoredPosition, heart.sizeDelta * 2.2f);
        glowRect.anchorMin = heart.anchorMin;
        glowRect.anchorMax = heart.anchorMax;
        glowRect.pivot = heart.pivot;
        glowRect.anchoredPosition = heart.anchoredPosition;
        glowRect.SetSiblingIndex(heart.GetSiblingIndex());

        glow = glowRect.gameObject.AddComponent<Image>();
        glow.sprite = RuntimeUI.GetSoftGlowSprite();
        glow.raycastTarget = false;
        glow.color = new Color(glowColor.r, glowColor.g, glowColor.b, 0f);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
    }

    // 시작 버튼 (씬의 버튼에 연결되어 있음): 누르는 연출 후 슬롯 선택창 열기
    public void RobbyStart()
    {
        if (isStarting)
            return;

        isStarting = true;
        AudioManager.instance?.PlaySFX("BtnSound");
        StartCoroutine(PressRoutine());
    }

    private IEnumerator PressRoutine()
    {
        // 꾹 눌림 (작아짐)
        yield return Animate(0.08f, k => pressScale = Mathf.Lerp(1f, 0.82f, k));

        // 툭 튀어 오르며 빛이 퍼짐
        float popTime = Mathf.Max(0.05f, pressDelay - 0.08f);
        yield return Animate(popTime, k =>
        {
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            pressScale = Mathf.Lerp(0.82f, 1.3f, ease);
            glowBurst = k;
        });

        SaveSlotMenu.Open();

        // 슬롯 창이 열리는 동안 하트는 원래 크기로 돌아감
        yield return Animate(0.25f, k =>
        {
            pressScale = Mathf.Lerp(1.3f, 1f, k);
            glowBurst = 1f - k;
        });

        glowBurst = 0f;
    }

    // duration 동안 0→1로 진행값을 넘겨줌 (일시정지와 상관없이 실제 시간 기준)
    private static IEnumerator Animate(float duration, System.Action<float> step)
    {
        float time = 0f;
        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            step(Mathf.Clamp01(time / duration));
            yield return null;
        }

        step(1f);
    }

    private void OnSlotMenuClosed()
    {
        isStarting = false;
        pressScale = 1f;
        glowBurst = 0f;
    }

    private void Update()
    {
        float deltaTime = Time.unscaledDeltaTime;
        hoverAmount = Mathf.MoveTowards(hoverAmount, (isHovered && !isStarting) ? 1f : 0f, deltaTime * 6f);

        // "두근, 두근" 두 번 뛰고 쉬는 심장 박동 (마우스를 올리거나 누르는 중에는 멈춤)
        float beat = 0f;
        if (!isStarting && hoverAmount < 0.99f)
        {
            float phase = (Time.unscaledTime % beatInterval) / beatInterval;
            beat = Pulse(phase, 0f, 0.12f) + 0.6f * Pulse(phase, 0.18f, 0.12f);
        }

        float scale = Mathf.Lerp(1f + beat * beatScale, hoverScale, hoverAmount) * pressScale;
        transform.localScale = new Vector3(scale, scale, 1f);

        if (null != glow)
        {
            // 마우스를 올리면 은은하게, 누르면 크게 퍼지며 사라짐
            float hoverGlow = hoverAmount * 0.6f;
            float burstGlow = Mathf.Sin(glowBurst * Mathf.PI);
            Color color = glowColor;
            color.a = glowColor.a * Mathf.Max(hoverGlow, burstGlow);
            glow.color = color;
            glow.rectTransform.localScale = Vector3.one * (scale * (1f + glowBurst * 0.8f));
        }
    }

    // start부터 length 동안 0→1→0으로 부드럽게 솟았다 내려오는 값
    private static float Pulse(float phase, float start, float length)
    {
        float t = (phase - start) / length;
        return (t < 0f || t > 1f) ? 0f : Mathf.Sin(t * Mathf.PI);
    }
}

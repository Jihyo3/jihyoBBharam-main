using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 새 게임 로비 튜토리얼: 화면 위쪽에 미션을 하나씩 보여주고, 실제로 해내면 다음 단계로
//   ① A/D 이동 → ② Space 슬라이드 → ③ J 공격 → ④ 포탈로 가서 첫 보스 (+ ESC 메뉴 / 조작법 버튼 안내)
// 로비의 기존 안내판/장식 오브젝트는 그대로 두고 그 위에 겹쳐서 보여줌 (안내판과 같은 순서)
// 언제든 "건너뛰기" 가능, 완료 여부는 슬롯마다 저장됨 (SaveSystem.TutorialDone)
public class TutorialGuide : MonoBehaviour
{
    // 로비 안내판 순서(이동 → 슬라이드 → 공격)와 같게
    private enum Step
    {
        Move,
        Slide,
        Attack,
        GoToPortal,
        Finished
    }

    private const float moveDistanceGoal = 3f;   // 이만큼 걸으면 이동 미션 완료 (월드 단위)
    private const float praiseTime = 0.9f;       // "잘했어요!" 보여주는 시간

    private static readonly string[] stepTexts =
    {
        "<color=#FAC752>A / D</color> 키로 좌우로 이동해 보세요",
        "<color=#FAC752>Space</color> 키로 슬라이드! <size=75%>슬라이드 중에는 공격을 피해요 (스태미나 사용)</size>",
        "<color=#FAC752>J</color> 키를 눌러 공격해 보세요 <size=75%>(누르고 있으면 연사)</size>",
        "오른쪽 끝 <color=#FAC752>포탈</color>로 가서 첫 보스를 쓰러뜨리세요!\n<size=70%><color=#9EA3B3>ESC: 메뉴 · 왼쪽 위 게임기 버튼: 조작법 다시 보기</color></size>",
    };

    private Step step = Step.Move;
    private bool isPraising = false;

    private PlayerController controller;
    private Transform playerTransform;
    private float lastPlayerX;
    private float movedDistance;

    private GameObject canvasRoot;
    private CanvasGroup canvasGroup;
    private TextMeshProUGUI stepNumber;
    private TextMeshProUGUI missionText;
    private RuntimeUI.RoundedBox panel;
    private GameObject skipButton;

    // 로비에서 새 게임일 때만 시작
    public static void TryStart()
    {
        if (SaveSystem.TutorialDone || null == GameManager.Instance.Player)
            return;

        new GameObject("TutorialGuide").AddComponent<TutorialGuide>();
    }

    private void Start()
    {
        Player player = GameManager.Instance.Player;
        controller = player.controller;
        playerTransform = player.transform;
        lastPlayerX = playerTransform.position.x;

        controller.OnAttackUsed += OnAttack;
        controller.OnSlideUsed += OnSlide;

        Build();
        ShowStep();
    }

    private void OnDestroy()
    {
        if (null != controller)
        {
            controller.OnAttackUsed -= OnAttack;
            controller.OnSlideUsed -= OnSlide;
        }

        // 씬에 속한 오브젝트라 다른 씬으로 가면 함께 사라짐
        if (null != canvasRoot)
            Destroy(canvasRoot);
    }

    #region 미션 확인
    private void Update()
    {
        if (Step.Move != step || isPraising || null == playerTransform)
            return;

        float x = playerTransform.position.x;
        movedDistance += Mathf.Abs(x - lastPlayerX);
        lastPlayerX = x;

        if (movedDistance >= moveDistanceGoal)
            CompleteStep();
    }

    private void OnAttack()
    {
        if (Step.Attack == step && !isPraising)
            CompleteStep();
    }

    private void OnSlide()
    {
        if (Step.Slide == step && !isPraising)
            CompleteStep();
    }

    private void CompleteStep()
    {
        StartCoroutine(PraiseAndNext());
    }

    private IEnumerator PraiseAndNext()
    {
        isPraising = true;
        AudioManager.instance?.PlaySFX("Upgrade");

        missionText.text = "<color=#FAC752>잘했어요!</color>";
        panel.fill.color = UITheme.ButtonOpenFill;
        yield return new WaitForSecondsRealtime(praiseTime);

        panel.fill.color = UITheme.PopupFill;
        step = (Step)((int)step + 1);
        isPraising = false;
        ShowStep();
    }

    private void ShowStep()
    {
        if (Step.Finished <= step)
            return;

        int index = (int)step;
        stepNumber.text = (index + 1).ToString();
        missionText.text = stepTexts[index];
        StartCoroutine(PopIn());

        // 마지막 안내(포탈)까지 왔으면 기본 조작은 다 익힌 것 → 완료 처리 (이후 다시 나오지 않음)
        if (Step.GoToPortal == step)
        {
            SaveSystem.MarkTutorialDone();
            skipButton.SetActive(false);
        }
    }

    private void Skip()
    {
        SaveSystem.MarkTutorialDone();
        step = Step.Finished;
        Destroy(gameObject);
    }
    #endregion

    #region UI
    private void Build()
    {
        canvasRoot = RuntimeUI.CreateCanvas("TutorialCanvas", 850);
        canvasGroup = canvasRoot.AddComponent<CanvasGroup>();

        // 스테이지 창 아래, 화면 위쪽 가운데 (게임 화면 클릭은 막지 않음)
        panel = RuntimeUI.CreateRoundedBox("MissionPanel", canvasRoot.transform, new Vector2(0f, -160f), new Vector2(900f, 100f), UITheme.GoldBorder, UITheme.PopupFill);
        panel.rect.anchorMin = new Vector2(0.5f, 1f);
        panel.rect.anchorMax = new Vector2(0.5f, 1f);
        panel.border.raycastTarget = false;

        // 왼쪽 단계 번호 동그라미
        RectTransform badgeRect = RuntimeUI.CreateRect("StepBadge", panel.rect, new Vector2(22f, 0f), new Vector2(58f, 58f));
        badgeRect.anchorMin = new Vector2(0f, 0.5f);
        badgeRect.anchorMax = new Vector2(0f, 0.5f);
        badgeRect.pivot = new Vector2(0f, 0.5f);
        Image badge = badgeRect.gameObject.AddComponent<Image>();
        badge.sprite = RuntimeUI.GetCircleSprite();
        badge.color = UITheme.Gold;
        badge.raycastTarget = false;

        stepNumber = RuntimeUI.CreateText("Number", badgeRect, "1", 30f, TextAlignmentOptions.Center);
        RuntimeUI.SetOffsets(stepNumber.rectTransform, 0f, 0f);
        stepNumber.fontStyle = FontStyles.Bold;
        stepNumber.color = UITheme.DarkText;

        // 미션 글자
        RectTransform textRect = RuntimeUI.CreateRect("Mission", panel.rect, Vector2.zero, Vector2.zero);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(96f, 8f);
        textRect.offsetMax = new Vector2(-170f, -8f);
        missionText = RuntimeUI.CreateText("Text", textRect, string.Empty, 30f, TextAlignmentOptions.MidlineLeft);
        RuntimeUI.SetOffsets(missionText.rectTransform, 0f, 0f);
        missionText.fontStyle = FontStyles.Bold;

        // 오른쪽 건너뛰기 버튼
        RuntimeUI.RoundedBox skip = RuntimeUI.CreateRoundedBox("Skip", panel.rect, new Vector2(-20f - 70f, 0f), new Vector2(140f, 52f), UITheme.GoldSoft, UITheme.ButtonFill, 2f, 1.4f);
        skip.rect.anchorMin = new Vector2(1f, 0.5f);
        skip.rect.anchorMax = new Vector2(1f, 0.5f);
        RuntimeUI.CreateRoundedButton(skip, 1.05f, Skip);
        TextMeshProUGUI skipText = RuntimeUI.CreateText("Text", skip.rect, "건너뛰기", 22f, TextAlignmentOptions.Center);
        skipText.fontStyle = FontStyles.Bold;
        skipButton = skip.rect.gameObject;
    }

    // 새 미션이 나올 때 살짝 커지며 나타남
    private IEnumerator PopIn()
    {
        float time = 0f;
        const float duration = 0.25f;
        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / duration);
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            canvasGroup.alpha = k;
            panel.rect.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, ease);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        panel.rect.localScale = Vector3.one;
    }
    #endregion
}

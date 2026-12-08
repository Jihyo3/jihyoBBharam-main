using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainUI : MonoBehaviour
{
    [SerializeField]
    private TextMeshProUGUI stageNum;
    [SerializeField]
    private TextMeshProUGUI goldAmount;
    [SerializeField]
    private TextMeshProUGUI attackTxt;
    [SerializeField]
    private TextMeshProUGUI defenseTxt;
    [SerializeField]
    private Slider hpBar;
    [SerializeField]
    private Slider stBar;

    private PlayerStatHandler playerStatHandler;
    private HealthSystem healthSystem;
    private PlayerController playerController;

    // 상단 UI 크기 (원래: 스테이지 창 250x55 글자 36 / 코인 패널 120x45 / 보스 체력바 350x35)
    private static readonly Vector2 stagePanelSize = new Vector2(290f, 58f);
    private const float stageFontSize = 38f;
    // 원래 스테이지 창 아래 끝(-65)과 보스 체력바 위 끝(-75) 간격 10 → 창이 3 커진 만큼 내려서 간격 12 유지
    private const float bossUIShiftDown = 5f;
    private static readonly Vector2 goldPanelSize = new Vector2(160f, 54f);
    private const float goldPanelY = -80f; // 코인 아이콘 중심 기준 (아이콘 아래쪽에 붙도록)

    private void Start()
    {
        playerStatHandler = GameManager.Instance.Player.GetComponent<PlayerStatHandler>();
        healthSystem = GameManager.Instance.Player.GetComponent<HealthSystem>();
        playerController = GameManager.Instance.Player.controller;

        StyleStagePanel();
        StyleGoldPanel();

        // 배경 입체감 (시작 화면과 같은 숲 연출 + 카메라 이동에 따른 시차)
        GameObject backgroundCanvas = GameObject.Find("BGCanvas");
        if (null != backgroundCanvas)
            ForestAmbience.AttachToGame(backgroundCanvas.GetComponent<Canvas>());

        // 새 게임 로비 튜토리얼 (이미 끝냈으면 나오지 않음)
        if ("RobbyScene" == UnityEngine.SceneManagement.SceneManager.GetActiveScene().name)
            TutorialGuide.TryStart();

        // 마우스를 올렸을 때만 "현재 / 최대" 수치 표시
        if (null != hpBar)
        {
            hpBar.interactable = false; // 마우스로 끌어서 값이 바뀌지 않도록
            BarHoverTooltip.Attach(hpBar.gameObject, () =>
                $"HP {Mathf.CeilToInt(healthSystem.CurrentHealth)} / {Mathf.CeilToInt(healthSystem.MaxHealth)}");
        }

        // 스킬 아이콘(K, L, 회피 반격): 체력/스태미나바 왼쪽에 한 줄로
        // 바는 하단 가운데 기준 가로 250(왼쪽 끝 x=-125), 스태미나바 y=40~70 / 체력바 y=95~125
        // 오른쪽에는 공격력/방어력 아이콘(x=180)이 있어서 왼쪽에 배치
        if (null != stBar && null != playerController)
            SkillHud.Create(stBar.transform.parent, new Vector2(-140f, 82.5f), playerController);

        if (null != stBar)
        {
            stBar.interactable = false;
            BarHoverTooltip.Attach(stBar.gameObject, () =>
                $"ST {Mathf.FloorToInt(playerController.CurrentStamina)} / {Mathf.FloorToInt(playerController.MaxStamina)}");
        }
    }

    // 상단 "STAGE 0" 창을 다른 UI(조작법/슬롯 선택/일시정지)와 같은 스타일로
    // (프리팹은 그대로 두고 실행할 때 꾸밈: StagePanel 안에 "STAGE" 글자와 숫자)
    private void StyleStagePanel()
    {
        if (null == stageNum || null == stageNum.transform.parent)
            return;

        Transform panel = stageNum.transform.parent;

        // 상자: 바깥 이미지는 금색 둥근 테두리, 안쪽에 어두운 바탕을 글자 뒤로 추가
        Image border = panel.GetComponent<Image>();
        if (null != border)
            RuntimeUI.StyleBordered(border, UITheme.GoldBorder, UITheme.ButtonFill);

        // 원래 250x55보다 조금 크게 (보스 체력바 폭 350보다는 작게)
        RectTransform panelRect = (RectTransform)panel;
        Vector2 originSize = panelRect.sizeDelta;
        panelRect.sizeDelta = stagePanelSize;
        float widthScale = stagePanelSize.x / Mathf.Max(1f, originSize.x);

        // "STAGE"는 금색, 숫자는 흰색 (커진 폭에 맞춰 가로 위치도 같은 비율로 벌림)
        foreach (TextMeshProUGUI text in panel.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            text.fontStyle = FontStyles.Bold;
            text.color = (text == stageNum) ? Color.white : UITheme.Gold;
            text.fontSize = stageFontSize;

            Vector2 position = text.rectTransform.anchoredPosition;
            text.rectTransform.anchoredPosition = new Vector2(position.x * widthScale, position.y);
        }

        // 글자와 숫자 사이 얇은 금색 세로선
        RectTransform divider = RuntimeUI.CreateRect("Divider", panel, new Vector2(42f * widthScale, 0f), new Vector2(2f, 34f));
        Image dividerImage = divider.gameObject.AddComponent<Image>();
        dividerImage.color = UITheme.GoldLine;
        dividerImage.raycastTarget = false;

        // 보스 체력창은 스테이지 창 바로 아래에 있어서 창이 커진 만큼 아래로 내림
        foreach (RectTransform rect in GetComponentsInChildren<RectTransform>(true))
        {
            if ("BossStatusUI" == rect.name)
            {
                rect.anchoredPosition += new Vector2(0f, -bossUIShiftDown);
                break;
            }
        }
    }

    // 오른쪽 위 코인 창: 코인 아이콘(GoldIcon) 아래 숫자 패널(ImagePanel 120x45)
    private void StyleGoldPanel()
    {
        if (null == goldAmount || null == goldAmount.transform.parent)
            return;

        Transform panel = goldAmount.transform.parent;

        // 원래 120x45는 숫자(크기 50)가 패널 밖으로 넘쳐서 작아 보임 → 코인 아이콘(100x100)에 맞춰 키움
        // (아이콘이 화면 오른쪽 끝에서 34 떨어져 있어 폭 160까지는 화면 안에 들어옴)
        RectTransform panelRect = (RectTransform)panel;
        panelRect.sizeDelta = goldPanelSize;
        panelRect.anchoredPosition = new Vector2(panelRect.anchoredPosition.x, goldPanelY);

        Image border = panel.GetComponent<Image>();
        if (null != border)
            RuntimeUI.StyleBordered(border, UITheme.GoldBorder, UITheme.ButtonFill);

        // 숫자는 패널 안에 꽉 차게, 자리수가 많아지면 패널을 넘지 않도록 조금씩 줄어듦
        RectTransform textRect = goldAmount.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10f, 0f);
        textRect.offsetMax = new Vector2(-10f, 0f);
        goldAmount.enableAutoSizing = true;
        goldAmount.fontSizeMin = 28f;
        goldAmount.fontSizeMax = 44f;
        goldAmount.alignment = TextAlignmentOptions.Center;
        goldAmount.fontStyle = FontStyles.Bold;
        goldAmount.color = UITheme.Gold;

        // 코인 아이콘도 같은 금색으로
        Image coinIcon = panel.parent.GetComponent<Image>();
        if (null != coinIcon)
            coinIcon.color = UITheme.Gold;
    }

    public void Update()
    {
        stageNum.text = GameManager.Instance.STAGE.ToString();
        goldAmount.text = GameManager.Instance.GOLD.ToString();
        attackTxt.text = playerStatHandler.CurrentStat.attack.ToString();
        if(playerStatHandler.CurrentStat is PlayerStat current)
        {
            // 방어력 = 받는 데미지 감소율(%)
            // 실제 적용되는 값과 같도록 최대치(60%)에서 멈춤
            defenseTxt.text = Mathf.Min(current.defense, HealthSystem.maxDefenseReduction).ToString("0") + "%";
        }
        if (0f < healthSystem.MaxHealth)
            hpBar.value = healthSystem.CurrentHealth / healthSystem.MaxHealth;
        if ((null != stBar) && (0f < playerController.MaxStamina))
            stBar.value = playerController.CurrentStamina / playerController.MaxStamina;
    }
}

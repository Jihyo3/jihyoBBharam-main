using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ESC로 여닫는 메뉴: 계속하기 / 타이틀로 / 게임 종료 (열려 있는 동안 게임 일시정지)
// 플레이어에 붙어서 씬이 바뀌어도 유지됨
public class PauseMenu : MonoBehaviour
{
    private GameObject menuRoot;
    private TextMeshProUGUI infoText;
    private PlayerController controller;
    private HealthSystem healthSystem;

    private bool isOpen = false;
    private float timeScaleBeforePause = 1f;

    public static bool IsPaused { get; private set; }

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        healthSystem = GetComponent<HealthSystem>();
    }

    private void Update()
    {
        if (null != Keyboard.current && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (isOpen)
                Close();
            else
                Open();
        }
    }

    private void Open()
    {
        if (null == menuRoot)
            Build();

        isOpen = true;
        IsPaused = true;
        menuRoot.SetActive(true);

        // 보스전에서는 진행 상황이 저장되지 않는다는 점을 안내
        bool isBossStage = "MainScene" == SceneManager.GetActiveScene().name;
        infoText.text = isBossStage
            ? "보스전 도중에는 저장되지 않습니다.\n(마지막으로 마을에 있던 때까지 저장됨)"
            : "진행 상황은 마을에서 자동 저장됩니다.";

        timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;

        if (!IsDead())
            controller.SetControllable(false);
    }

    private void Close()
    {
        isOpen = false;
        IsPaused = false;

        if (null != menuRoot)
            menuRoot.SetActive(false);

        // 슬로모션 중에 열었으면 그 배율로 복귀
        Time.timeScale = (0f < timeScaleBeforePause) ? timeScaleBeforePause : 1f;

        if (!IsDead())
            controller.SetControllable(true);
    }

    private bool IsDead() => (null != healthSystem) && healthSystem.IsDead;

    private void GoToTitle()
    {
        isOpen = false;
        IsPaused = false;
        SaveSystem.ReturnToTitle();
    }

    // 실수로 끄지 않도록 3초 안에 한 번 더 눌러야 종료
    private const float quitConfirmTime = 3f;
    private float quitConfirmUntil = 0f;
    private TextMeshProUGUI quitText;
    private RuntimeUI.RoundedBox quitBox;

    private void QuitGame()
    {
        if (Time.unscaledTime <= quitConfirmUntil)
        {
            isOpen = false;
            IsPaused = false;
            SaveSystem.QuitGame();
            return;
        }

        quitConfirmUntil = Time.unscaledTime + quitConfirmTime;
        quitText.text = "한 번 더 누르면 종료";
        quitBox.fill.color = UITheme.DangerConfirmFill;
    }

    private void LateUpdate()
    {
        // 확인 대기 시간이 지나면 원래 글자로
        if (null != quitText && isOpen && Time.unscaledTime > quitConfirmUntil && "게임 종료" != quitText.text)
        {
            quitText.text = "게임 종료";
            quitBox.fill.color = UITheme.DangerFill;
        }
    }

    private void Build()
    {
        menuRoot = RuntimeUI.CreateCanvas("PauseMenu", 950);
        DontDestroyOnLoad(menuRoot);

        // 뒤쪽 게임 화면 어둡게 + 클릭 막기
        RuntimeUI.CreateFullImage("Dim", menuRoot.transform, new Color(0f, 0f, 0f, 0.6f), true);

        // 조작법/슬롯 선택창과 같은 스타일: 금색 둥근 테두리 + 어두운 바탕
        RuntimeUI.RoundedBox panel = RuntimeUI.CreateRoundedBox("Panel", menuRoot.transform, Vector2.zero, new Vector2(560f, 560f), UITheme.GoldSoft, UITheme.PopupFill);

        // 제목 + 구분선
        RectTransform titleArea = RuntimeUI.CreateRect("Title", panel.rect, new Vector2(0f, 225f), new Vector2(480f, 56f));
        TextMeshProUGUI title = RuntimeUI.CreateText("Text", titleArea, "일시정지", 40f, TextAlignmentOptions.Center);
        RuntimeUI.SetOffsets(title.rectTransform, 0f, 0f);
        title.fontStyle = FontStyles.Bold;
        title.color = UITheme.Gold;

        RectTransform divider = RuntimeUI.CreateRect("Divider", panel.rect, new Vector2(0f, 188f), new Vector2(480f, 2f));
        Image dividerImage = divider.gameObject.AddComponent<Image>();
        dividerImage.color = UITheme.GoldLine;
        dividerImage.raycastTarget = false;

        // 계속하기 (금색 테두리) / 타이틀로 · 게임 종료 (금색 테두리 + 빨간 바탕)
        CreateMenuButton(panel.rect, "Resume", "계속하기", new Vector2(0f, 105f), UITheme.GoldBorder, UITheme.ButtonFill, Close);
        CreateMenuButton(panel.rect, "Title", "타이틀로", new Vector2(0f, 10f), UITheme.GoldBorder, UITheme.DangerFill, GoToTitle);
        quitBox = CreateMenuButton(panel.rect, "Quit", "게임 종료", new Vector2(0f, -85f), UITheme.GoldBorder, UITheme.DangerFill, QuitGame);
        quitText = quitBox.rect.GetComponentInChildren<TextMeshProUGUI>();

        // 안내 문구
        RectTransform infoArea = RuntimeUI.CreateRect("Info", panel.rect, new Vector2(0f, -200f), new Vector2(480f, 76f));
        infoText = RuntimeUI.CreateText("Text", infoArea, string.Empty, 22f, TextAlignmentOptions.Center);
        RuntimeUI.SetOffsets(infoText.rectTransform, 0f, 0f);
        infoText.color = UITheme.MutedText;

        menuRoot.SetActive(false);
    }

    private static RuntimeUI.RoundedBox CreateMenuButton(Transform parent, string name, string label, Vector2 position, Color border, Color fill, UnityEngine.Events.UnityAction onClick)
    {
        RuntimeUI.RoundedBox box = RuntimeUI.CreateRoundedBox(name, parent, position, new Vector2(380f, 76f), border, fill);
        RuntimeUI.CreateRoundedButton(box, 1.04f, onClick);

        TextMeshProUGUI text = RuntimeUI.CreateText("Text", box.rect, label, 32f, TextAlignmentOptions.Center);
        text.fontStyle = FontStyles.Bold;
        return box;
    }

    private void OnDestroy()
    {
        // 타이틀로 돌아가며 플레이어가 사라질 때 메뉴도 함께 정리
        if (null != menuRoot)
            Destroy(menuRoot);

        if (isOpen)
        {
            IsPaused = false;
            Time.timeScale = 1f;
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 화면 왼쪽 위 "조작법" 버튼: 누르면 조작법 팝업이 열리고, 다시 누르면 닫힘
// (위쪽 가운데는 스테이지/보스 체력바, 오른쪽 위는 골드 표시가 있어 왼쪽 위에 배치)
// 플레이어에 붙어서 씬이 바뀌어도 유지됨
public class ControlsHelp : MonoBehaviour
{
    // 키 / 설명
    private static readonly string[,] controls =
    {
        { "A / D",   "이동" },
        { "J",       "기본 공격 (누르고 있으면 연사)" },
        { "Space",   "슬라이드 (스태미나 소모, 슬라이드 중 무적)" },
        { "K",       "차지샷 (상점에서 스킬 구매 후 사용)" },
        { "L",       "산탄 사격 (상점에서 스킬 구매 후 사용)" },
        { "패시브",  "회피 반격: 슬라이드 직후 공격 강화 (구매 시)" },
        { "F",       "NPC와 대화 (상점 / 여관)" },
        { "ESC",     "메뉴 (계속하기 / 타이틀로)" },
    };

    // 색상 (슬롯 선택창과 같은 UITheme 사용)
    private static readonly Color gold = UITheme.Gold;
    private static readonly Color borderColor = UITheme.GoldBorder;
    private static readonly Color buttonFill = UITheme.ButtonFill;
    private static readonly Color buttonOpenFill = UITheme.ButtonOpenFill;
    private static readonly Color popupFill = UITheme.PopupFill;
    private static readonly Color keycapFill = UITheme.KeycapFill;
    private static readonly Color darkText = UITheme.DarkText;

    private const float rowHeight = 46f;
    private static readonly Vector2 buttonSize = new Vector2(64f, 64f);

    private GameObject canvasRoot;
    private GameObject popup;
    private Image buttonInner;
    private readonly System.Collections.Generic.List<Image> iconBody = new System.Collections.Generic.List<Image>();

    private void Start()
    {
        Build();
    }

    private void Build()
    {
        // ESC 메뉴(950)보다 아래 → 일시정지 중에는 가려져서 눌리지 않음
        canvasRoot = RuntimeUI.CreateCanvas("ControlsHelp", 900);
        DontDestroyOnLoad(canvasRoot);

        BuildButton();
        BuildPopup();

        popup.SetActive(false);
    }

    // [ 🎮 ] 둥근 정사각형 버튼: 금색 테두리 + 어두운 바탕 + 도형으로 그린 게임기 아이콘
    // (게임 글꼴은 컬러 이모지를 지원하지 않아 이모지 대신 직접 그림)
    private void BuildButton()
    {
        // 바깥(테두리)
        RectTransform root = CreateRect("HelpButton", canvasRoot.transform, Vector2.zero, buttonSize);
        root.anchorMin = new Vector2(0f, 1f);
        root.anchorMax = new Vector2(0f, 1f);
        root.pivot = new Vector2(0.5f, 0.5f); // 마우스를 올렸을 때 가운데 기준으로 커지도록
        root.anchoredPosition = new Vector2(20f + buttonSize.x * 0.5f, -20f - buttonSize.y * 0.5f);

        Image border = root.gameObject.AddComponent<Image>();
        RuntimeUI.MakeRounded(border);
        border.color = borderColor;

        Button button = root.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None; // 색은 열림/닫힘 상태에 맞춰 직접 바꿈
        button.targetGraphic = border;
        button.onClick.AddListener(() =>
        {
            AudioManager.instance?.PlaySFX("BtnSound");
            Toggle();
        });

        root.gameObject.AddComponent<UIHoverScale>();

        // 안쪽 바탕 (테두리 두께 2)
        buttonInner = CreateStretchImage("Inner", root, 2f);
        RuntimeUI.MakeRounded(buttonInner);
        buttonInner.color = buttonFill;

        BuildGamepadIcon(root);
    }

    // 게임기 아이콘: 둥근 몸체 + 양쪽 손잡이(금색), 왼쪽 십자키 + 오른쪽 버튼 2개(어두운색)
    private void BuildGamepadIcon(Transform parent)
    {
        RectTransform icon = CreateRect("GamepadIcon", parent, new Vector2(0f, 1f), new Vector2(44f, 30f));

        // 몸체와 손잡이 (열렸을 때 흰색으로 바뀌는 부분)
        iconBody.Clear();
        iconBody.Add(CreateShape("LeftGrip", icon, new Vector2(-13f, -7f), new Vector2(17f, 17f), true));
        iconBody.Add(CreateShape("RightGrip", icon, new Vector2(13f, -7f), new Vector2(17f, 17f), true));
        Image body = CreateShape("Body", icon, new Vector2(0f, 1f), new Vector2(44f, 22f), false);
        RuntimeUI.MakeRounded(body, 2f);
        iconBody.Add(body);

        foreach (Image part in iconBody)
            part.color = gold;

        // 십자키
        CreateShape("DpadH", icon, new Vector2(-11f, 1f), new Vector2(11f, 3.5f), false).color = darkText;
        CreateShape("DpadV", icon, new Vector2(-11f, 1f), new Vector2(3.5f, 11f), false).color = darkText;

        // 버튼 2개
        CreateShape("ButtonA", icon, new Vector2(8f, -1f), new Vector2(5.5f, 5.5f), true).color = darkText;
        CreateShape("ButtonB", icon, new Vector2(13.5f, 3.5f), new Vector2(5.5f, 5.5f), true).color = darkText;
    }

    // 아이콘 조각 (circle: 원 / 아니면 사각형)
    private static Image CreateShape(string name, Transform parent, Vector2 position, Vector2 size, bool circle)
    {
        RectTransform rect = CreateRect(name, parent, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        if (circle)
            image.sprite = RuntimeUI.GetCircleSprite();
        image.raycastTarget = false;
        return image;
    }

    // 버튼 아래 팝업: 같은 둥근 테두리 + 제목 + 구분선 + 키캡 모양 키 표시
    private void BuildPopup()
    {
        float popupHeight = 80f + controls.GetLength(0) * rowHeight + 16f;

        RectTransform popupRect = CreateRect("Popup", canvasRoot.transform, new Vector2(20f, -20f - buttonSize.y - 12f), new Vector2(640f, popupHeight));
        SetTopLeft(popupRect);
        popup = popupRect.gameObject;

        // 팝업은 게임 화면 클릭을 막지 않음
        Image border = popup.AddComponent<Image>();
        RuntimeUI.MakeRounded(border);
        border.color = new Color(gold.r, gold.g, gold.b, 0.6f);
        border.raycastTarget = false;

        Image inner = CreateStretchImage("Inner", popupRect, 2f);
        RuntimeUI.MakeRounded(inner);
        inner.color = popupFill;

        // 제목
        RectTransform titleArea = CreateRect("Title", popupRect, new Vector2(24f, -14f), new Vector2(400f, 46f));
        SetTopLeft(titleArea);
        TextMeshProUGUI title = RuntimeUI.CreateText("Text", titleArea, "조작법", 30f, TextAlignmentOptions.Left);
        SetOffsets(title.rectTransform, 0f, 0f);
        title.fontStyle = FontStyles.Bold;
        title.color = gold;

        // 구분선
        RectTransform divider = CreateRect("Divider", popupRect, new Vector2(24f, -64f), new Vector2(592f, 2f));
        SetTopLeft(divider);
        Image dividerImage = divider.gameObject.AddComponent<Image>();
        dividerImage.color = new Color(gold.r, gold.g, gold.b, 0.35f);
        dividerImage.raycastTarget = false;

        for (int i = 0; i < controls.GetLength(0); ++i)
        {
            float y = -80f - i * rowHeight;

            // 키캡
            RectTransform keycap = CreateRect($"Key{i}", popupRect, new Vector2(24f, y - 6f), new Vector2(112f, 34f));
            SetTopLeft(keycap);
            Image keycapImage = keycap.gameObject.AddComponent<Image>();
            RuntimeUI.MakeRounded(keycapImage, 1.6f);
            keycapImage.color = keycapFill;
            keycapImage.raycastTarget = false;

            TextMeshProUGUI keyText = RuntimeUI.CreateText("Text", keycap, controls[i, 0], 20f, TextAlignmentOptions.Center);
            SetOffsets(keyText.rectTransform, 6f, 2f);
            keyText.fontStyle = FontStyles.Bold;
            keyText.color = gold;

            // 설명
            RectTransform descArea = CreateRect($"Desc{i}", popupRect, new Vector2(152f, y), new Vector2(470f, rowHeight));
            SetTopLeft(descArea);
            TextMeshProUGUI desc = RuntimeUI.CreateText("Text", descArea, controls[i, 1], 22f, TextAlignmentOptions.Left);
            SetOffsets(desc.rectTransform, 0f, 0f);
        }
    }

    private void Toggle()
    {
        bool open = !popup.activeSelf;
        popup.SetActive(open);

        // 열려 있는 동안 버튼을 주황색으로, 게임기 아이콘을 흰색으로 강조
        buttonInner.color = open ? buttonOpenFill : buttonFill;
        foreach (Image part in iconBody)
            part.color = open ? Color.white : gold;
    }

    #region UI 배치 도우미
    private static RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    // 부모의 왼쪽 위 모서리 기준으로 배치
    private static void SetTopLeft(RectTransform rect)
    {
        Vector2 position = rect.anchoredPosition;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
    }

    // 부모를 꽉 채우되 inset만큼 안쪽으로 들어간 이미지 (테두리 표현용)
    private static Image CreateStretchImage(string name, Transform parent, float inset)
    {
        RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.zero);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);

        Image image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    // RuntimeUI.CreateText의 기본 여백 대신 원하는 여백으로
    private static void SetOffsets(RectTransform rect, float horizontal, float vertical)
    {
        rect.offsetMin = new Vector2(horizontal, vertical);
        rect.offsetMax = new Vector2(-horizontal, -vertical);
    }
    #endregion

    private void OnDestroy()
    {
        // 타이틀로 돌아가며 플레이어가 사라질 때 함께 정리
        if (null != canvasRoot)
            Destroy(canvasRoot);
    }
}

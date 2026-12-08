using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 시작 화면의 세이브 슬롯 선택창 (슬롯 3개) - 조작법 팝업과 같은 색/스타일(UITheme)
// 빈 슬롯 → 이름을 정하고 새 게임, 저장된 슬롯 → 이어하기, "이름"으로 이름 수정, 삭제는 한 번 더 눌러야 실행
public class SaveSlotMenu : MonoBehaviour
{
    private const float deleteConfirmTime = 3f;

    private static readonly Vector2 panelSize = new Vector2(1000f, 640f);
    private static readonly Vector2 cardSize = new Vector2(920f, 112f);
    private const float cardTop = 116f;
    private const float cardSpacing = 128f;

    private static SaveSlotMenu instance;

    // 닫혔을 때 알림 (시작 화면 하트 버튼이 원래 상태로 돌아가도록)
    public static event Action OnClosed;

    private const float openTime = 0.25f;
    private CanvasGroup canvasGroup;
    private RectTransform panelRect;
    private Coroutine openCoroutine;

    // 슬롯 카드 하나를 구성하는 UI
    private class SlotCard
    {
        public RuntimeUI.RoundedBox card;
        public Image badge;
        public TextMeshProUGUI number;
        public TextMeshProUGUI info;
        public RuntimeUI.RoundedBox deleteBox;
        public TextMeshProUGUI deleteText;
        public RuntimeUI.RoundedBox renameBox;
    }

    private GameObject menuRoot;
    private readonly SlotCard[] slots = new SlotCard[SaveSystem.SlotCount];

    // 이름 입력창 (새 게임 / 이름 수정 공용)
    private GameObject nameDialog;
    private TextMeshProUGUI nameDialogTitle;
    private TMP_InputField nameInput;
    private Action<string> onNameConfirmed;

    private int pendingDeleteSlot = -1;
    private float pendingDeleteUntil = 0f;

    public static void Open()
    {
        if (null == instance)
        {
            GameObject obj = new GameObject("SaveSlotMenu");
            instance = obj.AddComponent<SaveSlotMenu>();
            instance.Build();
        }

        instance.menuRoot.SetActive(true);
        instance.pendingDeleteSlot = -1;
        instance.Refresh();
        instance.PlayOpenAnimation();
    }

    // 서서히 밝아지며 창이 살짝 커지듯 열림
    private void PlayOpenAnimation()
    {
        if (null != openCoroutine)
            StopCoroutine(openCoroutine);
        openCoroutine = StartCoroutine(OpenRoutine());
    }

    private System.Collections.IEnumerator OpenRoutine()
    {
        float time = 0f;
        while (time < openTime)
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / openTime);
            float ease = 1f - Mathf.Pow(1f - k, 3f);

            canvasGroup.alpha = k;
            panelRect.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, ease);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        panelRect.localScale = Vector3.one;
        openCoroutine = null;
    }

    private void Close()
    {
        CloseNameDialog();
        menuRoot.SetActive(false);
        OnClosed?.Invoke();
    }

    private void Build()
    {
        menuRoot = RuntimeUI.CreateCanvas("SaveSlotCanvas", 800);
        menuRoot.transform.SetParent(transform, false);
        canvasGroup = menuRoot.AddComponent<CanvasGroup>();

        // 뒤쪽 시작 화면 어둡게 + 클릭 막기
        RuntimeUI.CreateFullImage("Dim", menuRoot.transform, UITheme.Dim, true);

        // 창: 금색 둥근 테두리 + 어두운 바탕
        RuntimeUI.RoundedBox panel = RuntimeUI.CreateRoundedBox("Panel", menuRoot.transform, Vector2.zero, panelSize, UITheme.GoldSoft, UITheme.PopupFill);
        panel.border.raycastTarget = true; // 창 바깥 어두운 배경과 구분 (클릭 막기)
        panelRect = panel.rect;

        // 제목 + 구분선
        RectTransform titleArea = RuntimeUI.CreateRect("Title", panel.rect, new Vector2(40f, -26f), new Vector2(500f, 56f));
        RuntimeUI.SetTopLeft(titleArea);
        TextMeshProUGUI title = RuntimeUI.CreateText("Text", titleArea, "슬롯 선택", 40f, TextAlignmentOptions.Left);
        RuntimeUI.SetOffsets(title.rectTransform, 0f, 0f);
        title.fontStyle = FontStyles.Bold;
        title.color = UITheme.Gold;

        RectTransform divider = RuntimeUI.CreateRect("Divider", panel.rect, new Vector2(40f, -92f), new Vector2(panelSize.x - 80f, 2f));
        RuntimeUI.SetTopLeft(divider);
        Image dividerImage = divider.gameObject.AddComponent<Image>();
        dividerImage.color = UITheme.GoldLine;
        dividerImage.raycastTarget = false;

        for (int i = 0; i < SaveSystem.SlotCount; ++i)
            slots[i] = BuildSlotCard(panel.rect, i);

        // 닫기 버튼 (아래 가운데)
        RuntimeUI.RoundedBox closeBox = RuntimeUI.CreateRoundedBox("Close", panel.rect, new Vector2(0f, 56f), new Vector2(200f, 56f), UITheme.GoldSoft, UITheme.ButtonFill);
        closeBox.rect.anchorMin = new Vector2(0.5f, 0f);
        closeBox.rect.anchorMax = new Vector2(0.5f, 0f);
        RuntimeUI.CreateRoundedButton(closeBox, 1.05f, Close);
        TextMeshProUGUI closeText = RuntimeUI.CreateText("Text", closeBox.rect, "닫기", 26f, TextAlignmentOptions.Center);
        closeText.fontStyle = FontStyles.Bold;

        BuildNameDialog();
    }

    // 슬롯 이름 입력창: 제목 + 입력칸 + 확인/취소 (뒤쪽 슬롯 카드 클릭은 막음)
    private void BuildNameDialog()
    {
        nameDialog = RuntimeUI.CreateRect("NameDialog", menuRoot.transform, Vector2.zero, Vector2.zero).gameObject;
        RectTransform dialogRect = (RectTransform)nameDialog.transform;
        dialogRect.anchorMin = Vector2.zero;
        dialogRect.anchorMax = Vector2.one;
        dialogRect.offsetMin = Vector2.zero;
        dialogRect.offsetMax = Vector2.zero;

        RuntimeUI.CreateFullImage("Dim", dialogRect, new Color(0f, 0f, 0f, 0.55f), true);

        RuntimeUI.RoundedBox panel = RuntimeUI.CreateRoundedBox("Panel", dialogRect, Vector2.zero, new Vector2(660f, 320f), UITheme.GoldBorder, UITheme.PopupFill);
        panel.border.raycastTarget = true;

        RectTransform titleArea = RuntimeUI.CreateRect("Title", panel.rect, new Vector2(0f, 105f), new Vector2(580f, 56f));
        nameDialogTitle = RuntimeUI.CreateText("Text", titleArea, string.Empty, 34f, TextAlignmentOptions.Center);
        RuntimeUI.SetOffsets(nameDialogTitle.rectTransform, 0f, 0f);
        nameDialogTitle.fontStyle = FontStyles.Bold;
        nameDialogTitle.color = UITheme.Gold;

        // 입력칸
        RuntimeUI.RoundedBox inputBox = RuntimeUI.CreateRoundedBox("InputBox", panel.rect, new Vector2(0f, 15f), new Vector2(540f, 72f), UITheme.GoldSoft, UITheme.KeycapFill, 2f, 1.4f);
        nameInput = CreateNameInputField(inputBox.rect);

        // 확인 / 취소
        CreateDialogButton(panel.rect, "Confirm", "확인", new Vector2(-120f, -95f), UITheme.ButtonOpenFill, ConfirmName);
        CreateDialogButton(panel.rect, "Cancel", "취소", new Vector2(120f, -95f), UITheme.ButtonFill, CloseNameDialog);

        nameDialog.SetActive(false);
    }

    // 한글 입력이 되는 한 줄 입력칸 (최대 12자, Enter로 확인)
    private TMP_InputField CreateNameInputField(RectTransform parent)
    {
        RectTransform inputRect = RuntimeUI.CreateRect("Input", parent, Vector2.zero, Vector2.zero);
        inputRect.anchorMin = Vector2.zero;
        inputRect.anchorMax = Vector2.one;
        inputRect.offsetMin = Vector2.zero;
        inputRect.offsetMax = Vector2.zero;

        // 입력칸 구성 요소를 다 연결한 뒤에 켜지도록 잠시 꺼둠
        inputRect.gameObject.SetActive(false);

        Image clickArea = inputRect.gameObject.AddComponent<Image>();
        clickArea.color = Color.clear;

        RectTransform textArea = RuntimeUI.CreateRect("Text Area", inputRect, Vector2.zero, Vector2.zero);
        textArea.anchorMin = Vector2.zero;
        textArea.anchorMax = Vector2.one;
        textArea.offsetMin = new Vector2(20f, 6f);
        textArea.offsetMax = new Vector2(-20f, -6f);
        textArea.gameObject.AddComponent<RectMask2D>();

        TextMeshProUGUI placeholder = RuntimeUI.CreateText("Placeholder", textArea, "슬롯 이름 입력", 30f, TextAlignmentOptions.MidlineLeft);
        RuntimeUI.SetOffsets(placeholder.rectTransform, 0f, 0f);
        placeholder.enableAutoSizing = false;
        placeholder.color = UITheme.MutedText;

        TextMeshProUGUI text = RuntimeUI.CreateText("Text", textArea, string.Empty, 30f, TextAlignmentOptions.MidlineLeft);
        RuntimeUI.SetOffsets(text.rectTransform, 0f, 0f);
        text.enableAutoSizing = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;

        TMP_InputField input = inputRect.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = clickArea;
        input.textViewport = textArea;
        input.textComponent = text;
        input.placeholder = placeholder;
        if (null != text.font)
            input.fontAsset = text.font;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.characterLimit = SaveSystem.MaxSlotNameLength;
        input.onFocusSelectAll = true;
        input.customCaretColor = true;
        input.caretColor = UITheme.Gold;
        input.selectionColor = new Color(UITheme.Gold.r, UITheme.Gold.g, UITheme.Gold.b, 0.35f);
        input.onSubmit.AddListener(_ => ConfirmName());

        inputRect.gameObject.SetActive(true);
        return input;
    }

    private void CreateDialogButton(Transform parent, string name, string label, Vector2 position, Color fill, UnityEngine.Events.UnityAction onClick)
    {
        RuntimeUI.RoundedBox box = RuntimeUI.CreateRoundedBox(name, parent, position, new Vector2(200f, 64f), UITheme.GoldBorder, fill);
        RuntimeUI.CreateRoundedButton(box, 1.05f, onClick);
        TextMeshProUGUI text = RuntimeUI.CreateText("Text", box.rect, label, 28f, TextAlignmentOptions.Center);
        text.fontStyle = FontStyles.Bold;
    }

    private void OpenNameDialog(string title, string currentName, Action<string> onConfirmed)
    {
        nameDialogTitle.text = title;
        onNameConfirmed = onConfirmed;
        nameDialog.SetActive(true);

        nameInput.text = currentName;
        nameInput.Select();
        nameInput.ActivateInputField();
    }

    private void ConfirmName()
    {
        if (null == nameDialog || !nameDialog.activeSelf)
            return;

        Action<string> callback = onNameConfirmed;
        string value = nameInput.text;
        CloseNameDialog();
        callback?.Invoke(value);
    }

    private void CloseNameDialog()
    {
        onNameConfirmed = null;
        if (null != nameDialog)
            nameDialog.SetActive(false);
    }

    private SlotCard BuildSlotCard(RectTransform panel, int slot)
    {
        SlotCard ui = new SlotCard();

        // 카드 (가운데 기준으로 커지도록 피벗은 가운데, 위치는 창의 왼쪽 위 기준)
        Vector2 position = new Vector2(40f + cardSize.x * 0.5f, -cardTop - cardSize.y * 0.5f - slot * cardSpacing);
        ui.card = RuntimeUI.CreateRoundedBox($"Slot{slot + 1}", panel, position, cardSize, UITheme.MutedBorder, UITheme.CardFill);
        ui.card.rect.anchorMin = new Vector2(0f, 1f);
        ui.card.rect.anchorMax = new Vector2(0f, 1f);
        RuntimeUI.CreateRoundedButton(ui.card, 1.02f, () => OnSlotClicked(slot));

        // 왼쪽 번호 동그라미
        RectTransform badgeRect = RuntimeUI.CreateRect("Badge", ui.card.rect, new Vector2(24f, 0f), new Vector2(60f, 60f));
        badgeRect.anchorMin = new Vector2(0f, 0.5f);
        badgeRect.anchorMax = new Vector2(0f, 0.5f);
        badgeRect.pivot = new Vector2(0f, 0.5f);
        ui.badge = badgeRect.gameObject.AddComponent<Image>();
        ui.badge.sprite = RuntimeUI.GetCircleSprite();
        ui.badge.raycastTarget = false;

        ui.number = RuntimeUI.CreateText("Number", badgeRect, (slot + 1).ToString(), 30f, TextAlignmentOptions.Center);
        RuntimeUI.SetOffsets(ui.number.rectTransform, 0f, 0f);
        ui.number.fontStyle = FontStyles.Bold;

        // 가운데 정보 (두 줄)
        RectTransform infoRect = RuntimeUI.CreateRect("Info", ui.card.rect, Vector2.zero, Vector2.zero);
        infoRect.anchorMin = Vector2.zero;
        infoRect.anchorMax = Vector2.one;
        infoRect.offsetMin = new Vector2(104f, 8f);
        infoRect.offsetMax = new Vector2(-282f, -8f); // 오른쪽 "이름"/"삭제" 버튼 자리 비움
        ui.info = RuntimeUI.CreateText("Text", infoRect, string.Empty, 30f, TextAlignmentOptions.MidlineLeft);
        RuntimeUI.SetOffsets(ui.info.rectTransform, 0f, 0f);
        ui.info.lineSpacing = -10f;

        // 오른쪽 삭제 버튼
        ui.deleteBox = RuntimeUI.CreateRoundedBox("Delete", ui.card.rect, new Vector2(-24f - 55f, 0f), new Vector2(110f, 58f), new Color(1f, 1f, 1f, 0.15f), UITheme.DangerFill, 2f, 1.4f);
        ui.deleteBox.rect.anchorMin = new Vector2(1f, 0.5f);
        ui.deleteBox.rect.anchorMax = new Vector2(1f, 0.5f);
        RuntimeUI.CreateRoundedButton(ui.deleteBox, 1.06f, () => OnDeleteClicked(slot));
        ui.deleteText = RuntimeUI.CreateText("Text", ui.deleteBox.rect, "삭제", 24f, TextAlignmentOptions.Center);
        RuntimeUI.SetOffsets(ui.deleteText.rectTransform, 4f, 2f);
        ui.deleteText.fontStyle = FontStyles.Bold;

        // 삭제 버튼 왼쪽 "이름" 버튼 (슬롯 이름 수정)
        ui.renameBox = RuntimeUI.CreateRoundedBox("Rename", ui.card.rect, new Vector2(-24f - 110f - 12f - 55f, 0f), new Vector2(110f, 58f), UITheme.GoldSoft, UITheme.ButtonFill, 2f, 1.4f);
        ui.renameBox.rect.anchorMin = new Vector2(1f, 0.5f);
        ui.renameBox.rect.anchorMax = new Vector2(1f, 0.5f);
        RuntimeUI.CreateRoundedButton(ui.renameBox, 1.06f, () => OnRenameClicked(slot));
        TextMeshProUGUI renameText = RuntimeUI.CreateText("Text", ui.renameBox.rect, "이름", 24f, TextAlignmentOptions.Center);
        RuntimeUI.SetOffsets(renameText.rectTransform, 4f, 2f);
        renameText.fontStyle = FontStyles.Bold;

        return ui;
    }

    private void Refresh()
    {
        string gold = ColorUtility.ToHtmlStringRGB(UITheme.Gold);
        string muted = ColorUtility.ToHtmlStringRGB(UITheme.MutedText);

        for (int i = 0; i < SaveSystem.SlotCount; ++i)
        {
            SaveData data = SaveSystem.Load(i);
            SlotCard ui = slots[i];
            bool hasData = null != data;

            // 저장된 슬롯은 금색, 빈 슬롯은 회색
            ui.card.border.color = hasData ? UITheme.GoldBorder : UITheme.MutedBorder;
            ui.badge.color = hasData ? UITheme.Gold : UITheme.KeycapFill;
            ui.number.color = hasData ? UITheme.DarkText : UITheme.MutedText;

            if (hasData)
            {
                // 슬롯 이름 (굵게) + 스테이지/골드, 아래 줄에 저장 시각
                string slotName = EscapeRichText(SaveSystem.GetSlotName(i, data));
                ui.info.text = $"<b>{slotName}</b>   <size=80%>STAGE {data.stage}  <color=#{gold}>{data.gold:N0} G</color></size>\n<size=70%><color=#{muted}>{data.savedAt} 저장 · 이어하기</color></size>";

                bool confirming = pendingDeleteSlot == i;
                ui.renameBox.rect.gameObject.SetActive(true);
                ui.deleteBox.rect.gameObject.SetActive(true);
                ui.deleteText.text = confirming ? "확인" : "삭제";
                ui.deleteBox.fill.color = confirming ? UITheme.DangerConfirmFill : UITheme.DangerFill;
            }
            else
            {
                ui.info.text = $"<color=#{muted}>비어 있음</color>\n<size=70%><color=#{gold}>새 게임 시작</color></size>";
                ui.renameBox.rect.gameObject.SetActive(false);
                ui.deleteBox.rect.gameObject.SetActive(false);
            }
        }
    }

    // 슬롯 이름에 "<b>" 같은 글자를 넣어도 서식으로 해석되지 않고 그대로 보이도록
    // ("<" 뒤에 보이지 않는 문자를 끼워 서식 태그로 인식되지 않게 함)
    private static string EscapeRichText(string text)
    {
        return string.IsNullOrEmpty(text) ? text : text.Replace("<", "<​");
    }

    private void Update()
    {
        // 이름 입력창은 ESC로 취소
        if (null != nameDialog && nameDialog.activeSelf && null != Keyboard.current && Keyboard.current.escapeKey.wasPressedThisFrame)
            CloseNameDialog();

        // 삭제 확인 대기 시간이 지나면 원래대로
        if (0 <= pendingDeleteSlot && Time.unscaledTime > pendingDeleteUntil)
        {
            pendingDeleteSlot = -1;
            Refresh();
        }
    }

    private void OnSlotClicked(int slot)
    {
        if (SaveSystem.Exists(slot))
        {
            if (!SaveSystem.ContinueGame(slot))
            {
                GamePopup.Show("세이브 파일을 불러오지 못했습니다.");
                Refresh();
            }
        }
        else
        {
            // 빈 슬롯: 이름을 정하고 새 게임 시작 (비워 두면 "슬롯 N")
            OpenNameDialog("새 게임 슬롯 이름", SaveSystem.GetDefaultSlotName(slot), name => SaveSystem.StartNewGame(slot, name));
        }
    }

    // 저장된 슬롯 이름 수정 (진행 상황과 저장 시각은 그대로)
    private void OnRenameClicked(int slot)
    {
        SaveData data = SaveSystem.Load(slot);
        if (null == data)
            return;

        pendingDeleteSlot = -1;
        OpenNameDialog("슬롯 이름 수정", SaveSystem.GetSlotName(slot, data), name =>
        {
            if (SaveSystem.Rename(slot, name))
                GamePopup.Show($"'{SaveSystem.GetSlotName(slot, SaveSystem.Load(slot))}'(으)로 이름을 바꿨습니다.");
            Refresh();
        });
    }

    // 실수로 지우지 않도록 3초 안에 한 번 더 눌러야 삭제
    private void OnDeleteClicked(int slot)
    {
        if (pendingDeleteSlot == slot)
        {
            string deletedName = SaveSystem.GetSlotName(slot, SaveSystem.Load(slot));
            SaveSystem.Delete(slot);
            pendingDeleteSlot = -1;
            GamePopup.Show($"'{deletedName}'을(를) 삭제했습니다.");
        }
        else
        {
            pendingDeleteSlot = slot;
            pendingDeleteUntil = Time.unscaledTime + deleteConfirmTime;
        }

        Refresh();
    }
}

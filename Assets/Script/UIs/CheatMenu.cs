using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 치트 상태 (무적 / 쿨타임 없음) - HealthSystem, PlayerSkills에서 확인
public static class CheatState
{
    public static bool GodMode = false;
    public static bool NoCooldown = false;
}

// 발표/시연용 치트 메뉴: F9로 화면 오른쪽 패널을 열고 닫음 (게임은 멈추지 않음)
// 플레이어에 붙어서 씬이 바뀌어도 유지됨
public class CheatMenu : MonoBehaviour
{
    private const Key toggleKey = Key.F9;

    private static readonly Vector2 buttonSize = new Vector2(196f, 52f);
    private const float buttonGap = 10f;
    private const float panelPadding = 20f;
    private const float titleHeight = 64f;

    private static readonly float[] gameSpeeds = { 1f, 2f, 0.5f };

    private class CheatButton
    {
        public string label;
        public System.Func<bool> isOn;          // 켜짐/꺼짐 버튼이면 현재 상태 (아니면 null)
        public System.Func<string> dynamicLabel; // 상태에 따라 바뀌는 글자 (아니면 null)
        public UnityEngine.Events.UnityAction onClick;
        public RuntimeUI.RoundedBox box;
        public TextMeshProUGUI text;
    }

    private readonly List<CheatButton> buttons = new List<CheatButton>();
    private GameObject canvasRoot;
    private GameObject panel;
    private int speedIndex = 0;

    private Player player;
    private PlayerStatHandler statHandler;
    private PlayerSkills skills;

    private void Awake()
    {
        player = GetComponent<Player>();
        statHandler = GetComponent<PlayerStatHandler>();
        skills = GetComponent<PlayerSkills>();
    }

    private void Update()
    {
        if (null != Keyboard.current && Keyboard.current[toggleKey].wasPressedThisFrame)
            Toggle();

        if (null != panel && panel.activeSelf)
            RefreshButtons();
    }

    private void Toggle()
    {
        if (null == canvasRoot)
            Build();

        panel.SetActive(!panel.activeSelf);
        RefreshButtons();
    }

    #region 치트 목록
    private void DefineButtons()
    {
        buttons.Clear();

        // 자원 / 플레이어
        Add("골드 +1000", AddGold);
        Add("체력·스태미나 회복", HealFull);
        AddToggle("무적", () => CheatState.GodMode, () =>
        {
            CheatState.GodMode = !CheatState.GodMode;
            Notify(CheatState.GodMode ? "무적 ON" : "무적 OFF");
        });
        AddToggle("쿨타임 없음", () => CheatState.NoCooldown, () =>
        {
            CheatState.NoCooldown = !CheatState.NoCooldown;
            Notify(CheatState.NoCooldown ? "스킬 쿨타임 없음 ON" : "스킬 쿨타임 없음 OFF");
        });
        Add("모든 스탯 +1", UpgradeAllStats);
        Add("모든 스킬 MAX", MaxAllSkills);

        // 보스
        Add("보스 체력 10%", () => DamageBoss(0.1f));
        Add("보스 즉시 처치", () => DamageBoss(0f));

        // 진행
        Add("스테이지 +1", () => ChangeStage(1));
        Add("스테이지 -1", () => ChangeStage(-1));
        Add("보스 스테이지로", GoToBossStage);
        Add("마을로", GoToVillage);

        // 기타
        AddDynamic(() => $"게임 속도 x{gameSpeeds[speedIndex]:0.#}", CycleSpeed);
    }

    private void Add(string label, UnityEngine.Events.UnityAction onClick)
    {
        buttons.Add(new CheatButton { label = label, onClick = onClick });
    }

    private void AddToggle(string label, System.Func<bool> isOn, UnityEngine.Events.UnityAction onClick)
    {
        buttons.Add(new CheatButton { label = label, isOn = isOn, onClick = onClick });
    }

    private void AddDynamic(System.Func<string> dynamicLabel, UnityEngine.Events.UnityAction onClick)
    {
        buttons.Add(new CheatButton { dynamicLabel = dynamicLabel, onClick = onClick });
    }
    #endregion

    #region 치트 동작
    private static void Notify(string message)
    {
        GamePopup.Show($"[치트] {message}");
    }

    private void AddGold()
    {
        GameManager.Instance.GOLD += 1000;
        Notify($"골드 +1000 (현재 {GameManager.Instance.GOLD:N0} G)");
    }

    private void HealFull()
    {
        if (null != player.healthSystem && !player.healthSystem.IsDead)
            player.healthSystem.ChangeHealth(player.healthSystem.MaxHealth);
        if (null != player.controller)
            player.controller.RestoreStamina();
        Notify("체력·스태미나 회복");
    }

    private void UpgradeAllStats()
    {
        if (null == statHandler || null == statHandler.statDict)
            return;

        for (int i = 0; i < (int)UpgradeStatType.COUNTEND; ++i)
        {
            UpgradeStatType type = (UpgradeStatType)i;
            statHandler.RestoreUpgradeLevel(type, statHandler.statDict[type] + 1);
        }
        Notify("모든 스탯 +1");
    }

    private void MaxAllSkills()
    {
        if (null == skills)
            return;

        for (int i = 0; i < (int)SkillType.COUNTEND; ++i)
            skills.SetLevel((SkillType)i, PlayerSkills.MaxLevel);
        Notify("모든 스킬 MAX (K 차지샷 / L 산탄 / 회피 반격)");
    }

    // 살아 있는 보스의 체력을 remainRatio(0 = 처치)만큼 남기고 깎음 (방어력/무적 시간 무시)
    private void DamageBoss(float remainRatio)
    {
        bool found = false;
        foreach (Enemy enemy in FindObjectsByType<Enemy>())
        {
            HealthSystem health = enemy.healthSystem;
            if (null == health || health.IsDead || !enemy.gameObject.activeInHierarchy)
                continue;

            float targetHealth = health.MaxHealth * remainRatio;
            float damage = Mathf.Max(0.01f, health.CurrentHealth - targetHealth);
            health.ChangeHealth(-damage, true, true);
            found = true;
        }

        if (!found)
            Notify("살아 있는 보스가 없습니다 (보스 스테이지에서 사용)");
        else
            Notify((0f >= remainRatio) ? "보스 처치" : "보스 체력 10%");
    }

    private void ChangeStage(int amount)
    {
        GameManager.Instance.STAGE = Mathf.Max(0, GameManager.Instance.STAGE + amount);
        Notify($"스테이지 {GameManager.Instance.STAGE} (다음 보스 Lv.{GameManager.Instance.STAGE + 1})");
    }

    // 포탈과 같은 방식으로 이동 (보스 스테이지는 들어갈 때 스테이지 번호가 1 오름)
    private void GoToBossStage()
    {
        ++GameManager.Instance.STAGE;
        MovePlayerAndLoad("MainScene");
    }

    private void GoToVillage()
    {
        MovePlayerAndLoad("VillageScene");
    }

    private void MovePlayerAndLoad(string sceneName)
    {
        Time.timeScale = gameSpeeds[speedIndex];
        player.transform.position = new Vector2(-2.4f, -3.3f);
        SceneManager.LoadScene(sceneName);
    }

    private void CycleSpeed()
    {
        speedIndex = (speedIndex + 1) % gameSpeeds.Length;
        Time.timeScale = gameSpeeds[speedIndex];
        Notify($"게임 속도 x{gameSpeeds[speedIndex]:0.#}");
    }
    #endregion

    #region UI
    private void Build()
    {
        DefineButtons();

        // ESC 메뉴(950)보다 아래 → 일시정지 창이 열리면 그 아래에 가려짐
        canvasRoot = RuntimeUI.CreateCanvas("CheatMenu", 940);
        DontDestroyOnLoad(canvasRoot);

        int rows = Mathf.CeilToInt(buttons.Count / 2f);
        Vector2 panelSize = new Vector2(
            panelPadding * 2f + buttonSize.x * 2f + buttonGap,
            titleHeight + panelPadding + rows * (buttonSize.y + buttonGap));

        // 화면 오른쪽 가운데
        RuntimeUI.RoundedBox box = RuntimeUI.CreateRoundedBox("Panel", canvasRoot.transform, Vector2.zero, panelSize, UITheme.GoldBorder, UITheme.PopupFill);
        box.rect.anchorMin = new Vector2(1f, 0.5f);
        box.rect.anchorMax = new Vector2(1f, 0.5f);
        box.rect.pivot = new Vector2(1f, 0.5f);
        box.rect.anchoredPosition = new Vector2(-20f, 0f);
        panel = box.rect.gameObject;

        RectTransform titleArea = RuntimeUI.CreateRect("Title", box.rect, new Vector2(panelPadding, -14f), new Vector2(panelSize.x - panelPadding * 2f, 44f));
        RuntimeUI.SetTopLeft(titleArea);
        TextMeshProUGUI title = RuntimeUI.CreateText("Text", titleArea, "치트 메뉴  <size=65%><color=#9EA3B3>F9로 닫기</color></size>", 30f, TextAlignmentOptions.Left);
        RuntimeUI.SetOffsets(title.rectTransform, 0f, 0f);
        title.fontStyle = FontStyles.Bold;
        title.color = UITheme.Gold;

        for (int i = 0; i < buttons.Count; ++i)
        {
            CheatButton cheat = buttons[i];
            int column = i % 2;
            int row = i / 2;

            Vector2 position = new Vector2(
                panelPadding + column * (buttonSize.x + buttonGap) + buttonSize.x * 0.5f,
                -titleHeight - row * (buttonSize.y + buttonGap) - buttonSize.y * 0.5f);

            cheat.box = RuntimeUI.CreateRoundedBox($"Cheat{i}", box.rect, position, buttonSize, UITheme.GoldSoft, UITheme.ButtonFill, 2f, 1.4f);
            cheat.box.rect.anchorMin = new Vector2(0f, 1f);
            cheat.box.rect.anchorMax = new Vector2(0f, 1f);
            RuntimeUI.CreateRoundedButton(cheat.box, 1.04f, cheat.onClick);

            cheat.text = RuntimeUI.CreateText("Text", cheat.box.rect, cheat.label ?? string.Empty, 22f, TextAlignmentOptions.Center);
            RuntimeUI.SetOffsets(cheat.text.rectTransform, 8f, 2f);
            cheat.text.fontStyle = FontStyles.Bold;
        }

        panel.SetActive(false);
    }

    // 켜짐/꺼짐 버튼은 켜져 있으면 주황색 + "ON"
    private void RefreshButtons()
    {
        foreach (CheatButton cheat in buttons)
        {
            if (null == cheat.box)
                continue;

            if (null != cheat.dynamicLabel)
                cheat.text.text = cheat.dynamicLabel();

            if (null != cheat.isOn)
            {
                bool on = cheat.isOn();
                cheat.box.fill.color = on ? UITheme.ButtonOpenFill : UITheme.ButtonFill;
                cheat.text.text = $"{cheat.label} {(on ? "ON" : "OFF")}";
            }
        }
    }
    #endregion

    private void OnDestroy()
    {
        // 타이틀로 돌아가며 플레이어가 사라질 때 함께 정리 (다른 슬롯에 치트가 켜진 채로 남지 않도록)
        if (null != canvasRoot)
            Destroy(canvasRoot);

        CheatState.GodMode = false;
        CheatState.NoCooldown = false;
    }
}

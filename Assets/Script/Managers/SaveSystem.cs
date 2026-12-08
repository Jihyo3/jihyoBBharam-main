using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// 슬롯 하나에 저장되는 진행 상황
[Serializable]
public class SaveData
{
    public string slotName;    // 플레이어가 정한 슬롯 이름 (비어 있으면 "슬롯 N")
    public int gold;
    public int stage;
    public int[] statLevels;   // UpgradeStatType 순서 (1 = 강화 0회)
    public int[] skillLevels;  // SkillType 순서 (0 = 미보유)
    public string savedAt;
    public bool tutorialDone;                          // 로비 미션 튜토리얼 완료 여부
    public List<string> seenTips = new List<string>(); // 이미 본 상황별 도움말
}

// 세이브 슬롯 3개 관리: 새 게임 / 이어하기 / 자동 저장 / 삭제 / 타이틀로
// 파일 위치: Application.persistentDataPath/save_1.json ~ save_3.json
public static class SaveSystem
{
    public const int SlotCount = 3;

    private const string newGameScene = "RobbyScene";
    private const string continueScene = "VillageScene";
    private const string titleScene = "IntroScene";
    private const string bossScene = "MainScene";

    // 지금 플레이 중인 슬롯 (-1 = 없음: 시작 화면을 거치지 않고 씬을 바로 실행한 경우 등)
    public static int CurrentSlot { get; private set; } = -1;

    // 이어하기로 불러온 뒤 플레이어가 생성되면 적용할 데이터
    public static SaveData PendingData { get; private set; }

    // 지금 플레이 중인 슬롯 이름 (자동 저장할 때 유지)
    private static string currentSlotName;

    // 튜토리얼 / 상황별 도움말 진행 상황 (슬롯 없이 씬을 바로 실행하면 튜토리얼과 도움말은 나오지 않음)
    public static bool TutorialDone { get; private set; } = true;
    private static readonly HashSet<string> seenTips = new HashSet<string>();

    public static void MarkTutorialDone()
    {
        TutorialDone = true;
    }

    // 처음 보는 도움말이면 true (본 것으로 기록), 이미 봤거나 슬롯이 없으면 false
    public static bool TryMarkTipSeen(string tipId)
    {
        if (0 > CurrentSlot)
            return false;

        return seenTips.Add(tipId);
    }

    public const int MaxSlotNameLength = 12;

    public static string GetDefaultSlotName(int slot) => $"슬롯 {slot + 1}";

    // 비어 있거나 공백뿐이면 기본 이름, 너무 길면 자름
    public static string CleanSlotName(int slot, string slotName)
    {
        string trimmed = (null != slotName) ? slotName.Trim() : string.Empty;
        if (string.IsNullOrEmpty(trimmed))
            return GetDefaultSlotName(slot);

        return (MaxSlotNameLength < trimmed.Length) ? trimmed.Substring(0, MaxSlotNameLength) : trimmed;
    }

    public static string GetSlotName(int slot, SaveData data) => CleanSlotName(slot, (null != data) ? data.slotName : null);

    private static string GetPath(int slot) => Path.Combine(Application.persistentDataPath, $"save_{slot + 1}.json");

    public static bool Exists(int slot) => File.Exists(GetPath(slot));

    public static SaveData Load(int slot)
    {
        if (!Exists(slot))
            return null;

        try
        {
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(GetPath(slot)));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveSystem] 슬롯 {slot + 1} 불러오기 실패: {e.Message}");
            return null;
        }
    }

    public static void Delete(int slot)
    {
        if (Exists(slot))
            File.Delete(GetPath(slot));
    }

    // 이름만 바꿈 (진행 상황과 저장 시각은 그대로)
    public static bool Rename(int slot, string slotName)
    {
        SaveData data = Load(slot);
        if (null == data)
            return false;

        data.slotName = CleanSlotName(slot, slotName);
        Write(slot, data, false);
        return true;
    }

    private static void Write(int slot, SaveData data, bool updateTime = true)
    {
        try
        {
            if (updateTime || string.IsNullOrEmpty(data.savedAt))
                data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            File.WriteAllText(GetPath(slot), JsonUtility.ToJson(data, true));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveSystem] 슬롯 {slot + 1} 저장 실패: {e.Message}");
        }
    }

    #region 시작 화면
    public static void StartNewGame(int slot, string slotName = null)
    {
        CurrentSlot = slot;
        currentSlotName = CleanSlotName(slot, slotName);
        PendingData = null;
        GameManager.Instance.ResetProgress();

        // 새 게임은 로비에서 튜토리얼부터
        TutorialDone = false;
        seenTips.Clear();

        // 시작하자마자 슬롯을 만들어 둠 (강화 0회, 스킬 없음)
        SaveData data = new SaveData
        {
            slotName = currentSlotName,
            gold = GameManager.Instance.GOLD,
            stage = GameManager.Instance.STAGE,
            statLevels = new int[(int)UpgradeStatType.COUNTEND],
            skillLevels = new int[(int)SkillType.COUNTEND]
        };
        for (int i = 0; i < data.statLevels.Length; ++i)
            data.statLevels[i] = 1;

        Write(slot, data);
        SceneManager.LoadScene(newGameScene);
    }

    public static bool ContinueGame(int slot)
    {
        SaveData data = Load(slot);
        if (null == data)
            return false;

        CurrentSlot = slot;
        currentSlotName = GetSlotName(slot, data);
        GameManager.Instance.ResetProgress();

        // 튜토리얼 완료 여부 (튜토리얼 기능 이전 세이브는 기록이 없으므로,
        // 보스 스테이지에 한 번이라도 들어갔으면(스테이지 1 이상) 끝낸 것으로 봄)
        TutorialDone = data.tutorialDone || 0 < data.stage;
        seenTips.Clear();
        if (null != data.seenTips)
            seenTips.UnionWith(data.seenTips);
        GameManager.Instance.GOLD = data.gold;
        GameManager.Instance.STAGE = data.stage;

        // 스탯/스킬은 플레이어가 생성된 뒤 적용 (Player.Start → ApplyPendingData)
        // 로비 튜토리얼을 끝내기 전에 껐던 슬롯은 로비에서 이어서 (튜토리얼을 다시 볼 수 있도록)
        PendingData = data;
        SceneManager.LoadScene(TutorialDone ? continueScene : newGameScene);
        return true;
    }
    #endregion

    // 이어하기: 새로 생성된 플레이어에 저장된 강화/스킬 레벨 적용
    public static void ApplyPendingData(Player player)
    {
        if (null == PendingData || null == player)
            return;

        SaveData data = PendingData;
        PendingData = null;

        PlayerStatHandler statHandler = player.GetComponent<PlayerStatHandler>();
        if (null != statHandler && null != data.statLevels)
        {
            for (int i = 0; i < data.statLevels.Length && i < (int)UpgradeStatType.COUNTEND; ++i)
                statHandler.RestoreUpgradeLevel((UpgradeStatType)i, data.statLevels[i]);
        }

        PlayerSkills skills = player.GetComponent<PlayerSkills>();
        if (null != skills && null != data.skillLevels)
        {
            for (int i = 0; i < data.skillLevels.Length && i < (int)SkillType.COUNTEND; ++i)
                skills.SetLevel((SkillType)i, data.skillLevels[i]);
        }

        // 불러오면 체력/스태미나는 가득 찬 상태로 시작
        if (null != player.healthSystem)
            player.healthSystem.Revive();
        if (null != player.controller)
            player.controller.RestoreStamina();
    }

    // 마을 도착, 상점/여관 이용 직후 호출
    public static void AutoSave()
    {
        if (0 > CurrentSlot || null != PendingData)
            return;

        // 보스 스테이지에서는 저장하지 않음
        // (스테이지 번호가 입장할 때 이미 올라가 있어서, 저장하면 다음에 스테이지 하나를 건너뛰게 됨)
        if (bossScene == SceneManager.GetActiveScene().name)
            return;

        Player player = GameManager.Instance.Player;
        if (null == player)
            return;

        PlayerStatHandler statHandler = player.GetComponent<PlayerStatHandler>();
        PlayerSkills skills = player.GetComponent<PlayerSkills>();

        SaveData data = new SaveData
        {
            slotName = CleanSlotName(CurrentSlot, currentSlotName),
            gold = GameManager.Instance.GOLD,
            stage = GameManager.Instance.STAGE,
            statLevels = new int[(int)UpgradeStatType.COUNTEND],
            skillLevels = new int[(int)SkillType.COUNTEND],
            tutorialDone = TutorialDone,
            seenTips = new List<string>(seenTips)
        };

        for (int i = 0; i < data.statLevels.Length; ++i)
            data.statLevels[i] = (null != statHandler && null != statHandler.statDict) ? statHandler.statDict[(UpgradeStatType)i] : 1;

        for (int i = 0; i < data.skillLevels.Length; ++i)
            data.skillLevels[i] = (null != skills) ? skills.GetLevel((SkillType)i) : 0;

        Write(CurrentSlot, data);
    }

    // 게임 종료: 저장 후 종료 (에디터에서는 플레이 중지)
    public static void QuitGame()
    {
        AutoSave();
        Time.timeScale = 1f;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ESC 메뉴 → 타이틀로: 저장 후 플레이어 정리하고 시작 화면으로
    public static void ReturnToTitle()
    {
        AutoSave();

        Time.timeScale = 1f;

        Player player = GameManager.Instance.Player;
        if (null != player)
            UnityEngine.Object.Destroy(player.gameObject);
        GameManager.Instance.Player = null;

        CurrentSlot = -1;
        currentSlotName = null;
        PendingData = null;
        TutorialDone = true;
        seenTips.Clear();

        SceneManager.LoadScene(titleScene);
    }
}

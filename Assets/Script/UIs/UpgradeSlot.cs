using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeSlot : MonoBehaviour
{
    [SerializeField]
    private Image icon;
    [SerializeField]
    private TextMeshProUGUI statName;
    [SerializeField]
    private TextMeshProUGUI currentLv;
    [SerializeField]
    private TextMeshProUGUI NextLv;
    [SerializeField]
    private TextMeshProUGUI requireGoldTxt;
    [SerializeField]
    private Button upgrade;

    // 비용은 슬롯에 저장하지 않고 플레이어의 현재 레벨로 계산
    // (슬롯은 마을에 들어올 때마다 새로 생성되므로 저장하면 100골드로 초기화됨)
    // 1→2레벨 100, 2→3레벨 200, 3→4레벨 300 ...
    [SerializeField]
    private int baseGold = 100;
    [SerializeField]
    private int goldPerLevel = 100;

    // 스탯 슬롯 / 스킬 슬롯 구분
    private bool isSkillSlot = false;
    private SkillType skillType;
    private PlayerSkills playerSkills;

    private int CurrentLevel => isSkillSlot ? playerSkills.GetLevel(skillType) : playerStatHandler.statDict[upgradeStatType];
    private bool IsMaxLevel => isSkillSlot && playerSkills.IsMaxLevel(skillType);
    private int requireGold => isSkillSlot ? playerSkills.GetPrice(skillType) : baseGold + goldPerLevel * (CurrentLevel - 1);

    private PlayerStatHandler playerStatHandler;
    [SerializeField]
    private PlayerStat playerStat;
    private UpgradeStatType upgradeStatType;

    [Header("Not Enough Gold")]
    [SerializeField]
    private string notEnoughGoldMessage = "골드가 부족합니다.";
    [SerializeField]
    private string maxLevelMessage = "이미 최대 레벨입니다.";
    [SerializeField]
    private Color notEnoughGoldColor = new Color(1f, 0.35f, 0.35f);
    private Color requireGoldOriginColor;

    private void Awake()
    {
        requireGoldOriginColor = requireGoldTxt.color;
    }

    private void Update()
    {
        if (null == playerStatHandler)
            return;

        // 버튼은 항상 누를 수 있게 두고(눌렀을 때 알림 표시), 골드가 부족하면 가격을 빨갛게 표시
        bool canAfford = IsMaxLevel || (GameManager.Instance.GOLD >= requireGold);
        requireGoldTxt.color = canAfford ? requireGoldOriginColor : notEnoughGoldColor;
    }

    // 슬롯 카드를 다른 UI(조작법/슬롯 선택/일시정지)와 같은 스타일로
    // 구조: 카드(이 오브젝트) 안에 Icon, StatName, Lv(CurrerntLv → Image(화살표) → NextLv), Button(RequiredGold)
    private bool isStyled = false;

    private void StyleSlot()
    {
        if (isStyled)
            return;
        isStyled = true;

        // 카드: 금색 둥근 테두리 + 어두운 카드 바탕
        Image card = GetComponent<Image>();
        if (null != card)
            RuntimeUI.StyleBordered(card, UITheme.GoldSoft, UITheme.CardFill);

        statName.color = Color.white;
        statName.fontStyle = FontStyles.Bold;

        // 현재 레벨 흰색 → 다음 레벨 금색
        currentLv.color = Color.white;
        currentLv.fontStyle = FontStyles.Bold;
        NextLv.color = UITheme.Gold;
        NextLv.fontStyle = FontStyles.Bold;

        Transform arrow = (null != currentLv.transform.parent) ? currentLv.transform.parent.Find("Image") : null;
        Image arrowImage = (null != arrow) ? arrow.GetComponent<Image>() : null;
        if (null != arrowImage)
            arrowImage.color = UITheme.Gold;

        // 구매 버튼: 금색 테두리 + 어두운 바탕 + 금색 가격 (부족하면 빨간색)
        Image buttonImage = upgrade.GetComponent<Image>();
        if (null != buttonImage)
            RuntimeUI.StyleBordered(buttonImage, UITheme.GoldBorder, UITheme.ButtonFill, 1.4f);
        RuntimeUI.StyleButtonHover(upgrade);

        requireGoldTxt.fontStyle = FontStyles.Bold;
        requireGoldTxt.color = UITheme.Gold;
        requireGoldOriginColor = UITheme.Gold;
    }

    public void InitSlot(int index)
    {
        StyleSlot();

        playerStatHandler = GameManager.Instance.Player.GetComponent<PlayerStatHandler>();
        icon.sprite = Resources.Load<Sprite>("ShopIcon" + index);
        upgradeStatType = (UpgradeStatType)index;
        statName.text = upgradeStatType.ToString();
        UpdateSlot();

        // 강화량은 PlayerStatHandler에 모아둠 (저장 불러오기와 같은 값 사용)
        playerStat = PlayerStatHandler.CreateUpgradeModifier(upgradeStatType);
    }

    // 스킬 슬롯: 레벨 0(미보유)이면 구매, 이후 강화
    public void InitSkillSlot(SkillType type)
    {
        StyleSlot();

        isSkillSlot = true;
        skillType = type;
        playerStatHandler = GameManager.Instance.Player.GetComponent<PlayerStatHandler>();
        playerSkills = GameManager.Instance.Player.GetComponent<PlayerSkills>();

        // 스킬 전용 아이콘이 없어 총알 그림을 스킬 색으로 칠해서 사용
        PlayerController controller = GameManager.Instance.Player.controller;
        SpriteRenderer bulletRenderer = (null != controller && null != controller.bulletPrefab) ? controller.bulletPrefab.GetComponentInChildren<SpriteRenderer>() : null;
        if (null != bulletRenderer)
            icon.sprite = bulletRenderer.sprite;
        icon.color = PlayerSkills.GetColor(type);
        icon.preserveAspect = true;

        statName.text = PlayerSkills.GetName(type);
        UpdateSlot();
    }

    private void UpdateSlot()
    {
        int level = CurrentLevel;

        if (isSkillSlot && 0 == level)
        {
            // 미보유: "-" → "1", 가격은 구매 가격
            currentLv.text = "-";
            NextLv.text = "1";
        }
        else if (IsMaxLevel)
        {
            currentLv.text = level.ToString();
            NextLv.text = "MAX";
            requireGoldTxt.text = "-";
            return;
        }
        else
        {
            currentLv.text = level.ToString();
            NextLv.text = (level + 1).ToString();
        }

        requireGoldTxt.text = requireGold.ToString();
    }

    // 구매한 항목에 맞는 이모티콘과 짧은 문구 (스킬은 처음 사면 "획득!", 이후 "Lv.N!")
    private void ShowPurchaseEmote()
    {
        PlayerEmote.Emote emote;
        string text;

        if (isSkillSlot)
        {
            int level = playerSkills.GetLevel(skillType);
            string skillName;
            switch (skillType)
            {
                case SkillType.ChargeShot: emote = PlayerEmote.Emote.Orb; skillName = "차지샷"; break;
                case SkillType.SpreadShot: emote = PlayerEmote.Emote.Spread; skillName = "산탄 사격"; break;
                default: emote = PlayerEmote.Emote.Sparkle; skillName = "회피 반격"; break;
            }
            text = (1 == level) ? $"{skillName} 획득!" : $"{skillName} Lv.{level}!";
        }
        else
        {
            switch (upgradeStatType)
            {
                case UpgradeStatType.MaxHealth: emote = PlayerEmote.Emote.Heart; text = "체력 UP!"; break;
                case UpgradeStatType.Attack: emote = PlayerEmote.Emote.Gun; text = "공격력 UP!"; break;
                case UpgradeStatType.Defense: emote = PlayerEmote.Emote.Shield; text = "방어력 UP!"; break;
                default: emote = PlayerEmote.Emote.Bolt; text = "스태미나 UP!"; break;
            }
        }

        PlayerEmote.ShowOn(GameManager.Instance.Player, emote, text);
    }

    public void Upgrade()
    {
        if (IsMaxLevel)
        {
            GamePopup.Show(maxLevelMessage);
            return;
        }

        if (GameManager.Instance.GOLD < requireGold)
        {
            GamePopup.Show(notEnoughGoldMessage);
            return;
        }

        // 레벨이 오르기 전에 현재 레벨 기준 비용을 먼저 계산
        int cost = requireGold;

        if (isSkillSlot)
        {
            playerSkills.LevelUp(skillType);
            // 구매/강화한 스킬의 효과를 알림으로 안내 (글자 수에 맞춰 충분히 보이도록)
            GamePopup.Show(playerSkills.GetDescription(skillType));
        }
        else
        {
            playerStatHandler.AddStatModifier(playerStat);
        }

        // 캐릭터 머리 위에 구매한 항목 이모티콘
        ShowPurchaseEmote();

        GameManager.Instance.UseGold(cost);
        AudioManager.instance?.PlaySFX("Upgrade");
        UpdateSlot();

        // 상점 이용 직후 자동 저장
        SaveSystem.AutoSave();
    }
}

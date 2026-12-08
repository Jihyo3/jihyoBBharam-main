using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PlayerStatHandler : CharacterStatHandler
{
    [SerializeField] private PlayerStat baseStat;

    // 런타임에 Awake에서 생성되는 데이터라 직렬화하지 않음
    [NonSerialized] public Dictionary<UpgradeStatType, int> statDict;

    private readonly float minAttackDelay = 0.05f;
    private readonly float minAttackSize = 1f;
    private readonly float minAttackSpeed = 0.1f;

    private readonly int minMaxHealth = 100;
    private readonly int minAttack = 1;
    private readonly float minDefense = 5f;
    private readonly float minStemina = 10f;

    private void Awake()
    {
        CurrentStat = new PlayerStat();

        statDict = new Dictionary<UpgradeStatType, int>();

        for(int i = 0; i < (int)UpgradeStatType.COUNTEND; i++)
        {
            statDict.Add((UpgradeStatType)i, 1);
        }

        UpdateStat();

        if (null != baseStat.attackSO)
        {
            baseStat.attackSO = Instantiate(baseStat.attackSO);
            CurrentStat.attackSO = Instantiate(baseStat.attackSO);
        }
    }

    // 상점 강화 1회분 보정치 (상점 구매와 저장 불러오기에서 같은 값을 사용)
    public static PlayerStat CreateUpgradeModifier(UpgradeStatType type)
    {
        PlayerStat modifier = new PlayerStat
        {
            statsChangeType = StatsChangeType.Add,
            upgradeStatType = type,
            attackSO = null // 공격 SO(딜레이/크기/속도)가 강화마다 더해지지 않도록 비워둠
        };

        switch (type)
        {
            case UpgradeStatType.MaxHealth:
                modifier.maxHealth = 10;
                break;
            case UpgradeStatType.Attack:
                modifier.attack = 1;
                break;
            case UpgradeStatType.Defense:
                modifier.defense = 3;     // 받는 데미지 3% 감소
                break;
            case UpgradeStatType.Stamina:
                modifier.stamina = 20f;   // 최대 스태미나 증가 + 슬라이드 시간 증가
                break;
        }

        return modifier;
    }

    // 저장 불러오기: 해당 스탯을 목표 레벨까지 강화 (레벨 1 = 강화 0회)
    public void RestoreUpgradeLevel(UpgradeStatType type, int level)
    {
        while (statDict[type] < level)
            AddStatModifier(CreateUpgradeModifier(type));
    }

    public override void AddStatModifier(CharacterStat modifier)
    {
        base.AddStatModifier(modifier);

        if (modifier is PlayerStat playerStat)
            ++statDict[playerStat.upgradeStatType];
    }

    public override void RemoveStatModifier(CharacterStat modifier)
    {
        base.RemoveStatModifier(modifier);

        if (modifier is PlayerStat playerStat)
            --statDict[playerStat.upgradeStatType];
    }

    protected override void ApplyStatModifier(CharacterStat modifier)
    {
        base.ApplyStatModifier(modifier);

        UpdateBaseStat(operation, modifier);
        UpdateAttackStat(operation, modifier);
    }

    private void UpdateBaseStat(Func<float, float, float> operation, CharacterStat modifier)
    {
        CurrentStat.maxHealth = Mathf.Max((int)operation(CurrentStat.maxHealth, modifier.maxHealth), minMaxHealth);
        CurrentStat.attack = Mathf.Max((int)operation(CurrentStat.attack, modifier.attack), minAttack);

        if ((CurrentStat is PlayerStat current) && (modifier is PlayerStat modified))
        {
            current.defense = MathF.Max(operation(current.defense, modified.defense), minDefense);
            current.stamina = MathF.Max(operation(current.stamina, modified.stamina), minStemina);
        }
    }

    private void UpdateAttackStat(Func<float, float, float> operation, CharacterStat modifier)
    {
        if ((null == CurrentStat.attackSO) || (null == modifier.attackSO))
            return;

        var currentAttack = CurrentStat.attackSO;
        var modAttack = modifier.attackSO;

        currentAttack.delay = Mathf.Max(operation(currentAttack.delay, modAttack.delay), minAttackDelay);
        currentAttack.size = Mathf.Max(operation(currentAttack.size, modAttack.size), minAttackSize);
        currentAttack.speed = Mathf.Max(operation(currentAttack.speed, modAttack.speed), minAttackSpeed);
    }

    protected override void UpdateStat()
    {
        ApplyStatModifier(baseStat);

        foreach (CharacterStat stat in statModifiers.OrderBy(o => o.statsChangeType))
            ApplyStatModifier(stat);
    }
}

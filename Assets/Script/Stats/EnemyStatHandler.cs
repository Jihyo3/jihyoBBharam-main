using System;
using System.Linq;
using UnityEngine;

public class EnemyStatHandler : CharacterStatHandler
{
    [SerializeField] private EnemyStat baseStat;

    private readonly float minAttackDelay = 0.05f;
    private readonly float minAttackSize = 1f;
    private readonly float minAttackSpeed = 0.1f;

    private readonly float minSpeed = 0.5f;
    private readonly int minMaxHealth = 100;
    private readonly int minAttack = 1;
    private readonly int minDropMoney = 0;
    private readonly int minDefense = 0;

    private AttackSO attackSOInstance;
    private EnemyStat stageModifier;

    private void Awake()
    {
        UpdateStat();
    }

    public override void AddStatModifier(CharacterStat modifier)
    {
        base.AddStatModifier(modifier);
    }

    public override void RemoveStatModifier(CharacterStat modifier)
    {
        base.RemoveStatModifier(modifier);
    }

    // 스테이지가 올라갈수록 보스를 강화 (1스테이지 = 기본 스탯)
    public void ApplyStageLevel(int stage, float healthGrowth, float attackGrowth, float defenseGrowth, int rewardBonus)
    {
        if (null != stageModifier)
        {
            RemoveStatModifier(stageModifier);
            stageModifier = null;
        }

        int step = Mathf.Max(0, stage - 1);
        if (0 == step)
            return;

        // maxHealth/attack이 정수라 배율(Multiple) 대신 기본값 기준 증가량을 더함
        stageModifier = new EnemyStat
        {
            statsChangeType = StatsChangeType.Add,
            maxHealth = Mathf.RoundToInt(baseStat.maxHealth * healthGrowth * step),
            // 기본 공격력이 낮아도 스테이지마다 최소 1씩은 오르도록
            attack = Mathf.Max(step, Mathf.RoundToInt(baseStat.attack * attackGrowth * step)),
            defense = Mathf.FloorToInt(defenseGrowth * step),
            dropMoney = rewardBonus,
            enemyName = baseStat.enemyName
        };

        AddStatModifier(stageModifier);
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

        if ((CurrentStat is EnemyStat current) && (modifier is EnemyStat enemyStat))
        {
            current.speed = MathF.Max(operation(current.speed, enemyStat.speed), minSpeed);
            current.attackRange = operation(current.attackRange, enemyStat.attackRange);
            current.chaseRange = operation(current.chaseRange, enemyStat.chaseRange);
            current.dropMoney = (int)MathF.Max((int)operation(current.dropMoney, enemyStat.dropMoney), minDropMoney);
            current.defense = (int)MathF.Max((int)operation(current.defense, enemyStat.defense), minDefense);
            if (!string.IsNullOrEmpty(enemyStat.enemyName))
                current.enemyName = enemyStat.enemyName;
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

    // 매번 기본 스탯부터 다시 계산해서 보정치가 중복으로 쌓이지 않도록 함
    protected override void UpdateStat()
    {
        CurrentStat = new EnemyStat();

        // 기본 스탯은 설정 방식과 상관없이 그대로 적용
        operation = (current, change) => change;
        UpdateBaseStat(operation, baseStat);

        if (null != baseStat.attackSO)
        {
            if (null == attackSOInstance)
                attackSOInstance = Instantiate(baseStat.attackSO);

            attackSOInstance.delay = baseStat.attackSO.delay;
            attackSOInstance.size = baseStat.attackSO.size;
            attackSOInstance.speed = baseStat.attackSO.speed;
            attackSOInstance.target = baseStat.attackSO.target;
            CurrentStat.attackSO = attackSOInstance;
        }

        foreach (CharacterStat stat in statModifiers.OrderBy(o => o.statsChangeType))
            ApplyStatModifier(stat);
    }
}

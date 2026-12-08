using System;
using UnityEngine;

public class HealthSystem : MonoBehaviour
{
    [SerializeField] private float healthChangeDelay = 0.5f;

    public const float maxDefenseReduction = 60f; // 방어력으로 줄일 수 있는 최대 데미지(%)
    private const float minDamage = 1f;

    private CharacterStatHandler stat;
    private float timeSinceLastChange = float.MaxValue;
    private bool isAttacked = false;

    public event Action OnDamage;
    public event Action OnHeal;
    public event Action OnDeath;
    public event Action OnInvincibillityEnd;

    // 스탯 업그레이드(최대 체력 증가)가 바로 반영되도록 스탯에서 직접 읽음
    public float MaxHealth => (null != stat && null != stat.CurrentStat) ? stat.CurrentStat.maxHealth : 0f;
    public float CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }

    private void Awake()
    {
        stat = GetComponent<CharacterStatHandler>();
    }

    private void Start()
    {
        CurrentHealth = MaxHealth;
    }

    private void Update()
    {
        if (timeSinceLastChange < healthChangeDelay)
        {
            timeSinceLastChange += Time.deltaTime;

            if (isAttacked && (timeSinceLastChange >= healthChangeDelay))
            {
                OnInvincibillityEnd?.Invoke();
                isAttacked = false;
            }
        }
    }

    // ignoreDefense: 방어력 무시 (차지샷)
    // ignoreInvincibility: 피격 무적 시간 무시 (동시에 여러 발 맞는 산탄, 무적에 막히면 안 되는 차지샷)
    public bool ChangeHealth(float change, bool ignoreDefense = false, bool ignoreInvincibility = false)
    {
        if (IsDead)
            return false;

        // 치트: 플레이어 무적
        if ((0f > change) && CheatState.GodMode && (stat is PlayerStatHandler))
            return false;

        // 무적 시간은 피격에만 적용 (회복은 항상 가능)
        if ((0f > change) && !ignoreInvincibility && (timeSinceLastChange < healthChangeDelay))
            return false;

        if ((0f > change) && !ignoreDefense)
            change = -ApplyDefense(-change);

        CurrentHealth += change;
        CurrentHealth = Mathf.Clamp(CurrentHealth, 0f, MaxHealth);

        if (0f >= CurrentHealth)
        {
            IsDead = true;
            OnDeath?.Invoke();
            return true;
        }

        if (0f <= change)
            OnHeal?.Invoke();
        else
        {
            timeSinceLastChange = 0f;
            OnDamage?.Invoke();
            isAttacked = true;
        }

        return true;
    }

    // 플레이어: 방어력(%)만큼 데미지 감소 / 적: 방어력만큼 데미지에서 고정 차감
    private float ApplyDefense(float damage)
    {
        if (null == stat || null == stat.CurrentStat)
            return damage;

        if (stat.CurrentStat is PlayerStat playerStat)
        {
            float reduction = Mathf.Clamp(playerStat.defense, 0f, maxDefenseReduction) / 100f;
            return Mathf.Max(minDamage, damage * (1f - reduction));
        }

        if (stat.CurrentStat is EnemyStat enemyStat)
            return Mathf.Max(minDamage, damage - enemyStat.defense);

        return damage;
    }

    public void Revive()
    {
        IsDead = false;
        isAttacked = false;
        timeSinceLastChange = float.MaxValue;
        CurrentHealth = MaxHealth;
    }
}

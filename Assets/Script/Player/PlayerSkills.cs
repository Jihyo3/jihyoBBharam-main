using System;
using UnityEngine;

public enum SkillType
{
    ChargeShot,   // K: 모았다가 쏘는 관통탄
    SpreadShot,   // L: 근거리 부채꼴 산탄
    Counter,      // 패시브: 슬라이드 직후 공격 강화
    COUNTEND
}

// 플레이어가 보유한 스킬의 레벨/쿨타임과 레벨별 수치를 관리
// 레벨 0 = 미보유 (상점에서 구매하면 1레벨)
public class PlayerSkills : MonoBehaviour
{
    public const int MaxLevel = 5;

    // 상점 가격: 구매(0→1) 300G, 이후 레벨마다 +150G (1→2 450G, 2→3 600G ...)
    private const int buyPrice = 300;
    private const int pricePerLevel = 150;

    private readonly int[] levels = new int[(int)SkillType.COUNTEND];
    private readonly float[] readyTimes = new float[(int)SkillType.COUNTEND];

    public event Action OnSkillChanged;

    public int GetLevel(SkillType type) => levels[(int)type];
    public bool Has(SkillType type) => 0 < levels[(int)type];
    public bool IsMaxLevel(SkillType type) => MaxLevel <= levels[(int)type];
    public int GetPrice(SkillType type) => buyPrice + pricePerLevel * levels[(int)type];

    // 저장 불러오기용
    public void SetLevel(SkillType type, int level)
    {
        levels[(int)type] = Mathf.Clamp(level, 0, MaxLevel);
        OnSkillChanged?.Invoke();
    }

    public void LevelUp(SkillType type)
    {
        if (IsMaxLevel(type))
            return;

        ++levels[(int)type];
        OnSkillChanged?.Invoke();
    }

    #region 쿨타임
    // 치트: 쿨타임 없음
    public bool IsReady(SkillType type) => CheatState.NoCooldown || Time.time >= readyTimes[(int)type];

    public void StartCooldown(SkillType type)
    {
        readyTimes[(int)type] = Time.time + GetCooldown(type);
    }

    // 0 = 사용 가능, 1 = 방금 사용
    public float GetCooldownRatio(SkillType type)
    {
        if (CheatState.NoCooldown)
            return 0f;

        float cooldown = GetCooldown(type);
        if (0f >= cooldown)
            return 0f;

        return Mathf.Clamp01((readyTimes[(int)type] - Time.time) / cooldown);
    }

    public float GetCooldown(SkillType type)
    {
        int step = Mathf.Max(0, GetLevel(type) - 1);

        switch (type)
        {
            case SkillType.ChargeShot: return Mathf.Max(3f, 6f - 0.5f * step);
            case SkillType.SpreadShot: return Mathf.Max(2.5f, 5f - 0.4f * step);
            default: return 0f;
        }
    }
    #endregion

    #region 레벨별 수치
    // 차지샷: 공격력 x3 (+0.5/레벨), 방어 무시, 관통, 사거리 8
    public float ChargeDamageMultiplier => 3f + 0.5f * Mathf.Max(0, GetLevel(SkillType.ChargeShot) - 1);
    public float ChargeTime => 0.6f;
    public float ChargeRange => 8f;

    // 산탄: 5발 (3, 5레벨에 +1발), 발당 공격력 x0.8 (+0.1/레벨), 사거리 3
    public int SpreadPelletCount => 5 + Mathf.Max(0, GetLevel(SkillType.SpreadShot) - 1) / 2;
    public float SpreadDamageMultiplier => 0.8f + 0.1f * Mathf.Max(0, GetLevel(SkillType.SpreadShot) - 1);
    public float SpreadRange => 3f;
    public float SpreadAngle => 50f;
    // 기본 탄(60)은 사거리 3을 0.05초 만에 지나가 거의 안 보이므로 느리게 (약 0.2초 동안 보임)
    public float SpreadSpeedMultiplier => 0.25f;

    // 회피 반격: 슬라이드 종료 후 일정 시간 안의 다음 공격 x2 (+0.25/레벨), 시간 0.5초 (+0.1초/레벨, 최대 1초)
    public float CounterDamageMultiplier => 2f + 0.25f * Mathf.Max(0, GetLevel(SkillType.Counter) - 1);
    public float CounterWindow => Mathf.Min(1f, 0.5f + 0.1f * Mathf.Max(0, GetLevel(SkillType.Counter) - 1));
    #endregion

    #region 표시용
    public static string GetName(SkillType type)
    {
        switch (type)
        {
            case SkillType.ChargeShot: return "Charge Shot";
            case SkillType.SpreadShot: return "Spread Shot";
            case SkillType.Counter: return "Counter";
            default: return type.ToString();
        }
    }

    public static Color GetColor(SkillType type)
    {
        switch (type)
        {
            case SkillType.ChargeShot: return new Color(0.4f, 0.9f, 1f);
            case SkillType.SpreadShot: return new Color(1f, 0.6f, 0.2f);
            case SkillType.Counter: return new Color(1f, 0.85f, 0.25f);
            default: return Color.white;
        }
    }

    // 상점에서 구매/강화했을 때 알림으로 보여줄 설명
    public string GetDescription(SkillType type)
    {
        int level = GetLevel(type);

        switch (type)
        {
            case SkillType.ChargeShot:
                return $"차지샷 Lv.{level} [K]\n공격력 x{ChargeDamageMultiplier:0.#} · 방어 무시 · 관통 · 쿨타임 {GetCooldown(type):0.#}초";
            case SkillType.SpreadShot:
                return $"산탄 사격 Lv.{level} [L]\n{SpreadPelletCount}발 x{SpreadDamageMultiplier:0.#} · 근거리 · 쿨타임 {GetCooldown(type):0.#}초";
            case SkillType.Counter:
                return $"회피 반격 Lv.{level} (패시브)\n슬라이드 후 {CounterWindow:0.#}초 안의 공격 x{CounterDamageMultiplier:0.##}";
            default:
                return string.Empty;
        }
    }
    #endregion
}

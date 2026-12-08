using System.Collections.Generic;
using UnityEngine;

public class SkeletonWeapon : MonoBehaviour
{
    private DashBoss enemy;
    private Collider2D weaponCollider;

    private HealthSystem playerHealth;

    // 한 번 휘두를 때 같은 대상을 두 번 때리지 않도록 기록
    private readonly HashSet<HealthSystem> hitTargets = new HashSet<HealthSystem>();
    private readonly List<Collider2D> overlapResults = new List<Collider2D>();

    public void Initialize(DashBoss enemy)
    {
        this.enemy = enemy;
    }

    private void Awake()
    {
        weaponCollider = GetComponent<Collider2D>();
    }

    // 칼을 휘두르는 순간(공격 판정 켜짐) 이미 판정 안에 있는 대상도 때림
    // (딱 붙어 있으면 "새로 들어옴" 이벤트가 오지 않을 수 있음)
    private void OnEnable()
    {
        hitTargets.Clear();

        if (null == enemy || null == weaponCollider || null == enemy.stat.CurrentStat.attackSO)
            return;

        // 방향 전환(스케일 반전) 직후에도 판정 위치가 맞도록 물리 위치 동기화
        Physics2D.SyncTransforms();

        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(enemy.stat.CurrentStat.attackSO.target);
        filter.useTriggers = false;

        overlapResults.Clear();
        weaponCollider.Overlap(filter, overlapResults);

        foreach (Collider2D target in overlapResults)
            TryHit(target);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        TryHit(collision);
    }

    private void TryHit(Collider2D collision)
    {
        if (null == enemy || null == enemy.stat.CurrentStat.attackSO)
            return;

        if (!IsLayerMatched(enemy.stat.CurrentStat.attackSO.target, collision.gameObject.layer))
            return;

        playerHealth = collision.GetComponentInParent<HealthSystem>();

        if (null == playerHealth || hitTargets.Contains(playerHealth))
            return;

        hitTargets.Add(playerHealth);

        // 실제로 맞았을 때만 피격음 (Archer 화살/빔과 같은 소리)
        if (playerHealth.ChangeHealth(-enemy.stat.CurrentStat.attack))
            AudioManager.instance?.PlaySFX("PlayerHit");
    }

    private bool IsLayerMatched(int value, int layer)
    {
        return value == (value | 1 << layer);
    }
}

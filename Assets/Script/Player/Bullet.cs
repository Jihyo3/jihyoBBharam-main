using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 60f;
    public float far = 10f;
    private Rigidbody2D rb;
    private Vector2 startPosition;

    private HealthSystem enemyHealth;
    private AttackSO attackData;
    private float damage;

    // 스킬용 옵션 (기본 공격은 모두 꺼진 상태)
    private bool isPiercing = false;          // 맞아도 사라지지 않고 관통
    private bool ignoreDefense = false;       // 보스 방어력 무시
    private bool ignoreInvincibility = false; // 보스 피격 무적 시간 무시
    private readonly HashSet<HealthSystem> hitTargets = new HashSet<HealthSystem>();

    // 날아가면서 커지는 탄 (차지샷): 총구에서는 기본 크기, growDistance만큼 날아가면 growScale배
    private Vector3 baseScale;
    private float growScale = 1f;
    private float growDistance = 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        startPosition = transform.position;
    }

    private void Update()
    {
        float distance = Vector2.Distance(startPosition, rb.position);
        if (distance > far)
        {
            Destroy(gameObject);
            return;
        }

        if (0f < growDistance)
        {
            float t = Mathf.Clamp01(distance / growDistance);
            transform.localScale = baseScale * Mathf.Lerp(1f, growScale, t);
        }
    }

    // 총구에서는 지금 크기로 출발해서 distance만큼 날아가는 동안 targetScale배까지 커짐
    public void SetGrowth(float targetScale, float distance)
    {
        baseScale = transform.localScale;
        growScale = targetScale;
        growDistance = distance;
    }

    private void Start()
    {
        rb.AddForce(transform.right * speed, ForceMode2D.Impulse);
    }

    public void Initialize(AttackSO attackSO, float damage)
    {
        attackData = attackSO;
        this.damage = damage;
    }

    // Initialize 다음, Start(발사) 전에 호출
    public void SetSkillOptions(float range, bool piercing, bool ignoreDefense, bool ignoreInvincibility)
    {
        far = range;
        isPiercing = piercing;
        this.ignoreDefense = ignoreDefense;
        this.ignoreInvincibility = ignoreInvincibility;
    }

    // 탄 속도 배율 (Start에서 발사되기 전에 호출, 좌우 방향 부호는 유지)
    public void SetSpeedMultiplier(float multiplier)
    {
        speed *= multiplier;
    }

    public void SetVisual(float scale, Color color)
    {
        transform.localScale *= scale;

        foreach (SpriteRenderer spriteRenderer in GetComponentsInChildren<SpriteRenderer>())
            spriteRenderer.color = color;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (null == attackData)
            return;

        // 보스 공격 판정 같은 트리거 영역은 통과 (몸통 콜라이더에만 맞도록)
        if (collision.isTrigger)
            return;

        if (IsLayerMatched(attackData.target, collision.gameObject.layer))
        {
            enemyHealth = collision.GetComponentInParent<HealthSystem>();

            // 관통탄이 같은 대상을 여러 번 때리지 않도록
            if (null != enemyHealth && hitTargets.Add(enemyHealth))
                enemyHealth.ChangeHealth(-damage, ignoreDefense, ignoreInvincibility);

            // 충돌 시 총알 제거 (관통탄은 유지)
            if (!isPiercing)
                Destroy(gameObject);
        }
    }

    private bool IsLayerMatched(int value, int layer)
    {
        return value == (value | 1 << layer);
    }
}

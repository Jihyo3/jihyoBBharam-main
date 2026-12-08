using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Enemy : MonoBehaviour
{
    public Animator animator { get; private set; }

    protected EnemyStateMachine stateMachine;

    public EnemyStatHandler stat { get; private set; }
    public HealthSystem healthSystem { get; private set; }
    
    public SpriteRenderer spriteRenderer { get; private set; }
    public Rigidbody2D rigidbody { get; private set; }

    // 한 번이라도 맞으면 감지 범위와 상관없이 플레이어를 추적
    public bool IsAggro { get; private set; }

    [SerializeField] private GameObject bossUI;
    [SerializeField] private Slider hpBar;
    [SerializeField] private TextMeshProUGUI hpTxt;
    [SerializeField] private TextMeshProUGUI nameTxt;

    [Header("Hit Flash")]
    [SerializeField] private Color hitFlashColor = new Color(1f, 0.2f, 0.2f, 1f);
    [SerializeField] private float hitFlashDuration = 0.3f;
    [SerializeField] private int hitFlashCount = 2;

    [Header("Corpse")]
    [SerializeField] private Color corpseColor = new Color(0.7f, 0.7f, 0.72f, 1f); // 어두운 바닥에서도 쓰러진 모습이 보이도록 너무 어둡지 않게
    [SerializeField] private float bossUIHideDelay = 1f;
    private const int corpseLayer = 0; // Default
    // 맵 앞쪽 지형(Front 타일맵, 그리는 순서 1)보다 앞에 그려서 바닥에 쓰러진 시체가 가려지지 않게
    private const int corpseSortingOrder = 2;

    private SpriteRenderer[] renderers;
    private Color[] originalColors;
    private float hitFlashTimer;

    protected virtual void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        stat = GetComponent<EnemyStatHandler>();
        healthSystem = GetComponent<HealthSystem>();

        rigidbody = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        CacheRenderers();
    }

    protected virtual void Start()
    {
        stateMachine = new EnemyStateMachine(this);

        if (null != healthSystem)
        {
            healthSystem.OnDamage += Hit;
            healthSystem.OnInvincibillityEnd += InvincibillityEnd;
            healthSystem.OnDeath += Death;
        }

        bossUI.SetActive(true);
        if (stat.CurrentStat is EnemyStat enemyStat)
            nameTxt.text = $"Lv.{Mathf.Max(1, GameManager.Instance.STAGE)} {enemyStat.enemyName}";

        // 보스 체력창 꾸미기 + 피해 잔상 효과 (다른 UI와 같은 금색 테두리 스타일)
        BossHpBar.Attach(hpBar, hpTxt, nameTxt);
    }

    private void Update()
    {
        if (bossUI.activeInHierarchy && (0f < healthSystem.MaxHealth))
        {
            float ratio = healthSystem.CurrentHealth / healthSystem.MaxHealth;
            hpBar.value = ratio;
            hpTxt.text = (ratio * 100f).ToString("F0");
        }

        if (healthSystem.IsDead)
            return;

        stateMachine.HandleInput();
        stateMachine.Update();
    }

    private void FixedUpdate()
    {
        if (healthSystem.IsDead)
            return;

        stateMachine.PhysicsUpdate();
    }
    
    // 애니메이터가 색을 덮어쓴 뒤에 적용되도록 LateUpdate에서 처리
    private void LateUpdate()
    {
        if (healthSystem.IsDead)
        {
            SetCorpseColor();
            return;
        }

        if (0f >= hitFlashTimer)
            return;

        hitFlashTimer -= Time.deltaTime;

        if (0f >= hitFlashTimer)
        {
            SetFlashColor(false);
            return;
        }

        // 지속시간을 (깜빡임 횟수 * 2) 구간으로 나눠 빨강/원래색을 번갈아 표시
        float elapsed = hitFlashDuration - hitFlashTimer;
        float segment = hitFlashDuration / (Mathf.Max(1, hitFlashCount) * 2);
        SetFlashColor(0 == ((int)(elapsed / segment) % 2));
    }

    // 스프라이트 목록과 원래 색 저장 (플레이 중 재컴파일로 지워졌으면 다시 수집)
    private void CacheRenderers()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; ++i)
            originalColors[i] = renderers[i].color;
    }

    private void SetFlashColor(bool isRed)
    {
        if (null == renderers || null == originalColors)
            CacheRenderers();

        for (int i = 0; i < renderers.Length; ++i)
        {
            if (null == renderers[i])
                continue;

            Color color = isRed ? hitFlashColor : originalColors[i];
            color.a = originalColors[i].a;
            renderers[i].color = color;
        }
    }

    private void Hit()
    {
        IsAggro = true;
        animator.SetTrigger("Hit");

        hitFlashTimer = hitFlashDuration;
        SetFlashColor(true);

        // 보스 피격음 (산탄처럼 여러 발이 한꺼번에 맞아도 소리가 겹쳐 커지지 않도록 짧은 간격 안에는 한 번만)
        if (Time.unscaledTime - lastHitSoundTime >= hitSoundInterval)
        {
            lastHitSoundTime = Time.unscaledTime;
            AudioManager.instance?.PlaySFX("EnemyHit");
        }
    }

    private const float hitSoundInterval = 0.08f;
    private float lastHitSoundTime = float.MinValue;

    private void InvincibillityEnd()
    {
    }

    private void SetCorpseColor()
    {
        if (null == renderers)
            CacheRenderers();

        for (int i = 0; i < renderers.Length; ++i)
        {
            if (null != renderers[i])
                renderers[i].color = corpseColor;
        }
    }

    private void HideBossUI()
    {
        bossUI.SetActive(false);
    }

    protected virtual void Death()
    {
        // 사망 후에는 상태머신/공격 패턴 정지
        stateMachine.ChangeState(null);
        StopAllCoroutines();
        hitFlashTimer = 0f;

        animator.ResetTrigger("Hit");
        animator.SetTrigger("Dead");

        // 시체는 제자리에 쓰러진 채로 남김 (밀리거나 회전하지 않도록 고정)
        rigidbody.linearVelocity = Vector2.zero;
        rigidbody.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;

        BecomeCorpse();

        if (stat.CurrentStat is EnemyStat enemyStat)
            GameManager.Instance.GOLD += enemyStat.dropMoney;

        SetCorpseColor();

        Invoke(nameof(HideBossUI), bossUIHideDelay);
    }

    // 시체가 플레이어 길을 막거나 총알을 막지 않도록 처리
    private void BecomeCorpse()
    {
        // 바닥에 쓰러진 시체(특히 납작하게 엎드리는 Archer)가 앞쪽 지형에 가려지지 않도록 앞으로
        if (null == renderers)
            CacheRenderers();
        foreach (SpriteRenderer spriteRenderer in renderers)
        {
            if (null != spriteRenderer)
                spriteRenderer.sortingOrder = Mathf.Max(spriteRenderer.sortingOrder, corpseSortingOrder);
        }

        // Enemy 레이어에서 빼서 총알 판정 대상에서 제외
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child.gameObject.layer == gameObject.layer)
                child.gameObject.layer = corpseLayer;
        }

        // 바닥과는 계속 충돌하되 플레이어와는 충돌하지 않음
        if (null == GameManager.Instance.Player)
            return;

        Collider2D[] playerColliders = GameManager.Instance.Player.GetComponentsInChildren<Collider2D>(true);
        foreach (Collider2D corpseCollider in GetComponentsInChildren<Collider2D>(true))
        {
            foreach (Collider2D playerCollider in playerColliders)
                Physics2D.IgnoreCollision(corpseCollider, playerCollider, true);
        }
    }
}

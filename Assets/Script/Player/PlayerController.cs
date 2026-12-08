using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    private Weapon w;
    public GameObject Weapons;

    [Header("Movement")]
    public float Speed;
    private Vector2 curMovementInput;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sprite;
    private PlayerStatHandler statHandler;

    [SerializeField]
    private SpriteRenderer weaponSprite;
    public Transform pos;

    [Header("Slide")]
    public float slideSpeed;
    public bool isSliding;
    private float slideTime;
    private float currentSlideDuration;

    [SerializeField] private float baseSlideTime = 0.3f;           // 기본 슬라이드 시간
    [SerializeField] private float slideTimePerUpgrade = 0.03f;    // 스태미나 강화 1회당 증가 시간
    [SerializeField] private float maxSlideTime = 0.6f;

    [Header("Stamina")]
    [SerializeField] private float slideStaminaCost = 40f;
    [SerializeField] private float staminaRegenPerSecond = 25f;
    [SerializeField] private float staminaRegenDelay = 0.6f;       // 마지막 슬라이드 후 회복 시작까지 대기
    private float currentStamina;
    private float lastStaminaUseTime = float.MinValue;

    public float CurrentStamina => currentStamina;
    public float MaxStamina => (statHandler.CurrentStat is PlayerStat playerStat) ? playerStat.stamina : 0f;

    private const int playerLayer = 6;
    private const int slidingLayer = 8;

    private static readonly int isRun = Animator.StringToHash("isRunning");
    private static readonly int isAttack = Animator.StringToHash("isAttack");
    private static readonly int isSlide = Animator.StringToHash("isSliding");

    [Header("Shooting")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float fireRate = 0.3f;
    private Coroutine fireCoroutine;

    private bool isWalk = false;
    private Coroutine footStepCoroutine;

    private bool isControllable = true;

    public Action OnInteraction;

    // 튜토리얼 미션 확인용 알림 (공격/스킬 발사, 슬라이드)
    public event Action OnAttackUsed;
    public event Action OnSlideUsed;

    [Header("Skill")]
    [SerializeField] private float chargeShotScale = 2.5f;          // 차지샷이 최종적으로 커지는 배율
    [SerializeField] private float chargeShotGrowDistance = 1.5f;   // 이 거리를 날아가는 동안 커짐
    [SerializeField] private float skillShootPoseTime = 0.25f;      // 스킬 발사 후 사격 자세 유지 시간 (차지샷/산탄 공통)
    [SerializeField] private float chargeShotMuzzleOffset = 0.7f;   // 총구에서 앞으로 띄우는 거리 (화면상 약 2~3cm)
    [SerializeField] private float spreadShotScale = 0.7f;
    private PlayerSkills skills;
    private InputAction chargeShotAction;
    private InputAction spreadShotAction;
    private bool isCharging = false;
    private Coroutine chargeCoroutine;
    private GameObject chargeVisual;
    private Coroutine shootPoseCoroutine;
    private float counterReadyUntil = float.MinValue; // 회피 반격이 발동되는 마감 시간

    public PlayerSkills Skills
    {
        get
        {
            if (null == skills)
                skills = GetComponent<PlayerSkills>();
            return skills;
        }
    }

    public bool IsCounterReady => (null != Skills) && Skills.Has(SkillType.Counter) && (Time.time <= counterReadyUntil);

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        // 가만히 서 있을 때 물리 절전 상태가 되면 보스 근접 공격 판정이 감지하지 못하는 경우가 있어 항상 깨어 있게 함
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        anim = GetComponentInChildren<Animator>();
        sprite = GetComponentInChildren<SpriteRenderer>();
        statHandler = GetComponent<PlayerStatHandler>();
    }

    private void Start()
    {
        if (null != Weapons)
            w = Weapons.GetComponent<Weapon>();

        currentStamina = MaxStamina;

        BindSkillInputs();
    }

    private void OnDestroy()
    {
        if (null != chargeShotAction)
            chargeShotAction.started -= OnChargeShotInput;
        if (null != spreadShotAction)
            spreadShotAction.started -= OnSpreadShotInput;
    }

    // 스킬 키(K, L)는 PlayerInput의 액션에 코드로 직접 연결
    private void BindSkillInputs()
    {
        PlayerInput playerInput = GetComponentInChildren<PlayerInput>();
        if (null == playerInput || null == playerInput.actions)
            return;

        chargeShotAction = playerInput.actions.FindAction("ChargeShot");
        if (null != chargeShotAction)
            chargeShotAction.started += OnChargeShotInput;

        spreadShotAction = playerInput.actions.FindAction("SpreadShot");
        if (null != spreadShotAction)
            spreadShotAction.started += OnSpreadShotInput;
    }

    private void Update()
    {
        RegenStamina();
    }

    private void RegenStamina()
    {
        float maxStamina = MaxStamina;

        if (isSliding || (Time.time - lastStaminaUseTime < staminaRegenDelay))
            return;

        currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegenPerSecond * Time.deltaTime);
    }

    public void RestoreStamina()
    {
        currentStamina = MaxStamina;
    }

    private void FixedUpdate()
    {
        // 조작 불가 또는 차지샷을 모으는 중에는 제자리에 멈춤
        if (!isControllable || isCharging)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        if (!isSliding)
        {
            Move();
        }
        else
        {
            Slide();
        }
    }

    public void SetControllable(bool controllable)
    {
        isControllable = controllable;

        if (!controllable)
        {
            curMovementInput = Vector2.zero;
            anim.SetBool(isRun, false);
            StopFire();
            CancelCharge();
            StopSlide();
            StopFootStep();
        }
    }

    public void OnMoveInput(InputAction.CallbackContext context)
    {
        if (!isControllable)
            return;

        if (context.phase == InputActionPhase.Performed)
        {
            curMovementInput = context.ReadValue<Vector2>();
            anim.SetBool(isRun, true);

            if(!isWalk)
            {
                isWalk = true;
                footStepCoroutine = StartCoroutine(FootStepSound());
            }
        }
        else if (context.phase == InputActionPhase.Canceled)
        {
            curMovementInput = Vector2.zero;
            anim.SetBool(isRun, false);
            StopFootStep();
        }
    }

    public void OnSlideInput(InputAction.CallbackContext context)
    {
        if (!isControllable)
            return;

        // 누를 때마다 정해진 시간만큼 한 번 슬라이드 (꾹 눌러도 길어지지 않음)
        if (context.phase == InputActionPhase.Started)
        {
            TrySlide();
        }
    }

    private void TrySlide()
    {
        if (currentStamina < slideStaminaCost)
        {
            GameTips.Show("stamina", "스태미나가 부족해요! 잠시 기다리면 다시 차올라요.\n<size=75%>상점에서 스태미나를 강화하면 연속으로 더 많이 슬라이드할 수 있어요</size>");
            return;
        }

        // 차지 중에 슬라이드하면 차지를 취소하고 회피 (쿨타임은 소모하지 않음)
        CancelCharge();

        currentStamina -= slideStaminaCost;
        lastStaminaUseTime = Time.time;
        StartSlide();
        OnSlideUsed?.Invoke();
    }

    // 스태미나 강화 횟수만큼 슬라이드 시간이 늘어남
    private float GetSlideDuration()
    {
        int upgradeCount = 0;
        if ((null != statHandler.statDict) && statHandler.statDict.TryGetValue(UpgradeStatType.Stamina, out int level))
            upgradeCount = Mathf.Max(0, level - 1);

        return Mathf.Min(maxSlideTime, baseSlideTime + slideTimePerUpgrade * upgradeCount);
    }

    public void OnAttackInput(InputAction.CallbackContext context)
    {
        if (!isControllable)
            return;

        if (context.phase == InputActionPhase.Performed)
        {
            // 차지샷을 모으는 중에는 기본 공격 불가
            if (isCharging)
                return;

            // Performed가 여러 번 들어와도 발사 코루틴은 하나만 돌도록
            if (null == fireCoroutine)
                fireCoroutine = StartCoroutine(OnFire());
            anim.SetBool(isAttack, true);
        }
        else if (context.phase == InputActionPhase.Canceled)
        {
            StopFire();
        }
    }

    public void OnInterActionInput(InputAction.CallbackContext context)
    {
        if (!isControllable)
            return;

        if (context.phase == InputActionPhase.Started)
        {
            OnInteraction?.Invoke();
        }
    }

    IEnumerator OnFire()
    {
        while (true)
        {
            float counterMultiplier = ConsumeCounter();
            Bullet bulletScript = SpawnBullet(statHandler.CurrentStat.attack * counterMultiplier, 0f);
            if (1f < counterMultiplier)
                bulletScript.SetVisual(1.3f, PlayerSkills.GetColor(SkillType.Counter));
            AudioManager.instance?.PlaySFX("PlayerAttack");
            // 프리팹에 fireRate가 0으로 저장돼 있으면 기본 0.3초 간격 사용
            yield return new WaitForSeconds(fireRate > 0f ? fireRate : 0.3f);
        }
    }

    private void StopFire()
    {
        if (null != fireCoroutine)
        {
            StopCoroutine(fireCoroutine);
            fireCoroutine = null;
        }
        anim.SetBool(isAttack, false);
    }

    private void Move()
    {
        Vector2 dir = curMovementInput * Speed;
        rb.linearVelocity = new Vector2(dir.x, rb.linearVelocity.y);

        if (curMovementInput.x > 0)
        {
            sprite.flipX = false;
            weaponSprite.flipX = false;
            firePoint.localPosition = new Vector3(Mathf.Abs(firePoint.localPosition.x), firePoint.localPosition.y, firePoint.localPosition.z);
        }
        else if (curMovementInput.x < 0)
        {
            sprite.flipX = true;
            weaponSprite.flipX = true;
            firePoint.localPosition = new Vector3(-Mathf.Abs(firePoint.localPosition.x), firePoint.localPosition.y, firePoint.localPosition.z);
        }
    }

    private void Slide()
    {
        float elapsed = Time.time - slideTime;
        if (elapsed >= currentSlideDuration)
        {
            StopSlide();
            return;
        }

        // 바라보는 방향으로 이동속도 + 슬라이드 속도만큼 미끄러짐
        float facing = sprite.flipX ? -1f : 1f;
        rb.linearVelocity = new Vector2(facing * (Speed + slideSpeed), rb.linearVelocity.y);
    }

    private void StartSlide()
    {
        isSliding = true;
        slideTime = Time.time;
        currentSlideDuration = GetSlideDuration();
        anim.SetBool(isSlide, true);
        gameObject.layer = slidingLayer;
    }

    private void StopSlide()
    {
        bool wasSliding = isSliding;

        isSliding = false;
        anim.SetBool(isSlide, false);
        gameObject.layer = playerLayer;

        // 회피 반격: 슬라이드가 끝난 직후 일정 시간 동안 다음 공격 강화
        if (wasSliding && isControllable && (null != Skills) && Skills.Has(SkillType.Counter))
            counterReadyUntil = Time.time + Skills.CounterWindow;
    }

    #region 스킬
    // 기본 공격과 스킬이 함께 쓰는 탄 생성
    // angle: 정면 기준 회전 각도, forwardOffset: 총구에서 바라보는 방향으로 띄우는 거리
    private Bullet SpawnBullet(float damage, float angle, float forwardOffset = 0f)
    {
        OnAttackUsed?.Invoke();

        Quaternion rotation = firePoint.rotation * Quaternion.Euler(0f, 0f, angle);
        float facing = sprite.flipX ? -1f : 1f;
        Vector3 position = firePoint.position + Vector3.right * (facing * forwardOffset);
        GameObject bullet = Instantiate(bulletPrefab, position, rotation);

        Bullet bulletScript = bullet.GetComponent<Bullet>();
        bulletScript.Initialize(statHandler.CurrentStat.attackSO, damage);
        bulletScript.speed *= sprite.flipX ? -1 : 1;

        return bulletScript;
    }

    // 회피 반격이 준비돼 있으면 배율을 돌려주고 소모 (아니면 1배)
    private float ConsumeCounter()
    {
        if (!IsCounterReady)
            return 1f;

        counterReadyUntil = float.MinValue;
        return Skills.CounterDamageMultiplier;
    }

    private bool CanUseSkill(SkillType type)
    {
        return isControllable && !isCharging && (null != Skills) && Skills.Has(type) && Skills.IsReady(type);
    }

    // K: 차지샷 - 제자리에서 모았다가 방어 무시 관통탄 발사
    private void OnChargeShotInput(InputAction.CallbackContext context)
    {
        if (!CanUseSkill(SkillType.ChargeShot) || isSliding)
            return;

        chargeCoroutine = StartCoroutine(ChargeShotRoutine());
    }

    private IEnumerator ChargeShotRoutine()
    {
        isCharging = true;
        StopFire();
        // 모으는 동안 사격 자세 유지
        anim.SetBool(isAttack, true);

        // 총구 앞에 점점 커지는 기운 표시 (기본 탄과 같은 그림/크기 기준)
        chargeVisual = new GameObject("ChargeVisual");
        SpriteRenderer chargeRenderer = chargeVisual.AddComponent<SpriteRenderer>();
        SpriteRenderer bulletRenderer = bulletPrefab.GetComponentInChildren<SpriteRenderer>();
        Vector3 bulletScale = Vector3.one;
        float bulletHalfWidth = 0.25f;
        if (null != bulletRenderer)
        {
            chargeRenderer.sprite = bulletRenderer.sprite;
            chargeRenderer.sharedMaterial = bulletRenderer.sharedMaterial;
            chargeRenderer.sortingLayerID = sprite.sortingLayerID;
            chargeRenderer.sortingOrder = sprite.sortingOrder + 1;

            bulletScale = bulletRenderer.transform.lossyScale;
            if (null != bulletRenderer.sprite)
                bulletHalfWidth = bulletRenderer.sprite.bounds.extents.x * Mathf.Abs(bulletScale.x);
        }
        chargeRenderer.color = PlayerSkills.GetColor(SkillType.ChargeShot);

        float chargeTime = Skills.ChargeTime;
        float time = 0f;
        while (time < chargeTime)
        {
            time += Time.deltaTime;
            float k = Mathf.Clamp01(time / chargeTime);
            // 기본 탄의 30% 크기에서 시작해 기본 탄 크기까지 커짐 (살짝 떨림)
            float size = Mathf.Lerp(0.3f, 1f, k) * (1f + Mathf.Sin(time * 40f) * 0.06f);
            chargeVisual.transform.localScale = bulletScale * size;

            // 총구에서 일정 거리 앞에 두고, 커지는 만큼 앞으로 밀어서 뒤쪽 끝 위치를 유지 → 캐릭터를 가리지 않음
            float facing = sprite.flipX ? -1f : 1f;
            chargeVisual.transform.position = firePoint.position + Vector3.right * (facing * (chargeShotMuzzleOffset + bulletHalfWidth * size));
            yield return null;
        }

        DestroyChargeVisual();

        // 기본 탄 크기로 총구에서 출발해서 날아가며 커짐 (생성 순간 캐릭터를 가리지 않도록)
        float damage = statHandler.CurrentStat.attack * Skills.ChargeDamageMultiplier * ConsumeCounter();
        // 모으던 기운이 있던 자리(총구 앞)에서 발사
        Bullet bullet = SpawnBullet(damage, 0f, chargeShotMuzzleOffset + bulletHalfWidth);
        bullet.SetSkillOptions(Skills.ChargeRange, piercing: true, ignoreDefense: true, ignoreInvincibility: true);
        bullet.SetVisual(1f, PlayerSkills.GetColor(SkillType.ChargeShot));
        bullet.SetGrowth(chargeShotScale, chargeShotGrowDistance);

        Skills.StartCooldown(SkillType.ChargeShot);
        AudioManager.instance?.PlaySFX("PlayerAttack");

        // 발사 후에는 바로 움직일 수 있지만, 쏘는 자세는 잠깐 유지
        isCharging = false;
        chargeCoroutine = null;
        PlayShootPose();
    }

    // 스킬을 쐈을 때 사격 자세를 잠깐 보여줌 (기본 공격 중이면 그대로 유지)
    private void PlayShootPose()
    {
        if (null != shootPoseCoroutine)
            StopCoroutine(shootPoseCoroutine);

        shootPoseCoroutine = StartCoroutine(ShootPoseRoutine());
    }

    private IEnumerator ShootPoseRoutine()
    {
        anim.SetBool(isAttack, true);

        yield return new WaitForSeconds(skillShootPoseTime);

        if (!isCharging)
            anim.SetBool(isAttack, null != fireCoroutine);

        shootPoseCoroutine = null;
    }

    // 차지 도중 슬라이드/조작 불가 시 취소 (쿨타임 소모 없음)
    private void CancelCharge()
    {
        if (!isCharging)
            return;

        if (null != chargeCoroutine)
        {
            StopCoroutine(chargeCoroutine);
            chargeCoroutine = null;
        }

        DestroyChargeVisual();
        isCharging = false;
        anim.SetBool(isAttack, null != fireCoroutine);
    }

    private void DestroyChargeVisual()
    {
        if (null != chargeVisual)
        {
            Destroy(chargeVisual);
            chargeVisual = null;
        }
    }

    // L: 산탄 - 근거리 부채꼴로 여러 발 발사 (모두 맞으면 큰 피해)
    private void OnSpreadShotInput(InputAction.CallbackContext context)
    {
        if (!CanUseSkill(SkillType.SpreadShot))
            return;

        int pelletCount = Skills.SpreadPelletCount;
        float spreadAngle = Skills.SpreadAngle;
        float damage = statHandler.CurrentStat.attack * Skills.SpreadDamageMultiplier * ConsumeCounter();

        for (int i = 0; i < pelletCount; ++i)
        {
            float t = (1 < pelletCount) ? (float)i / (pelletCount - 1) : 0.5f;
            float angle = Mathf.Lerp(-spreadAngle * 0.5f, spreadAngle * 0.5f, t);

            Bullet bullet = SpawnBullet(damage, angle);
            // 여러 발이 동시에 맞아야 하므로 피격 무적 시간 무시
            bullet.SetSkillOptions(Skills.SpreadRange, piercing: false, ignoreDefense: false, ignoreInvincibility: true);
            bullet.SetVisual(spreadShotScale, PlayerSkills.GetColor(SkillType.SpreadShot));
            // 느리게 날아가서 퍼지는 모습이 보이도록
            bullet.SetSpeedMultiplier(Skills.SpreadSpeedMultiplier);
        }

        Skills.StartCooldown(SkillType.SpreadShot);
        AudioManager.instance?.PlaySFX("PlayerAttack");
        PlayShootPose();
    }
    #endregion

    private void StopFootStep()
    {
        isWalk = false;
        if (footStepCoroutine != null)
        {
            StopCoroutine(footStepCoroutine);
            footStepCoroutine = null;
        }
    }

    private IEnumerator FootStepSound()
    {
        while(isWalk)
        {
            AudioManager.instance?.PlaySFX("Running");

            yield return new WaitForSeconds(0.3f);
        }
    }
}

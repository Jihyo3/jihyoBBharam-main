using System.Collections;
using UnityEngine;

public class BossGenerator : MonoBehaviour
{
    [SerializeField] private GameObject[] bossGameObjects;

    [Header("Stage Scaling (스테이지당 증가량, 1스테이지 = 기본)")]
    [SerializeField] private float healthGrowth = 0.3f;    // 체력 +30%
    [SerializeField] private float attackGrowth = 0.15f;   // 공격력 +15% (최소 +1)
    [SerializeField] private float defenseGrowth = 0.5f;   // 받는 데미지 감소 (2스테이지마다 -1)
    [SerializeField] private int rewardGrowth = 100;       // 보상 골드 +100
    [SerializeField] private int rewardGrowthStartStage = 3; // 이 스테이지부터 보상 증가 (그 전은 기본 보상)
    [SerializeField] private float sizeGrowth = 0.08f;     // 크기 +8%
    [SerializeField] private float maxSizeMultiplier = 1.5f;

    [Header("Slow Motion")]
    [SerializeField] private float slowMotionScale = 0.25f;
    [SerializeField] private float slowMotionDuration = 1.2f;   // 실제 시간(초)
    [SerializeField] private float slowMotionRecoverTime = 0.3f;

    [Header("Stage Clear")]
    [SerializeField] private float bannerDuration = 2.5f;
    [SerializeField] private string portalOpenMessage = "포탈이 열렸습니다!";

    private Enemy boss;
    private HealthSystem bossHealth;
    private WarpZone[] warpZones;
    private float defaultFixedDeltaTime;
    private bool isTimeScaleChanged = false;

    private void Awake()
    {
        defaultFixedDeltaTime = Time.fixedDeltaTime;

        // 보스를 잡기 전까지 포탈은 닫아둠
        // (오브젝트는 켜둬서 맵 오른쪽 끝을 막는 벽 역할은 유지)
        warpZones = FindObjectsByType<WarpZone>();
        foreach (WarpZone warpZone in warpZones)
            warpZone.SetOpen(false);

        GameObject bossObject = SelectBoss();
        bossObject.SetActive(true);
        ApplyStageScaling(bossObject);

        boss = bossObject.GetComponent<Enemy>();
        bossHealth = bossObject.GetComponent<HealthSystem>();
        if (null != bossHealth)
            bossHealth.OnDeath += OnBossDefeated;
    }

    private GameObject SelectBoss()
    {
        if (1 >= GameManager.Instance.STAGE)
            return bossGameObjects[0];
        else if (2 >= GameManager.Instance.STAGE)
            return bossGameObjects[1];
        else
            return bossGameObjects[Random.Range(0, 2)];
    }

    // 보스의 Start(체력 초기화, 이름 표시)보다 먼저 실행되어야 함 → Awake에서 호출
    private void ApplyStageScaling(GameObject bossObject)
    {
        int stage = Mathf.Max(1, GameManager.Instance.STAGE);
        int step = stage - 1;

        EnemyStatHandler statHandler = bossObject.GetComponent<EnemyStatHandler>();
        if (null != statHandler)
        {
            // 스테이지 1~2: 기본 보상, 스테이지 3: +100, 스테이지 4: +200 ...
            int rewardBonus = rewardGrowth * Mathf.Max(0, stage - (rewardGrowthStartStage - 1));
            statHandler.ApplyStageLevel(stage, healthGrowth, attackGrowth, defenseGrowth, rewardBonus);
        }

        // 커진 만큼 아래쪽이 바닥에 파묻히지 않도록 위로 살짝 올려줌 (중력으로 다시 내려앉음)
        float sizeMultiplier = Mathf.Min(maxSizeMultiplier, 1f + sizeGrowth * step);
        if (1f < sizeMultiplier)
        {
            Transform bossTransform = bossObject.transform;
            Collider2D bossCollider = bossObject.GetComponent<Collider2D>();
            float originHeight = (null != bossCollider) ? bossCollider.bounds.size.y : 0f;

            bossTransform.localScale *= sizeMultiplier;
            bossTransform.position += Vector3.up * originHeight * (sizeMultiplier - 1f) * 0.5f;
        }
    }

    private void OnDestroy()
    {
        if (null != bossHealth)
            bossHealth.OnDeath -= OnBossDefeated;

        // 연출 도중 씬이 바뀌어도 시간 배율은 원래대로
        if (isTimeScaleChanged)
            SetTimeScale(1f);
    }

    private void OnBossDefeated()
    {
        StartCoroutine(StageClearSequence());
    }

    // timeScale이 바뀌므로 대기는 모두 실제 시간 기준
    private IEnumerator StageClearSequence()
    {
        // 1. 슬로모션 (ESC 메뉴로 일시정지한 동안에는 연출도 멈추고 게임 속도를 건드리지 않음)
        SetTimeScale(slowMotionScale);
        yield return WaitRealtimeUnpaused(slowMotionDuration);

        float time = 0f;
        while (time < slowMotionRecoverTime)
        {
            if (!PauseMenu.IsPaused)
            {
                time += Time.unscaledDeltaTime;
                SetTimeScale(Mathf.Lerp(slowMotionScale, 1f, time / slowMotionRecoverTime));
            }
            yield return null;
        }

        while (PauseMenu.IsPaused)
            yield return null;
        SetTimeScale(1f);

        // 2. STAGE CLEAR 배너
        int dropMoney = 0;
        if ((null != boss) && (boss.stat.CurrentStat is EnemyStat enemyStat))
            dropMoney = enemyStat.dropMoney;

        StageClearBanner.Show($"STAGE {GameManager.Instance.STAGE} CLEAR", $"+{dropMoney} Gold", bannerDuration);

        // 3. 배너가 사라질 즈음 포탈 열기
        yield return new WaitForSecondsRealtime(bannerDuration * 0.7f);

        foreach (WarpZone warpZone in warpZones)
        {
            if (null == warpZone)
                continue;

            warpZone.SetOpen(true);
            PortalEffect.Open(warpZone.gameObject);
        }

        yield return new WaitForSecondsRealtime(bannerDuration * 0.3f + 0.4f);

        GamePopup.Show(portalOpenMessage);

        // 처음 보스를 잡았을 때 한 번만: 보상 골드 사용처 안내
        yield return WaitRealtimeUnpaused(2.2f);
        GameTips.Show("first_clear", "보상 골드로 마을 <color=#FAC752>상점</color>에서 능력치를 강화하고 스킬을 살 수 있어요!\n<size=75%>포탈을 지나 마을로 가 보세요</size>");
    }

    // 실제 시간 기준으로 기다리되, 일시정지 중인 시간은 세지 않음
    private IEnumerator WaitRealtimeUnpaused(float duration)
    {
        float time = 0f;
        while (time < duration)
        {
            if (!PauseMenu.IsPaused)
                time += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private void SetTimeScale(float scale)
    {
        Time.timeScale = scale;
        // 물리도 부드럽게 느려지도록 고정 업데이트 간격을 함께 조정
        Time.fixedDeltaTime = defaultFixedDeltaTime * scale;
        isTimeScaleChanged = !Mathf.Approximately(scale, 1f);
    }
}

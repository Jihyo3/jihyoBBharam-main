using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Player : MonoBehaviour
{
    public Animator animator { get; private set; }
    public PlayerController controller;

    public HealthSystem healthSystem { get; private set; }

    [SerializeField] private string respawnSceneName = "VillageScene";
    [SerializeField] private Vector2 respawnPosition = new Vector2(-2.4f, -3.3f);
    [SerializeField] private float respawnDelay = 2f;

    private void Awake()
    {
        if (null == GameManager.Instance.Player)
        {
            GameManager.Instance.Player = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (this != GameManager.Instance.Player)
        {
            // 씬에 배치된 중복 플레이어는 즉시 제거 (이전 씬에서 넘어온 플레이어를 사용)
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }

        controller = GetComponent<PlayerController>();
        healthSystem = GetComponent<HealthSystem>();
        animator = GetComponentInChildren<Animator>();

        // 지형 밖으로 떨어지거나 맵을 벗어나는 것 방지
        if (null == GetComponent<PlayerBoundsGuard>())
            gameObject.AddComponent<PlayerBoundsGuard>();

        // 스킬 레벨/쿨타임 (플레이어와 함께 씬이 바뀌어도 유지)
        if (null == GetComponent<PlayerSkills>())
            gameObject.AddComponent<PlayerSkills>();

        // ESC 메뉴 (계속하기 / 타이틀로)
        if (null == GetComponent<PauseMenu>())
            gameObject.AddComponent<PauseMenu>();

        // 왼쪽 위 조작법 버튼/팝업
        if (null == GetComponent<ControlsHelp>())
            gameObject.AddComponent<ControlsHelp>();

        // 발표/시연용 치트 메뉴 (F9)
        if (null == GetComponent<CheatMenu>())
            gameObject.AddComponent<CheatMenu>();

        isRegisteredPlayer = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private bool isRegisteredPlayer = false;

    private void Start()
    {
        if (null != healthSystem)
        {
            healthSystem.OnDamage += Hit;
            healthSystem.OnInvincibillityEnd += InvincibillityEnd;
            healthSystem.OnDeath += Death;
        }

        // 이어하기: 저장된 강화/스킬 레벨 적용
        SaveSystem.ApplyPendingData(this);
    }

    // 마을에 도착하면(스테이지 클리어/사망 후 복귀) 자동 저장
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (respawnSceneName == scene.name)
        {
            // 마을 첫 방문 때 한 번만: NPC 안내
            GameTips.Show("village", "마을에서는 NPC 앞에서 <color=#FAC752>F</color> 키로 대화해요\n<size=75%>상점: 능력치 강화 · 스킬 구매  /  여관: 체력 회복</size>");
            SaveSystem.AutoSave();
        }
    }

    private void OnDestroy()
    {
        if (isRegisteredPlayer)
            SceneManager.sceneLoaded -= OnSceneLoaded;

        if (null != healthSystem)
        {
            healthSystem.OnDamage -= Hit;
            healthSystem.OnInvincibillityEnd -= InvincibillityEnd;
            healthSystem.OnDeath -= Death;
        }
    }

    private void Hit()
    {
        animator.SetTrigger("Hit");
    }

    private void InvincibillityEnd()
    {
    }

    private void Death()
    {
        // 처음 쓰러졌을 때 한 번만: 다시 시작 안내
        GameTips.Show("first_death", "쓰러지면 마을에서 다시 시작해요\n<size=75%>모은 골드는 그대로! 여관에서 쉬고 상점에서 강해져서 다시 도전하세요</size>");
        StartCoroutine(Respawn());
    }

    private IEnumerator Respawn()
    {
        controller.SetControllable(false);

        yield return new WaitForSeconds(respawnDelay);

        healthSystem.Revive();
        controller.RestoreStamina();
        transform.position = respawnPosition;
        controller.SetControllable(true);

        SceneManager.LoadScene(respawnSceneName);
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyArrow : MonoBehaviour
{

    public float speed;
    public float duration;

    public HealthSystem healthSystem;
    public EnemyStatHandler enemyStat;
    public AttackSO attackData;

    public GameObject player;
    public GameObject enemy;
    private Rigidbody2D rigidbody;
    private Vector2 dir;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        rigidbody = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (null != GameManager.Instance.Player)
        {
            player = GameManager.Instance.Player.gameObject;
            healthSystem = player.GetComponent<HealthSystem>();
        }
    }

    // 화살을 쏜 보스 지정 (Start 전에 호출됨)
    public void SetOwner(GameObject owner)
    {
        enemy = owner;
        enemyStat = owner.GetComponent<EnemyStatHandler>();
    }

    private void Start()
    {
        if (null == enemy)
        {
            enemyStat = FindAnyObjectByType<EnemyStatHandler>();
            if (null != enemyStat)
                enemy = enemyStat.gameObject;
        }

        dir = GetDir();

        // 화살 그림(Arrow.png)은 오른쪽을 향하고 있으므로 왼쪽으로 날아갈 때만 좌우 반전
        // (화살은 세로 이동/회전이 고정되어 항상 수평으로 날아감)
        spriteRenderer.flipX = dir.x < 0f;
    }

    private void Update()
    {
        rigidbody.linearVelocity = dir * speed;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (null == attackData || null == enemyStat)
            return;

        if(IsLayerMatched(attackData.target.value, collision.gameObject.layer))
        {
            HealthSystem healthSystem = collision.GetComponent<HealthSystem>();
            if (healthSystem != null)
            {
                if (healthSystem.ChangeHealth(-enemyStat.CurrentStat.attack))
                    AudioManager.instance?.PlaySFX("PlayerHit");
                Destroy(gameObject);
            }
        }
    }

    private bool IsLayerMatched(int layerMask, int objectLayer)
    {
        return layerMask == (layerMask | (1 << objectLayer));
    }

    private Vector2 GetDir()
    {
        if (null == player || null == enemy)
            return transform.right;

        Vector2 dir = (player.transform.position - enemy.transform.position).normalized;
        return dir;
    }
}

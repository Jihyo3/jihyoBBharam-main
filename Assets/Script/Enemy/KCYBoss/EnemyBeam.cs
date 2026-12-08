using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyBeam : MonoBehaviour
{
    public float speed;
    public float duration;

    public HealthSystem healthSystem;
    public EnemyStatHandler enemyStat;
    public AttackSO attackData;

    public GameObject player;
    public GameObject enemy;

    private void Awake()
    {
        if (null != GameManager.Instance.Player)
            healthSystem = GameManager.Instance.Player.GetComponent<HealthSystem>();

        enemyStat = FindAnyObjectByType<EnemyStatHandler>();
        if (null != enemyStat)
            enemy = enemyStat.gameObject;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (null == attackData || null == enemyStat)
            return;

        if (IsLayerMatched(attackData.target.value, collision.gameObject.layer))
        {
            HealthSystem healthSystem = collision.GetComponent<HealthSystem>();
            if (healthSystem != null)
            {
                if (healthSystem.ChangeHealth(-enemyStat.CurrentStat.attack))
                    AudioManager.instance?.PlaySFX("PlayerHit");
            }
        }
    }

    private bool IsLayerMatched(int layerMask, int objectLayer)
    {
        return layerMask == (layerMask | (1 << objectLayer));
    }
}

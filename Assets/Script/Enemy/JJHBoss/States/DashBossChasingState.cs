using UnityEngine;

public class DashBossChasingState : EnemyBaseState
{
    float playerDistance;

    public DashBossChasingState(EnemyStateMachine stateMachine) : base(stateMachine)
    {
    }

    public override void Enter()
    {
        base.Enter();

        stateMachine.movementSpeedModifier = 1f;

        if (stateMachine.enemy is DashBoss dash)
        {
            StartAnim(dash.AnimationData.GroundParameterHash);
            StartAnim(dash.AnimationData.ChaseParameterHash);
        }
    }

    public override void Exit()
    {
        base.Exit();

        if (stateMachine.enemy is DashBoss dash)
        {
            StopAnim(dash.AnimationData.ChaseParameterHash);
            StopAnim(dash.AnimationData.GroundParameterHash);
        }
    }

    public override void Update()
    {
        base.Update();

        Movement();

        if (IsInAttackRange())
        {
            stateMachine.ChangeState(stateMachine.StateDict[(int)DashBossState.Attack]);
            return;
        }
    }

    private void Movement()
    {
        Vector2 dir = GetDir();

        // transform.right = Vector2.left 는 Z축 180도 회전이 되어 상하가 뒤집히므로
        // 가로 스케일 부호로 좌우만 반전 (자식 공격 판정도 같이 반전됨)
        Transform enemyTransform = stateMachine.enemy.transform;
        Vector3 scale = enemyTransform.localScale;
        scale.x = Mathf.Abs(scale.x) * ((dir.x <= 0) ? -1f : 1f);
        enemyTransform.localScale = scale;

        Move(dir);
    }

    private Vector2 GetDir()
    {
        Vector2 dir = (stateMachine.player.transform.position - stateMachine.enemy.transform.position).normalized;
        
        return dir;
    }

    private void Move(Vector2 dir)
    {
        float speed = GetSpeed();

        float currentVelocityY = stateMachine.enemy.rigidbody.linearVelocity.y;

        stateMachine.enemy.rigidbody.linearVelocity = new Vector2(dir.x * speed, currentVelocityY);
    }

    private float GetSpeed()
    {
        float speed = stateMachine.movementSpeed * stateMachine.movementSpeedModifier;

        return speed;
    }

    private bool IsInAttackRange()
    {
        if (stateMachine.enemy.stat.CurrentStat is EnemyStat curStat)
        {
            playerDistance = (stateMachine.enemy.transform.position - stateMachine.player.transform.position).sqrMagnitude;

            return playerDistance <= (curStat.attackRange * curStat.attackRange);
        }

        return false;
    }
}

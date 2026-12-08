[System.Serializable]
public class EnemyStat : CharacterStat
{
    public float chaseRange;
    public float attackRange;
    public float speed;
    public int dropMoney;
    public string enemyName;
    public int defense; // 받는 데미지에서 고정으로 깎는 값
}

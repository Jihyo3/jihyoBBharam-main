using UnityEngine;

public class GameManager : Singleton<GameManager>
{
    public const int StartGold = 100;

    private int gold = StartGold;

    public int GOLD
    {
        get { return gold; }
        set { gold = value; }
    }

    public Player Player { get; set; }

    public ObjectPool ObjectPool { get; private set; }

    private int stageIndex = 0;
    public int STAGE
    {
        get { return stageIndex; }
        set { stageIndex = value; }
    }

    protected override void Awake()
    {
        base.Awake();

        ObjectPool = GetComponent<ObjectPool>();
    }

    public void UseGold(int amount)
    {
        gold -= amount;
    }

    // 새 게임/불러오기 전에 진행 상황 초기화 (GameManager는 씬이 바뀌어도 유지되므로)
    public void ResetProgress()
    {
        gold = StartGold;
        stageIndex = 0;
    }
}

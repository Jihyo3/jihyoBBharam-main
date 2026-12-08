using UnityEngine;

// 처음 겪는 순간에 한 번만 뜨는 도움말 (슬롯마다 본 것을 저장해서 다시 뜨지 않음)
// 사용법: GameTips.Show("stamina", "스태미나가 부족해요!");
public static class GameTips
{
    private const float minTipDuration = 5f; // 도움말은 처음 보는 내용이라 일반 알림보다 넉넉하게

    public static void Show(string tipId, string message)
    {
        if (SaveSystem.TryMarkTipSeen(tipId))
            GamePopup.Show(message, Mathf.Max(minTipDuration, GamePopup.GetReadingTime(message)));
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class WarpZone : MonoBehaviour
{
    [SerializeField] string sceneName;

    Vector2 playerPos = new Vector2(-2.4f, -3.3f);

    // 닫혀 있을 때는 이동하지 않고 맵 끝을 막는 벽 역할만 함
    public bool IsOpen { get; private set; } = true;

    public void SetOpen(bool open)
    {
        IsOpen = open;
    }

    private bool isWarping = false;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryWarp(collision);
    }

    // 닫혀 있을 때 벽에 붙어 있다가 포탈이 열리면 바로 이동되도록
    private void OnCollisionStay2D(Collision2D collision)
    {
        TryWarp(collision);
    }

    private void TryWarp(Collision2D collision)
    {
        if (!IsOpen || isWarping)
            return;

        if (collision.gameObject.CompareTag("Player"))
        {
            isWarping = true;

            AudioManager.instance?.PlaySFX("Warp");

            if ("MainScene" == sceneName)
                ++GameManager.Instance.STAGE;

            if (null != GameManager.Instance.Player)
                GameManager.Instance.Player.transform.position = playerPos;

            SceneManager.LoadScene(sceneName);
        }
    }
}

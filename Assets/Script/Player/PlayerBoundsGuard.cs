using UnityEngine;
using UnityEngine.SceneManagement;

// 플레이어가 지형 밖으로 떨어지거나 맵을 벗어나면 마지막으로 서 있던 위치로 되돌림
// 각 씬의 카메라 경계(CameraBorder) 영역을 맵 범위로 사용
public class PlayerBoundsGuard : MonoBehaviour
{
    [SerializeField] private string boundsObjectName = "CameraBorder";
    [SerializeField] private float outsideMargin = 1f;      // 경계에서 이만큼 벗어나면 복귀
    [SerializeField] private float groundedVelocityY = 0.05f; // 이보다 세로 속도가 작으면 서 있는 것으로 판단

    private Rigidbody2D rb;
    private Bounds bounds;
    private bool hasBounds = false;
    private Vector2 lastSafePosition;
    private bool hasSafePosition = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        FindBounds();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        FindBounds();
        hasSafePosition = false;
    }

    private void FindBounds()
    {
        hasBounds = false;

        GameObject boundsObject = GameObject.Find(boundsObjectName);
        if (null == boundsObject)
            return;

        Collider2D boundsCollider = boundsObject.GetComponent<Collider2D>();
        if (null == boundsCollider || Vector3.zero == boundsCollider.bounds.size)
            return;

        bounds = boundsCollider.bounds;
        hasBounds = true;
    }

    private void FixedUpdate()
    {
        if (!hasBounds || null == rb)
            return;

        Vector2 position = rb.position;

        bool isOutside = (position.y < bounds.min.y - outsideMargin)
                      || (position.x < bounds.min.x - outsideMargin)
                      || (position.x > bounds.max.x + outsideMargin);

        if (isOutside)
        {
            ReturnToSafePosition();
            return;
        }

        // 경계 안에서 바닥에 서 있을 때의 위치를 기억
        bool isInside = (bounds.min.x < position.x) && (position.x < bounds.max.x) && (bounds.min.y < position.y);
        if (isInside && Mathf.Abs(rb.linearVelocity.y) < groundedVelocityY)
        {
            lastSafePosition = position;
            hasSafePosition = true;
        }
    }

    private void ReturnToSafePosition()
    {
        Vector2 target = hasSafePosition ? lastSafePosition : (Vector2)bounds.center;

        rb.linearVelocity = Vector2.zero;
        rb.position = target;
        transform.position = target;
    }
}

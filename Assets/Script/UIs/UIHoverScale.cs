using UnityEngine;
using UnityEngine.EventSystems;

// 마우스를 올리면 살짝 커지는 버튼 효과 (일시정지 중에도 동작하도록 unscaled 시간 사용)
public class UIHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public float hoverScale = 1.06f;
    public float speed = 12f;

    private float targetScale = 1f;

    public void OnPointerEnter(PointerEventData eventData)
    {
        targetScale = hoverScale;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = 1f;
    }

    private void OnDisable()
    {
        targetScale = 1f;
        transform.localScale = Vector3.one;
    }

    private void Update()
    {
        float scale = Mathf.Lerp(transform.localScale.x, targetScale, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
        transform.localScale = Vector3.one * scale;
    }
}

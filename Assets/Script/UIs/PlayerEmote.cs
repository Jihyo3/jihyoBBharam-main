using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 상점에서 구매하면 캐릭터 머리 위에 귀여운 말풍선 이모티콘을 띄움 (약 6초)
// - 통통 튀며 나타나 은은하게 커졌다 작아졌다 하고, 끝날 때 서서히 사라짐
// - 카메라가 캐릭터를 따라 움직인 뒤에 위치를 계산하도록 실행 순서를 맨 뒤로 (이동 중 떨림 방지)
// - 상점 창보다는 아래, 캐릭터·지형보다는 위에 그려짐, 연달아 사면 새 이모티콘으로 바뀜
// - 이모지 글자는 게임 글꼴이 컬러로 그리지 못해서 아이콘은 도형으로 직접 그림
// 플레이어에 붙어서 씬이 바뀌어도 유지됨
[DefaultExecutionOrder(10000)]
public class PlayerEmote : MonoBehaviour
{
    public enum Emote
    {
        Heart,      // 체력
        Gun,        // 공격력 (캐릭터가 들고 있는 날개 달린 총)
        Shield,     // 방어력
        Bolt,       // 스태미나
        Orb,        // 차지샷
        Spread,     // 산탄 사격
        Sparkle     // 회피 반격
    }

    private const float showTime = 6f;        // 떠 있는 시간
    private const float popTime = 0.35f;      // 통통 튀며 나타나는 시간
    private const float fadeTime = 0.6f;      // 끝날 때 사라지는 시간
    private const float headOffset = 0.35f;   // 머리 위로 띄우는 높이 (월드 단위)

    private static readonly Vector2 bubbleSize = new Vector2(124f, 132f);
    private static readonly Color bubbleColor = new Color(1f, 0.99f, 0.96f, 0.97f);

    private static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

    private const int emoteSortingOrder = 4;      // 상점 창(5)보다 아래
    private const float cameraPlaneDistance = 1f; // 카메라 바로 앞 (월드의 캐릭터·지형보다 앞)

    private GameObject canvasRoot;
    private RectTransform canvasRect;
    private Canvas canvas;
    private RectTransform bubble;
    private CanvasGroup bubbleGroup;
    private RectTransform iconRoot;
    private TextMeshProUGUI label;
    private SpriteRenderer playerSprite;

    private float timer = 0f;
    private Vector2 followPosition;
    private bool hasFollowPosition = false;

    private const float followSharpness = 30f; // 클수록 바짝 따라감 (작은 떨림만 걸러낼 정도)
    private const float pulseScale = 0.06f;    // 커졌다 작아졌다 하는 정도
    private const float pulseSpeed = 3f;

    // 상점 구매 등에서 호출
    public static void ShowOn(Player player, Emote emote, string text)
    {
        if (null == player)
            return;

        PlayerEmote playerEmote = player.GetComponent<PlayerEmote>();
        if (null == playerEmote)
            playerEmote = player.gameObject.AddComponent<PlayerEmote>();

        playerEmote.Show(emote, text);
    }

    public void Show(Emote emote, string text)
    {
        if (null == canvasRoot)
            Build();

        // 아이콘 새로 그리기
        for (int i = iconRoot.childCount - 1; 0 <= i; --i)
            Destroy(iconRoot.GetChild(i).gameObject);
        BuildIcon(emote);

        label.text = text;
        timer = showTime;
        hasFollowPosition = false; // 새로 뜰 때는 머리 위 위치에서 바로 시작
        bubble.gameObject.SetActive(true);
    }

    #region UI
    private void Build()
    {
        playerSprite = GetComponentInChildren<SpriteRenderer>();

        // 상점 창(카메라 캔버스, 그리는 순서 5)보다 아래, 캐릭터·지형보다는 위에 그려지도록
        // 카메라 기준 캔버스로 바꾸고 그리는 순서 4 (카메라는 씬마다 바뀌어서 LateUpdate에서 다시 연결)
        canvasRoot = RuntimeUI.CreateCanvas("PlayerEmote", emoteSortingOrder);
        DontDestroyOnLoad(canvasRoot);
        canvasRect = (RectTransform)canvasRoot.transform;
        canvas = canvasRoot.GetComponent<Canvas>();
        AttachCamera();

        bubble = RuntimeUI.CreateRect("Bubble", canvasRect, Vector2.zero, bubbleSize);
        bubble.anchorMin = Vector2.zero;
        bubble.anchorMax = Vector2.zero;
        bubble.pivot = new Vector2(0.5f, 0f); // 말풍선 꼬리 끝이 머리 위를 가리키도록 아래 가운데 기준
        bubbleGroup = bubble.gameObject.AddComponent<CanvasGroup>();
        bubbleGroup.blocksRaycasts = false;
        bubbleGroup.interactable = false;

        // 말풍선 꼬리 (아래로 뾰족한 작은 마름모)
        Image tail = CreateImage("Tail", bubble, null, new Vector2(22f, 22f), bubbleColor);
        tail.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        tail.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        tail.rectTransform.anchoredPosition = new Vector2(0f, 18f);
        tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

        // 말풍선 몸통 (금색 테두리 + 크림색)
        RuntimeUI.RoundedBox body = RuntimeUI.CreateRoundedBox("Body", bubble, new Vector2(0f, 12f), new Vector2(bubbleSize.x, bubbleSize.y - 12f), UITheme.GoldBorder, bubbleColor, 3f);
        body.rect.anchorMin = new Vector2(0.5f, 0f);
        body.rect.anchorMax = new Vector2(0.5f, 0f);
        body.rect.pivot = new Vector2(0.5f, 0f);
        body.border.raycastTarget = false;

        iconRoot = RuntimeUI.CreateRect("Icon", body.rect, new Vector2(0f, 18f), new Vector2(68f, 68f));

        RectTransform labelRect = RuntimeUI.CreateRect("Label", body.rect, new Vector2(0f, 14f), new Vector2(bubbleSize.x - 14f, 28f));
        labelRect.anchorMin = new Vector2(0.5f, 0f);
        labelRect.anchorMax = new Vector2(0.5f, 0f);
        labelRect.pivot = new Vector2(0.5f, 0f);
        label = RuntimeUI.CreateText("Text", labelRect, string.Empty, 20f, TextAlignmentOptions.Center);
        RuntimeUI.SetOffsets(label.rectTransform, 0f, 0f);
        label.fontStyle = FontStyles.Bold;
        label.color = new Color(0.35f, 0.22f, 0.12f);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.fontSizeMin = 12f;

        bubble.gameObject.SetActive(false);
    }

    // 현재 씬의 카메라에 캔버스 연결 (카메라가 없으면 화면 맨 위 방식으로 임시 표시)
    private void AttachCamera()
    {
        Camera camera = Camera.main;
        if (null != camera)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = cameraPlaneDistance;
        }
        else
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        canvas.sortingOrder = emoteSortingOrder;
    }

    private static Image CreateImage(string name, Transform parent, Sprite sprite, Vector2 size, Color color)
    {
        RectTransform rect = RuntimeUI.CreateRect(name, parent, Vector2.zero, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // 아이콘 조각 (아이콘 영역 68x68 기준 위치/크기)
    private Image Part(Sprite sprite, Vector2 position, Vector2 size, Color color, float rotation = 0f)
    {
        Image image = CreateImage("Part", iconRoot, sprite, size, color);
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotation);
        return image;
    }
    #endregion

    #region 아이콘 그리기
    private void BuildIcon(Emote emote)
    {
        Color highlight = new Color(1f, 1f, 1f, 0.75f);

        switch (emote)
        {
            case Emote.Heart:
                Part(GetPolygon("heart", HeartPoints()), Vector2.zero, new Vector2(64f, 64f), new Color(1f, 0.38f, 0.5f));
                Part(RuntimeUI.GetCircleSprite(), new Vector2(-13f, 10f), new Vector2(12f, 12f), highlight);
                break;

            case Emote.Gun:
                Sprite gun = GetGunSprite();
                if (null != gun)
                {
                    // 캐릭터 무기 그림(총 부분만 잘라낸 것), 픽셀 그림 비율 그대로
                    Image gunImage = Part(gun, new Vector2(0f, 2f), new Vector2(68f, 46f), Color.white);
                    gunImage.preserveAspect = true;
                }
                else
                {
                    // 무기 그림을 못 찾으면 비슷한 색으로 그린 총 (분홍 총신 + 검은 몸체 + 손잡이)
                    Part(null, new Vector2(6f, 8f), new Vector2(44f, 12f), new Color(0.85f, 0.3f, 0.45f));
                    Part(null, new Vector2(6f, -1f), new Vector2(44f, 8f), new Color(0.15f, 0.15f, 0.18f));
                    Part(null, new Vector2(20f, -14f), new Vector2(12f, 20f), new Color(0.15f, 0.15f, 0.18f), -12f);
                    Part(GetPolygon("wing", new[] { new Vector2(0f, 1f), new Vector2(1f, 0.2f), new Vector2(0.55f, 0f), new Vector2(0.1f, 0.45f) }), new Vector2(-20f, 12f), new Vector2(24f, 24f), new Color(0.85f, 0.97f, 1f));
                }
                break;

            case Emote.Shield:
                Vector2[] shield = { new Vector2(0.12f, 0.86f), new Vector2(0.5f, 1f), new Vector2(0.88f, 0.86f), new Vector2(0.88f, 0.5f), new Vector2(0.5f, 0.02f), new Vector2(0.12f, 0.5f) };
                Part(GetPolygon("shield", shield), Vector2.zero, new Vector2(62f, 62f), UITheme.Gold);
                Part(GetPolygon("shield", shield), new Vector2(0f, 1f), new Vector2(50f, 50f), new Color(0.38f, 0.62f, 1f));
                Part(RuntimeUI.GetCircleSprite(), new Vector2(-9f, 9f), new Vector2(9f, 9f), highlight);
                break;

            case Emote.Bolt:
                Part(GetPolygon("bolt", new[] { new Vector2(0.62f, 1f), new Vector2(0.22f, 0.45f), new Vector2(0.48f, 0.45f), new Vector2(0.36f, 0f), new Vector2(0.8f, 0.58f), new Vector2(0.54f, 0.58f) }), Vector2.zero, new Vector2(62f, 62f), new Color(1f, 0.82f, 0.18f));
                break;

            case Emote.Orb:
                Part(RuntimeUI.GetSoftGlowSprite(), Vector2.zero, new Vector2(70f, 70f), new Color(0.4f, 0.9f, 1f, 0.8f));
                Part(RuntimeUI.GetCircleSprite(), Vector2.zero, new Vector2(38f, 38f), new Color(0.45f, 0.88f, 1f));
                Part(RuntimeUI.GetCircleSprite(), new Vector2(-7f, 7f), new Vector2(11f, 11f), highlight);
                break;

            case Emote.Spread:
                // 부채꼴로 퍼지는 탄 세 발
                for (int i = -1; i <= 1; ++i)
                {
                    float angle = i * 28f * Mathf.Deg2Rad;
                    Vector2 position = new Vector2(Mathf.Sin(angle) * 22f, Mathf.Cos(angle) * 22f - 12f);
                    Part(RuntimeUI.GetSoftGlowSprite(), position, new Vector2(30f, 30f), new Color(1f, 0.6f, 0.2f, 0.7f));
                    Part(RuntimeUI.GetCircleSprite(), position, new Vector2(15f, 15f), new Color(1f, 0.62f, 0.22f));
                }
                Part(RuntimeUI.GetCircleSprite(), new Vector2(0f, -14f), new Vector2(10f, 10f), new Color(0.55f, 0.35f, 0.2f));
                break;

            case Emote.Sparkle:
                Vector2[] star = { new Vector2(0.5f, 1f), new Vector2(0.6f, 0.6f), new Vector2(1f, 0.5f), new Vector2(0.6f, 0.4f), new Vector2(0.5f, 0f), new Vector2(0.4f, 0.4f), new Vector2(0f, 0.5f), new Vector2(0.4f, 0.6f) };
                Part(GetPolygon("star", star), Vector2.zero, new Vector2(60f, 60f), UITheme.Gold);
                Part(GetPolygon("star", star), new Vector2(20f, 18f), new Vector2(20f, 20f), new Color(1f, 0.95f, 0.6f));
                Part(GetPolygon("star", star), new Vector2(-20f, -16f), new Vector2(14f, 14f), new Color(1f, 0.95f, 0.6f));
                break;
        }
    }

    // 하트 곡선: x = 16 sin³t, y = 13 cos t - 5 cos 2t - 2 cos 3t - cos 4t
    private static Vector2[] HeartPoints()
    {
        const int count = 48;
        Vector2[] points = new Vector2[count];
        for (int i = 0; i < count; ++i)
        {
            float t = i / (float)count * Mathf.PI * 2f;
            float x = 16f * Mathf.Pow(Mathf.Sin(t), 3f);
            float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
            points[i] = new Vector2(0.5f + x / 36f, 0.5f + (y + 2f) / 36f);
        }
        return points;
    }

    // 캐릭터 무기 그림(AtkArm1, 128x128)에서 총이 그려진 부분만 잘라낸 스프라이트
    // 무기 그림이 오른쪽 아래에 작게 그려져 있어서 그대로 쓰면 말풍선 안에서 작고 치우쳐 보임
    private static readonly Rect gunArea = new Rect(42f, 21f, 69f, 46f); // 텍스처 왼쪽 아래 기준 픽셀
    private static Sprite gunSprite;

    private Sprite GetGunSprite()
    {
        if (null != gunSprite)
            return gunSprite;

        Player player = GetComponent<Player>();
        GameObject weapon = (null != player && null != player.controller) ? player.controller.Weapons : null;
        SpriteRenderer weaponRenderer = (null != weapon) ? weapon.GetComponentInChildren<SpriteRenderer>() : null;
        if (null == weaponRenderer || null == weaponRenderer.sprite)
            return null;

        Texture2D texture = weaponRenderer.sprite.texture;
        bool canCrop = null != texture && "AtkArm1" == texture.name && texture.width >= gunArea.xMax && texture.height >= gunArea.yMax;

        gunSprite = canCrop
            ? Sprite.Create(texture, gunArea, new Vector2(0.5f, 0.5f), weaponRenderer.sprite.pixelsPerUnit)
            : weaponRenderer.sprite;
        return gunSprite;
    }

    private static Sprite GetPolygon(string key, Vector2[] points)
    {
        if (!spriteCache.TryGetValue(key, out Sprite sprite) || null == sprite)
        {
            sprite = RuntimeUI.CreatePolygonSprite(64, points);
            spriteCache[key] = sprite;
        }
        return sprite;
    }
    #endregion

    private void LateUpdate()
    {
        if (null == bubble || !bubble.gameObject.activeSelf)
            return;

        timer -= Time.unscaledDeltaTime;
        if (0f >= timer)
        {
            bubble.gameObject.SetActive(false);
            return;
        }

        // 씬이 바뀌어 카메라가 달라졌으면 다시 연결
        Camera camera = Camera.main;
        if (null != camera && canvas.worldCamera != camera)
            AttachCamera();

        // 머리 위 화면 위치 따라가기
        if (null != camera && null != playerSprite)
        {
            Vector3 head = new Vector3(playerSprite.bounds.center.x, playerSprite.bounds.max.y + headOffset, 0f);
            Vector2 screen = camera.WorldToScreenPoint(head);
            Camera uiCamera = (RenderMode.ScreenSpaceCamera == canvas.renderMode) ? canvas.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, uiCamera, out Vector2 local);

            // 캔버스 왼쪽 아래 기준 위치로 변환, 작은 떨림은 걸러내며 바짝 따라감
            Vector2 target = local + canvasRect.rect.size * 0.5f;
            followPosition = hasFollowPosition
                ? Vector2.Lerp(followPosition, target, 1f - Mathf.Exp(-followSharpness * Time.unscaledDeltaTime))
                : target;
            hasFollowPosition = true;
            bubble.anchoredPosition = followPosition;
        }

        float elapsed = showTime - timer;
        float time = Time.unscaledTime;

        // 통통 튀며 나타남 (살짝 크게 튀었다가 제자리, Ease Out Back)
        float pop = Mathf.Clamp01(elapsed / popTime);
        const float overshoot = 1.70158f;
        float popScale = 1f + (overshoot + 1f) * Mathf.Pow(pop - 1f, 3f) + overshoot * Mathf.Pow(pop - 1f, 2f);

        // 나타난 뒤에는 은은하게 커졌다 작아졌다 (좌우 흔들림·위아래 움직임 없음)
        float pulse = (pop < 1f) ? 1f : 1f + Mathf.Sin((elapsed - popTime) * pulseSpeed) * pulseScale;
        bubble.localRotation = Quaternion.identity;
        bubble.localScale = Vector3.one * (popScale * pulse);

        // 아이콘은 콩콩 뛰는 느낌으로 살짝 커졌다 작아짐
        iconRoot.localScale = Vector3.one * (1f + Mathf.Abs(Mathf.Sin(time * 4f)) * 0.08f);

        // 끝날 때 서서히 사라짐
        bubbleGroup.alpha = Mathf.Clamp01(timer / fadeTime);
    }

    private void OnDestroy()
    {
        // 타이틀로 돌아가며 플레이어가 사라질 때 함께 정리
        if (null != canvasRoot)
            Destroy(canvasRoot);
    }
}

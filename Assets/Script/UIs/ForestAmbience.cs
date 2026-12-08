using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 숲 배경을 "살아 있는 숲"처럼 꾸미는 연출 (이미지 에셋 없이 코드로 생성)
// 시작 화면과 게임 씬(로비/보스/마을)의 배경 캔버스에서 함께 사용
//
// 층 (뒤 → 앞):
//   배경 그림(+빛줄기) → [먼 층: 새 떼, 안개, 먼 반딧불이] → (시작 화면만) 배경 필터
//   → [가까운 층: 반딧불이, 나비, 떨어지는 잎] → (시작 화면만) 타이틀 효과
//
// 깊이감(시차):
//   - 시작 화면: 마우스를 움직이면 층마다 다른 양만큼 따라 움직임
//   - 게임 씬: 카메라가 움직이면 배경 그림은 맵 전체에 걸쳐 아주 천천히,
//             먼 층은 느리게, 가까운 층은 조금 빠르게 흘러감 (화면 끝을 넘으면 반대편에서 이어짐)
// 모든 효과는 클릭을 막지 않음
public class ForestAmbience : MonoBehaviour
{
    private enum Mode
    {
        Intro,
        Game
    }

    #region 설정
    [Header("Intro Parallax (마우스를 따라 움직이는 양, 픽셀)")]
    [SerializeField] private float backgroundParallax = 12f;
    [SerializeField] private float backLayerParallax = 22f;
    [SerializeField] private float frontLayerParallax = 42f;
    [SerializeField] private float titleParallax = 6f;

    [Header("Game Parallax")]
    [SerializeField] private float gameBackgroundScale = 1.12f;   // 배경을 확대해서 흐를 여유 확보
    [SerializeField] private float backLayerScroll = 0.25f;       // 카메라 이동 대비 먼 층이 흘러가는 비율
    [SerializeField] private float frontLayerScroll = 0.45f;      // 카메라 이동 대비 가까운 층이 흘러가는 비율

    [Header("Counts")]
    [SerializeField] private int backFireflyCount = 14;
    [SerializeField] private int frontFireflyCount = 12;
    [SerializeField] private int leafCount = 12;
    [SerializeField] private int butterflyCount = 3;

    private static readonly Color[] fireflyColors = { new Color(0.55f, 1f, 0.9f), new Color(0.85f, 1f, 0.55f) };
    private static readonly Color[] leafColors = { new Color(0.45f, 0.75f, 0.3f), new Color(0.6f, 0.85f, 0.35f), new Color(0.85f, 0.8f, 0.35f) };
    private static readonly Color[] butterflyColors = { new Color(0.6f, 0.85f, 1f), new Color(1f, 0.72f, 0.85f), new Color(1f, 0.9f, 0.55f) };
    private static readonly Color birdColor = new Color(0.08f, 0.1f, 0.1f, 0.6f);

    private const float wrapMargin = 80f; // 화면 밖 이만큼까지 갔다가 반대편으로 이어짐
    #endregion

    #region 내부 데이터
    private class Firefly
    {
        public RectTransform rect;
        public Image image;
        public Vector2 home;
        public float seed;
        public float maxAlpha;
        public float blinkSpeed;
        public bool isFront;
    }

    private class Leaf
    {
        public RectTransform rect;
        public float seed;
        public float fallSpeed;
        public float swayWidth;
        public float spin;
        public float startX;
        public float y;
    }

    private class Butterfly
    {
        public RectTransform rect;
        public RectTransform leftWing;
        public RectTransform rightWing;
        public float seed;
        public Vector2 lastPosition;
    }

    private class Bird
    {
        public RectTransform rect;
        public RectTransform leftWing;
        public RectTransform rightWing;
        public float seed;
    }

    private class Flock
    {
        public RectTransform rect;
        public List<Bird> birds = new List<Bird>();
        public float direction;
        public float speed;
    }

    private class Ray
    {
        public RectTransform rect;
        public Image image;
        public float baseAngle;
        public float baseAlpha;
        public float seed;
    }

    private class Fog
    {
        public RectTransform rect;
        public float x;
        public float y;
        public float speed;
    }

    private Mode mode;
    private RectTransform canvasRect;
    private RectTransform background;
    private RectTransform backLayer;
    private RectTransform frontLayer;
    private RectTransform title;
    private RectTransform titleShadow;
    private Image titleGlow;

    private Vector2 backgroundBasePosition;
    private Vector2 titleBasePosition;
    private Vector2 mouse;   // -1~1, 부드럽게 따라감

    // 게임 씬: 카메라와 맵 범위
    private Camera gameCamera;
    private float levelMinX;
    private float levelMaxX;
    private float startCameraX;
    private float backScroll;   // 먼 층이 흘러간 거리 (픽셀)
    private float frontScroll;  // 가까운 층이 흘러간 거리 (픽셀)

    private readonly List<Firefly> fireflies = new List<Firefly>();
    private readonly List<Leaf> leaves = new List<Leaf>();
    private readonly List<Butterfly> butterflies = new List<Butterfly>();
    private readonly List<Ray> rays = new List<Ray>();
    private readonly List<Fog> fogs = new List<Fog>();
    private Flock flock;
    private float nextFlockTime;

    private Sprite leafSprite;
    private Sprite raySprite;

    private float Width => canvasRect.rect.width;
    private float Height => canvasRect.rect.height;
    #endregion

    #region 붙이기
    // 시작 화면 캔버스 (배경 "BackGround", 덮개 "BackGroundFilter", 제목 "Title" 이름으로 찾음)
    public static void AttachToIntro(Canvas canvas)
    {
        if (null == canvas || null != canvas.GetComponent<ForestAmbience>())
            return;

        ForestAmbience ambience = canvas.gameObject.AddComponent<ForestAmbience>();
        ambience.mode = Mode.Intro;
        ambience.Build((RectTransform)canvas.transform);
    }

    // 게임 씬 배경 캔버스 ("BGCanvas" 안의 "BackGround")
    public static void AttachToGame(Canvas backgroundCanvas)
    {
        if (null == backgroundCanvas || null != backgroundCanvas.GetComponent<ForestAmbience>())
            return;

        ForestAmbience ambience = backgroundCanvas.gameObject.AddComponent<ForestAmbience>();
        ambience.mode = Mode.Game;
        // 게임 화면은 전투에 집중할 수 있도록 효과를 조금 줄임
        ambience.backFireflyCount = 12;
        ambience.frontFireflyCount = 8;
        ambience.leafCount = 8;
        ambience.butterflyCount = 2;
        ambience.Build((RectTransform)backgroundCanvas.transform);
    }
    #endregion

    private void Build(RectTransform canvasTransform)
    {
        canvasRect = canvasTransform;
        background = canvasRect.Find("BackGround") as RectTransform;
        RectTransform filter = (Mode.Intro == mode) ? canvasRect.Find("BackGroundFilter") as RectTransform : null;
        title = (Mode.Intro == mode) ? canvasRect.Find("Title") as RectTransform : null;

        leafSprite = CreateLeafSprite();
        raySprite = CreateRaySprite();

        // 배경은 움직여도 가장자리가 보이지 않게 확대
        if (null != background)
        {
            background.localScale = Vector3.one * ((Mode.Game == mode) ? gameBackgroundScale : 1.05f);
            backgroundBasePosition = background.anchoredPosition;
        }

        if (Mode.Game == mode)
            SetupGameCamera();

        // 먼 층: 배경 바로 앞 / 가까운 층: (시작 화면) 어두운 덮개 바로 앞, (게임) 먼 층 바로 앞
        backLayer = CreateLayer("AmbienceBack", (null != background) ? background.GetSiblingIndex() + 1 : 0);
        frontLayer = CreateLayer("AmbienceFront", (null != filter) ? filter.GetSiblingIndex() + 1 : backLayer.GetSiblingIndex() + 1);

        BuildRays();
        BuildFog();
        for (int i = 0; i < backFireflyCount; ++i)
            fireflies.Add(CreateFirefly(backLayer, false, 0.55f, Random.Range(10f, 18f)));
        for (int i = 0; i < frontFireflyCount; ++i)
            fireflies.Add(CreateFirefly(frontLayer, true, 0.95f, Random.Range(16f, 28f)));
        for (int i = 0; i < butterflyCount; ++i)
            butterflies.Add(CreateButterfly(butterflyColors[i % butterflyColors.Length]));
        for (int i = 0; i < leafCount; ++i)
        {
            Leaf leaf = CreateLeaf();
            // 처음부터 화면 곳곳에 흩어져 있도록
            leaf.y = Random.Range(-Height * 0.5f, Height * 0.5f);
            leaves.Add(leaf);
        }

        if (Mode.Intro == mode)
            BuildTitleEffects();

        nextFlockTime = Time.unscaledTime + Random.Range(2f, 5f);
    }

    // 게임 씬: 카메라와 맵 좌우 범위(카메라 경계 "CameraBorder") 찾기
    private void SetupGameCamera()
    {
        Canvas canvas = canvasRect.GetComponent<Canvas>();
        gameCamera = (null != canvas && null != canvas.worldCamera) ? canvas.worldCamera : Camera.main;
        startCameraX = (null != gameCamera) ? gameCamera.transform.position.x : 0f;

        levelMinX = startCameraX - 20f;
        levelMaxX = startCameraX + 20f;

        GameObject border = GameObject.Find("CameraBorder");
        Collider2D borderCollider = (null != border) ? border.GetComponent<Collider2D>() : null;
        if (null != borderCollider && 0f < borderCollider.bounds.size.x)
        {
            levelMinX = borderCollider.bounds.min.x;
            levelMaxX = borderCollider.bounds.max.x;
        }
    }

    private RectTransform CreateLayer(string name, int siblingIndex)
    {
        RectTransform layer = RuntimeUI.CreateRect(name, canvasRect, Vector2.zero, Vector2.zero);
        layer.anchorMin = Vector2.zero;
        layer.anchorMax = Vector2.one;
        layer.offsetMin = Vector2.zero;
        layer.offsetMax = Vector2.zero;
        layer.SetSiblingIndex(siblingIndex);
        return layer;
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

    // 화면 좌우 끝을 넘으면 반대편으로 이어지도록 (시차로 흘러가는 효과용)
    private float WrapX(float x)
    {
        float span = Width + wrapMargin * 2f;
        return Mathf.Repeat(x + span * 0.5f, span) - span * 0.5f;
    }

    #region 도형
    // 잎: 양 끝이 뾰족한 렌즈 모양
    private static Sprite CreateLeafSprite()
    {
        return RuntimeUI.CreateShapeSprite(32, 16, (u, v) =>
        {
            float halfHeight = 0.5f * Mathf.Sin(u * Mathf.PI);
            float edge = (halfHeight - Mathf.Abs(v - 0.5f)) * 16f;
            return edge + 0.5f;
        });
    }

    // 빛줄기: 가운데가 밝고 양옆으로 흐려지며, 아래로 갈수록 사라짐 (위쪽 끝도 부드럽게)
    private static Sprite CreateRaySprite()
    {
        return RuntimeUI.CreateShapeSprite(32, 256, (u, v) =>
        {
            float across = (u - 0.5f) / 0.22f;
            float side = Mathf.Exp(-across * across);
            float fromTop = 1f - v;
            float length = Mathf.Pow(1f - fromTop, 1.5f) * Mathf.Clamp01(fromTop * 10f);
            return side * length;
        });
    }
    #endregion

    #region 생성
    // 빛줄기: 배경 가운데 위쪽 밝은 곳에서 비스듬히 내려오는 햇살 3줄기
    // 배경 그림에 붙여서 배경과 함께 움직임 (배경의 밝은 곳에서 벗어나지 않도록)
    private void BuildRays()
    {
        Transform parent = (null != background) ? (Transform)background : backLayer;
        float[] xs = { -120f, 40f, 190f };
        float[] widths = { 150f, 110f, 170f };
        float[] angles = { -16f, -22f, -28f };

        for (int i = 0; i < xs.Length; ++i)
        {
            Ray ray = new Ray();
            ray.image = CreateImage("LightRay", parent, raySprite, new Vector2(widths[i], Height * 1.1f), Color.clear);
            ray.rect = ray.image.rectTransform;
            ray.rect.pivot = new Vector2(0.5f, 1f);
            ray.rect.anchoredPosition = new Vector2(xs[i], Height * 0.55f);
            ray.baseAngle = angles[i];
            ray.baseAlpha = Random.Range(0.07f, 0.11f);
            ray.seed = Random.Range(0f, 100f);
            rays.Add(ray);
        }
    }

    // 안개: 아래쪽에 넓고 옅은 안개 덩어리가 천천히 옆으로 흘러감
    private void BuildFog()
    {
        for (int i = 0; i < 3; ++i)
        {
            Fog fog = new Fog();
            Image image = CreateImage("Fog", backLayer, RuntimeUI.GetSoftGlowSprite(), new Vector2(1200f, 280f), new Color(0.78f, 0.92f, 0.88f, 0.13f));
            fog.rect = image.rectTransform;
            fog.x = -Width * 0.6f + i * Width * 0.6f;
            fog.y = -Height * 0.33f + i * 35f;
            fog.speed = Random.Range(10f, 18f) * ((0 == i % 2) ? 1f : -1f);
            fogs.Add(fog);
        }
    }

    private Firefly CreateFirefly(RectTransform layer, bool isFront, float maxAlpha, float size)
    {
        Firefly firefly = new Firefly();
        Color color = fireflyColors[Random.Range(0, fireflyColors.Length)];
        firefly.image = CreateImage("Firefly", layer, RuntimeUI.GetSoftGlowSprite(), Vector2.one * size, color);
        firefly.rect = firefly.image.rectTransform;
        // 화면 아래쪽 70% 영역에 흩어져 떠다님
        firefly.home = new Vector2(Random.Range(-0.5f, 0.5f) * Width, Random.Range(-0.45f, 0.2f) * Height);
        firefly.seed = Random.Range(0f, 100f);
        firefly.maxAlpha = maxAlpha;
        firefly.blinkSpeed = Random.Range(0.8f, 1.8f);
        firefly.isFront = isFront;
        return firefly;
    }

    private Leaf CreateLeaf()
    {
        Leaf leaf = new Leaf();
        Color color = leafColors[Random.Range(0, leafColors.Length)];
        color.a = 0.9f;
        float size = Random.Range(18f, 30f);
        leaf.rect = CreateImage("Leaf", frontLayer, leafSprite, new Vector2(size, size * 0.5f), color).rectTransform;
        ResetLeaf(leaf);
        return leaf;
    }

    private void ResetLeaf(Leaf leaf)
    {
        leaf.seed = Random.Range(0f, 100f);
        leaf.fallSpeed = Random.Range(28f, 55f);
        leaf.swayWidth = Random.Range(25f, 60f);
        leaf.spin = Random.Range(-90f, 90f);
        leaf.startX = Random.Range(-0.5f, 0.5f) * Width;
        leaf.y = Height * 0.5f + 30f;
    }

    // 나비: 몸통 + 양쪽 날개(동그란 날개 위아래 두 장) → 날개를 접었다 폈다 하며 팔랑임
    private Butterfly CreateButterfly(Color color)
    {
        Butterfly butterfly = new Butterfly();
        butterfly.rect = RuntimeUI.CreateRect("Butterfly", frontLayer, Vector2.zero, new Vector2(30f, 24f));
        butterfly.seed = Random.Range(0f, 100f);

        butterfly.leftWing = CreateWing(butterfly.rect, "LeftWing", new Vector2(1f, 0.5f), color);
        butterfly.rightWing = CreateWing(butterfly.rect, "RightWing", new Vector2(0f, 0.5f), color);

        Image body = CreateImage("Body", butterfly.rect, null, new Vector2(3f, 12f), new Color(0.15f, 0.12f, 0.1f, 1f));
        body.rectTransform.anchoredPosition = Vector2.zero;

        return butterfly;
    }

    private static RectTransform CreateWing(RectTransform parent, string name, Vector2 pivot, Color color)
    {
        RectTransform wing = RuntimeUI.CreateRect(name, parent, Vector2.zero, new Vector2(13f, 22f));
        wing.pivot = pivot;
        wing.anchoredPosition = Vector2.zero;

        // 날개 조각은 날개 영역 가운데 기준 (큰 원은 위, 작은 원은 아래에서 몸통 쪽으로 살짝)
        float towardBody = (pivot.x > 0.5f) ? 1f : -1f;
        Image upper = CreateImage("Upper", wing, RuntimeUI.GetCircleSprite(), new Vector2(13f, 13f), color);
        upper.rectTransform.anchoredPosition = new Vector2(0f, 4f);
        Color lowerColor = color * 0.85f;
        lowerColor.a = 1f;
        Image lower = CreateImage("Lower", wing, RuntimeUI.GetCircleSprite(), new Vector2(9f, 9f), lowerColor);
        lower.rectTransform.anchoredPosition = new Vector2(towardBody * 2f, -5f);
        return wing;
    }

    // 새 떼: 멀리 하늘을 V자 대형으로 가로지름 (먼 층이라 어둡고 작게)
    private void SpawnFlock()
    {
        flock = new Flock();
        flock.direction = (0.5f > Random.value) ? 1f : -1f;
        flock.speed = Random.Range(110f, 160f);
        flock.rect = RuntimeUI.CreateRect("Flock", backLayer, new Vector2(-flock.direction * (Width * 0.5f + 150f), Random.Range(0.18f, 0.38f) * Height), Vector2.one * 10f);

        int count = Random.Range(3, 6);
        for (int i = 0; i < count; ++i)
        {
            Bird bird = new Bird();
            bird.seed = Random.Range(0f, 100f);
            bird.rect = RuntimeUI.CreateRect("Bird", flock.rect, Vector2.zero, Vector2.one * 4f);

            // V자 대형 (앞장선 새 뒤로 양옆에 줄지어)
            int rank = (i + 1) / 2;
            float side = (0 == i % 2) ? 1f : -1f;
            bird.rect.anchoredPosition = new Vector2(-flock.direction * rank * 26f, side * rank * 16f);
            bird.rect.localScale = Vector3.one * Random.Range(0.8f, 1.1f);

            bird.leftWing = CreateImage("LeftWing", bird.rect, null, new Vector2(15f, 2.6f), birdColor).rectTransform;
            bird.leftWing.pivot = new Vector2(1f, 0.5f);
            bird.leftWing.anchoredPosition = Vector2.zero;
            bird.rightWing = CreateImage("RightWing", bird.rect, null, new Vector2(15f, 2.6f), birdColor).rectTransform;
            bird.rightWing.pivot = new Vector2(0f, 0.5f);
            bird.rightWing.anchoredPosition = Vector2.zero;

            flock.birds.Add(bird);
        }
    }

    // 타이틀 (시작 화면만): 뒤쪽 빛 + 그림자 (마우스를 따라 그림자가 반대로 움직여 떠 있는 느낌)
    private void BuildTitleEffects()
    {
        if (null == title)
            return;

        titleBasePosition = title.anchoredPosition;
        Image titleImage = title.GetComponent<Image>();

        // 제목 글자 영역(화면 가운데보다 약 120 위) 뒤의 은은한 분홍빛
        titleGlow = CreateImage("TitleGlow", canvasRect, RuntimeUI.GetSoftGlowSprite(), new Vector2(980f, 420f), new Color(1f, 0.75f, 0.85f, 0f));
        titleGlow.rectTransform.anchoredPosition = titleBasePosition + new Vector2(0f, 120f);
        titleGlow.rectTransform.SetSiblingIndex(title.GetSiblingIndex());

        // 그림자: 같은 그림을 어둡게, 살짝 아래 오른쪽에
        if (null != titleImage)
        {
            Image shadow = CreateImage("TitleShadow", canvasRect, titleImage.sprite, title.sizeDelta, new Color(0.05f, 0.02f, 0.08f, 0.55f));
            titleShadow = shadow.rectTransform;
            titleShadow.anchorMin = title.anchorMin;
            titleShadow.anchorMax = title.anchorMax;
            titleShadow.pivot = title.pivot;
            titleShadow.SetSiblingIndex(title.GetSiblingIndex());
        }
    }
    #endregion

    private void Update()
    {
        if (null == canvasRect || null == backLayer || null == frontLayer)
            return;

        float time = Time.unscaledTime;
        float deltaTime = Time.unscaledDeltaTime;

        if (Mode.Intro == mode)
        {
            UpdateMouse(deltaTime);
            UpdateIntroParallax();
            UpdateTitle(time);
        }
        else
        {
            UpdateGameParallax();
        }

        UpdateRays(time);
        UpdateFog(deltaTime);
        UpdateFireflies(time);
        UpdateLeaves(time, deltaTime);
        UpdateButterflies(time);
        UpdateFlock(time, deltaTime);
    }

    #region 갱신
    private void UpdateMouse(float deltaTime)
    {
        Vector2 target = Vector2.zero;
        if (null != Mouse.current && 0 < Screen.width && 0 < Screen.height)
        {
            Vector2 position = Mouse.current.position.ReadValue();
            target = new Vector2(position.x / Screen.width * 2f - 1f, position.y / Screen.height * 2f - 1f);
            target = Vector2.ClampMagnitude(target, 1.4f);
        }

        mouse = Vector2.Lerp(mouse, target, 1f - Mathf.Exp(-3f * deltaTime));
    }

    // 시작 화면: 마우스 반대쪽으로 층마다 다른 양만큼 → 가까운 층일수록 많이 움직여 깊이감
    private void UpdateIntroParallax()
    {
        if (null != background)
            background.anchoredPosition = backgroundBasePosition - mouse * backgroundParallax;

        backLayer.anchoredPosition = -mouse * backLayerParallax;
        frontLayer.anchoredPosition = -mouse * frontLayerParallax;
    }

    // 게임 씬: 카메라 위치에 따라
    //  - 배경 그림: 맵 왼쪽 끝 → 오른쪽 끝을 가는 동안 확대해 둔 여유만큼만 반대로 흐름 (아주 먼 풍경)
    //  - 먼 층 / 가까운 층: 카메라 이동의 일부만큼 흘러감 (화면 끝을 넘으면 반대편에서 이어짐)
    private void UpdateGameParallax()
    {
        if (null == gameCamera)
            return;

        float cameraX = gameCamera.transform.position.x;

        if (null != background)
        {
            float margin = background.rect.width * (gameBackgroundScale - 1f) * 0.5f;
            float t = Mathf.InverseLerp(levelMinX, levelMaxX, cameraX);
            background.anchoredPosition = backgroundBasePosition + new Vector2(Mathf.Lerp(margin, -margin, t), 0f);
        }

        // 월드 1유닛이 캔버스에서 몇 픽셀인지 (화면 높이 = 카메라가 보는 세로 범위)
        float pixelsPerUnit = Height / Mathf.Max(0.01f, gameCamera.orthographicSize * 2f);
        float moved = (cameraX - startCameraX) * pixelsPerUnit;
        backScroll = moved * backLayerScroll;
        frontScroll = moved * frontLayerScroll;
    }

    private void UpdateRays(float time)
    {
        foreach (Ray ray in rays)
        {
            ray.rect.localRotation = Quaternion.Euler(0f, 0f, ray.baseAngle + Mathf.Sin(time * 0.25f + ray.seed) * 2.5f);
            ray.image.color = new Color(1f, 0.97f, 0.85f, ray.baseAlpha * (0.65f + 0.35f * Mathf.Sin(time * 0.6f + ray.seed)));
        }
    }

    private void UpdateFog(float deltaTime)
    {
        float limit = Width * 0.5f + 600f;
        float span = limit * 2f;
        foreach (Fog fog in fogs)
        {
            fog.x += fog.speed * deltaTime;
            float x = Mathf.Repeat(fog.x - backScroll + limit, span) - limit;
            fog.rect.anchoredPosition = new Vector2(x, fog.y);
        }
    }

    // 반딧불이: 집 주변을 느릿느릿 떠다니며 깜빡임
    private void UpdateFireflies(float time)
    {
        foreach (Firefly firefly in fireflies)
        {
            float nx = Mathf.PerlinNoise(firefly.seed, time * 0.12f) - 0.5f;
            float ny = Mathf.PerlinNoise(firefly.seed + 37f, time * 0.12f) - 0.5f;
            float scroll = firefly.isFront ? frontScroll : backScroll;
            firefly.rect.anchoredPosition = new Vector2(WrapX(firefly.home.x + nx * 260f - scroll), firefly.home.y + ny * 160f);

            float blink = 0.5f + 0.5f * Mathf.Sin(time * firefly.blinkSpeed + firefly.seed);
            Color color = firefly.image.color;
            color.a = firefly.maxAlpha * (0.15f + 0.85f * blink * blink * blink);
            firefly.image.color = color;
        }
    }

    // 잎: 흔들리며 떨어지고, 빙글 돌면서 뒤집히는 느낌 (아래로 사라지면 위에서 다시)
    private void UpdateLeaves(float time, float deltaTime)
    {
        foreach (Leaf leaf in leaves)
        {
            leaf.y -= leaf.fallSpeed * deltaTime;
            leaf.startX += 8f * deltaTime; // 바람에 살짝 오른쪽으로 밀림
            float x = leaf.startX + Mathf.Sin(time * 0.9f + leaf.seed) * leaf.swayWidth - frontScroll;
            leaf.rect.anchoredPosition = new Vector2(WrapX(x), leaf.y);

            leaf.rect.localRotation = Quaternion.Euler(0f, 0f, leaf.spin * Mathf.Sin(time * 0.7f + leaf.seed) + time * leaf.spin * 0.3f);
            leaf.rect.localScale = new Vector3(1f, Mathf.Sin(time * 2.2f + leaf.seed), 1f);

            if (leaf.y < -Height * 0.5f - 40f)
                ResetLeaf(leaf);
        }
    }

    // 나비: 화면 아래쪽 가운데 부근을 느릿느릿 떠다니며 날개를 팔랑임
    private void UpdateButterflies(float time)
    {
        foreach (Butterfly butterfly in butterflies)
        {
            float nx = Mathf.PerlinNoise(butterfly.seed, time * 0.07f) - 0.5f;
            float ny = Mathf.PerlinNoise(butterfly.seed + 53f, time * 0.09f) - 0.5f;
            Vector2 position = new Vector2(WrapX(nx * Width * 1.3f - frontScroll), -Height * 0.18f + ny * Height * 0.55f);
            position.y += Mathf.Sin(time * 3f + butterfly.seed) * 6f; // 날갯짓에 따라 오르락내리락
            butterfly.rect.anchoredPosition = position;

            // 날개 접었다 폈다
            float flap = 0.15f + 0.85f * Mathf.Abs(Mathf.Sin(time * 12f + butterfly.seed));
            butterfly.leftWing.localScale = new Vector3(flap, 1f, 1f);
            butterfly.rightWing.localScale = new Vector3(flap, 1f, 1f);

            // 날아가는 방향으로 살짝 기울임 (화면 끝에서 반대편으로 넘어갈 때는 무시)
            float velocityX = position.x - butterfly.lastPosition.x;
            if (Mathf.Abs(velocityX) < Width * 0.5f)
                butterfly.rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(-velocityX * 4f, -20f, 20f));
            butterfly.lastPosition = position;
        }
    }

    private void UpdateFlock(float time, float deltaTime)
    {
        if (null == flock)
        {
            if (time >= nextFlockTime)
                SpawnFlock();
            return;
        }

        if (null == flock.rect)
        {
            flock = null;
            return;
        }

        flock.rect.anchoredPosition += new Vector2(flock.direction * flock.speed * deltaTime, Mathf.Sin(time * 0.8f) * 6f * deltaTime);

        // 날갯짓: 양 날개를 위로 V자로 들었다 내림
        foreach (Bird bird in flock.birds)
        {
            float angle = 15f + 25f * Mathf.Sin(time * 9f + bird.seed);
            bird.leftWing.localRotation = Quaternion.Euler(0f, 0f, -angle);
            bird.rightWing.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // 화면을 다 지나가면 정리하고 다음 새 떼 예약
        if (Mathf.Abs(flock.rect.anchoredPosition.x) > Width * 0.5f + 300f)
        {
            Destroy(flock.rect.gameObject);
            flock = null;
            nextFlockTime = time + Random.Range(7f, 14f);
        }
    }

    // 타이틀: 천천히 떠오르내리고 아주 살짝 기울어짐 + 그림자는 마우스 반대쪽으로 + 뒤쪽 빛이 숨 쉬듯
    private void UpdateTitle(float time)
    {
        if (null == title)
            return;

        Vector2 bob = new Vector2(0f, Mathf.Sin(time * 1.1f) * 7f);
        title.anchoredPosition = titleBasePosition + bob + mouse * titleParallax;
        title.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 0.7f) * 0.8f);
        title.localScale = Vector3.one * (1f + Mathf.Sin(time * 1.1f + 0.5f) * 0.008f);

        if (null != titleShadow)
        {
            // 제목이 높이 뜰수록 그림자는 멀어지고, 마우스 반대쪽으로 비켜서 입체감
            titleShadow.anchoredPosition = titleBasePosition + new Vector2(8f, -12f - bob.y * 0.5f) - mouse * 10f;
            titleShadow.localRotation = title.localRotation;
            titleShadow.localScale = title.localScale;
        }

        if (null != titleGlow)
        {
            Color color = titleGlow.color;
            color.a = 0.14f + 0.08f * Mathf.Sin(time * 1.4f);
            titleGlow.color = color;
            titleGlow.rectTransform.anchoredPosition = titleBasePosition + new Vector2(0f, 120f) + bob + mouse * titleParallax;
        }
    }
    #endregion
}

using UnityEngine;

// 이미지 에셋 없이 코드로 만든 포탈 연출 (빛나는 타원 + 위로 올라가는 반짝이)
// WarpZone의 BoxCollider2D 크기에 맞춰 생성됨
// 사용법: PortalEffect.Open(warpZone.gameObject);
public class PortalEffect : MonoBehaviour
{
    private struct Spark
    {
        public Transform transform;
        public SpriteRenderer renderer;
        public float x;
        public float life;
        public float maxLife;
        public bool isGold;
    }

    private static Sprite glowSprite;

    [SerializeField] private Color outerColor = new Color(0.45f, 0.3f, 1f, 0.6f);
    [SerializeField] private Color innerColor = new Color(0.7f, 0.95f, 1f, 0.9f);
    [SerializeField] private Color sparkColor = new Color(0.85f, 0.95f, 1f, 1f);
    [SerializeField] private int sparkCount = 14;
    [SerializeField] private float openTime = 0.6f;
    [SerializeField] private float sizeMultiplier = 1.6f; // 충돌 영역 대비 보이는 크기 배율

    [Header("Gold Ring (포탈 빛과 하나로 어우러지는 금색 테두리)")]
    [SerializeField] private Color ringColor = new Color(0.98f, 0.78f, 0.32f, 1f);
    [SerializeField] private float ringColorBlend = 0.25f;                // 포탈 안쪽 빛 색으로 섞는 정도 (0 = 순수 금색)
    [SerializeField] private float ringThickness = 0.045f;                // 고리 중심선 굵기 (월드 단위)
    [SerializeField] private float ringGlowWidth = 0.16f;                 // 중심선 바깥으로 번지는 빛의 폭
    // 포탈 크기 대비 고리 크기: 바깥 보라색 빛(가로 1.8, 세로 1.15배)과 같은 타원 비율로,
    // 실제로 눈에 보이는 보라색 가장자리(약 52%)에 겹치도록 → 따로 떠 보이지 않고 포탈 테두리처럼 보임
    [SerializeField] private Vector2 ringScale = new Vector2(0.94f, 0.6f);
    [SerializeField] private float ringMinAlpha = 0.25f;                  // 가장 흐릴 때
    [SerializeField] private float ringMaxAlpha = 0.8f;                   // 가장 진할 때
    [SerializeField] private float ringPulse = 0.02f;                     // 포탈 빛과 같은 박자로 숨 쉬는 정도 (크기 비율)
    [SerializeField] private int goldSparkInterval = 3;                   // 반짝이 중 몇 개마다 하나를 금색으로

    private Transform root;
    private SpriteRenderer outer;
    private SpriteRenderer inner;
    private SpriteRenderer ring;
    private Color blendedRingColor;
    private float ringHalfHeight;
    private Spark[] sparks;
    private Vector2 size;
    private float openTimer;
    private bool isBuilt = false;

    public static PortalEffect Open(GameObject target)
    {
        PortalEffect portal = target.GetComponent<PortalEffect>();
        if (null == portal)
            portal = target.AddComponent<PortalEffect>();

        portal.Build();
        portal.openTimer = 0f;
        portal.root.localScale = Vector3.zero;

        return portal;
    }

    private void Build()
    {
        if (isBuilt)
            return;

        isBuilt = true;

        BoxCollider2D box = GetComponent<BoxCollider2D>();
        size = ((null != box) ? box.size : new Vector2(1f, 2f)) * sizeMultiplier;

        root = new GameObject("PortalVisual").transform;
        root.SetParent(transform, false);
        // 커진 만큼 위로 올려서 포탈 아래쪽이 바닥 아래로 내려가지 않도록 함
        Vector2 colliderSize = (null != box) ? box.size : new Vector2(1f, 2f);
        Vector2 colliderOffset = (null != box) ? box.offset : Vector2.zero;
        root.localPosition = colliderOffset + new Vector2(0f, (size.y - colliderSize.y) * 0.5f);

        // 다른 스프라이트와 같은 머티리얼/정렬 레이어를 써서 렌더 파이프라인과 맞춤
        Material material = null;
        int sortingLayerID = 0;
        int sortingOrder = 1;

        if (null != GameManager.Instance.Player)
        {
            SpriteRenderer playerRenderer = GameManager.Instance.Player.GetComponentInChildren<SpriteRenderer>();
            if (null != playerRenderer)
            {
                material = playerRenderer.sharedMaterial;
                sortingLayerID = playerRenderer.sortingLayerID;
                sortingOrder = playerRenderer.sortingOrder + 1;
            }
        }

        Vector2 ringSize = new Vector2(size.x * ringScale.x, size.y * ringScale.y);
        ringHalfHeight = ringSize.y * 0.5f;

        // 금색 고리 아래 끝이 캐릭터 발바닥(바닥 윗면)과 같은 높이에 오도록 포탈 전체를 맞춤
        float groundY;
        if (TryFindGroundY(box, out groundY))
        {
            Vector3 position = root.position;
            position.y = groundY + ringHalfHeight;
            root.position = position;
        }

        outer = CreateSprite("Outer", material, sortingLayerID, sortingOrder);
        inner = CreateSprite("Inner", material, sortingLayerID, sortingOrder + 1);

        // 금색 타원 고리: 가는 중심선 + 바깥으로 부드럽게 번지는 빛 (포탈 빛에 녹아들도록)
        // 색은 포탈 안쪽 빛 쪽으로 살짝 섞은 밝은 금색
        Color innerOpaque = innerColor;
        innerOpaque.a = 1f;
        blendedRingColor = Color.Lerp(ringColor, innerOpaque, ringColorBlend);

        ring = CreateSprite("GoldRing", material, sortingLayerID, sortingOrder + 2);
        ring.sprite = CreateRingSprite(ringSize, ringThickness, ringGlowWidth);
        ring.color = blendedRingColor;

        sparks = new Spark[sparkCount];
        for (int i = 0; i < sparkCount; ++i)
        {
            SpriteRenderer sparkRenderer = CreateSprite("Spark", material, sortingLayerID, sortingOrder + 3);
            sparks[i].transform = sparkRenderer.transform;
            sparks[i].renderer = sparkRenderer;
            // 일부 반짝이는 금색 → 포탈 빛과 금색 고리를 이어 줌
            sparks[i].isGold = (0 < goldSparkInterval) && (0 == i % goldSparkInterval);
            ResetSpark(ref sparks[i]);
            // 처음부터 고르게 퍼져 보이도록 시작 시점을 분산
            sparks[i].life = Random.Range(0f, sparks[i].maxLife);
        }
    }

    private SpriteRenderer CreateSprite(string name, Material material, int sortingLayerID, int sortingOrder)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(root, false);

        SpriteRenderer spriteRenderer = obj.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = GetGlowSprite();
        if (null != material)
            spriteRenderer.sharedMaterial = material;
        spriteRenderer.sortingLayerID = sortingLayerID;
        spriteRenderer.sortingOrder = sortingOrder;

        return spriteRenderer;
    }

    // 반짝이는 금색 고리 안쪽에서만 움직임 (고리 밖이나 바닥 아래로 나가지 않도록)
    private float SparkHalfWidth => size.x * ringScale.x * 0.35f;
    private float SparkHeight => ringHalfHeight * 2f * 0.9f;

    private void ResetSpark(ref Spark spark)
    {
        spark.x = Random.Range(-SparkHalfWidth, SparkHalfWidth);
        spark.life = 0f;
        spark.maxLife = Random.Range(0.8f, 1.6f);
    }

    private void Update()
    {
        // 플레이 중 스크립트가 다시 불러와지면(재컴파일) 일부 정보가 지워질 수 있어 그때는 건너뜀
        if (!isBuilt || null == root || null == outer || null == inner || null == ring || null == sparks)
            return;

        float deltaTime = Time.deltaTime;

        // 등장: 0에서 커지며 열림
        if (openTimer < openTime)
        {
            openTimer += deltaTime;
            float k = Mathf.Clamp01(openTimer / openTime);
            root.localScale = Vector3.one * (1f - Mathf.Pow(1f - k, 3f));
        }

        // 포탈 전체가 같은 박자로 숨 쉼: 크기는 sin(3t), 밝기는 sin(2t)
        float time = Time.time;
        float sizeBeat = Mathf.Sin(time * 3f);
        float glowBeat = Mathf.Sin(time * 2f);

        float pulse = 1f + sizeBeat * 0.06f;
        outer.transform.localScale = new Vector3(size.x * 1.8f * pulse, size.y * 1.15f * pulse, 1f);
        inner.transform.localScale = new Vector3(size.x * 0.9f, size.y * 0.85f, 1f);

        Color outerNow = outerColor;
        outerNow.a *= 0.8f + 0.2f * glowBeat;
        outer.color = outerNow;

        Color innerNow = innerColor;
        innerNow.a *= 0.85f + 0.15f * Mathf.Sin(time * 4f);
        inner.color = innerNow;

        // 금색 고리: 바깥 빛과 같은 박자로 밝아졌다 흐려짐 (보일 듯 말 듯)
        Color ringNow = blendedRingColor;
        ringNow.a *= Mathf.Lerp(ringMinAlpha, ringMaxAlpha, 0.5f + 0.5f * glowBeat);
        ring.color = ringNow;

        // 바깥 빛과 같은 박자로 살짝 커졌다 작아짐 (아래 끝은 바닥선에 고정)
        float ringPulseNow = 1f + sizeBeat * ringPulse;
        ring.transform.localScale = new Vector3(ringPulseNow, ringPulseNow, 1f);
        ring.transform.localPosition = new Vector3(0f, (ringPulseNow - 1f) * ringHalfHeight, 0f);

        // 아래에서 위로 올라가며 사라지는 반짝이
        for (int i = 0; i < sparks.Length; ++i)
        {
            sparks[i].life += deltaTime;
            if (sparks[i].life >= sparks[i].maxLife)
                ResetSpark(ref sparks[i]);

            float t = sparks[i].life / sparks[i].maxLife;
            float wobble = Mathf.Sin((Time.time + i) * 5f) * 0.05f;

            sparks[i].transform.localPosition = new Vector3(sparks[i].x + wobble, (t - 0.5f) * SparkHeight, 0f);
            sparks[i].transform.localScale = Vector3.one * 0.15f * (1f - t * 0.5f);

            Color color = sparks[i].isGold ? blendedRingColor : sparkColor;
            color.a *= Mathf.Sin(t * Mathf.PI);
            sparks[i].renderer.color = color;
        }
    }

    // 포탈 아래 바닥 윗면 높이 찾기: 포탈 위쪽에서 아래로 광선을 쏴서 처음 닿는 지형
    // (포탈 자신의 충돌 영역, 트리거, 플레이어는 제외 / 못 찾으면 플레이어 발바닥 높이 사용)
    private bool TryFindGroundY(BoxCollider2D box, out float groundY)
    {
        Vector2 origin = (null != box) ? new Vector2(box.bounds.center.x, box.bounds.max.y) : (Vector2)transform.position;
        Player player = GameManager.Instance.Player;

        foreach (RaycastHit2D hit in Physics2D.RaycastAll(origin, Vector2.down, 20f))
        {
            Collider2D other = hit.collider;
            if (null == other || other.isTrigger || other == box)
                continue;
            if (null != player && other.transform.IsChildOf(player.transform))
                continue;
            if (other.transform.IsChildOf(transform))
                continue;
            // 포탈 근처에 쓰러진 보스 시체를 바닥으로 잘못 잡지 않도록
            if (null != other.GetComponentInParent<Enemy>())
                continue;

            groundY = hit.point.y;
            return true;
        }

        if (null != player)
        {
            Collider2D playerCollider = player.GetComponent<Collider2D>();
            if (null != playerCollider)
            {
                groundY = playerCollider.bounds.min.y;
                return true;
            }
        }

        groundY = 0f;
        return false;
    }

    // 포탈 크기에 맞는 타원 고리 스프라이트 생성
    // 원을 늘려서 쓰면 위아래만 두꺼워지므로, 타원 모양 그대로 그려서 어느 쪽이든 굵기가 같게 함
    // 가는 중심선 + 양쪽으로 부드럽게 번지는 빛 (포탈 빛에 자연스럽게 녹아들도록)
    // worldSize는 타원(중심선) 크기, 번지는 빛이 잘리지 않도록 이미지 둘레에 여백을 둠
    private static Sprite CreateRingSprite(Vector2 worldSize, float worldThickness, float worldGlowWidth)
    {
        float margin = worldGlowWidth * 1.5f;
        Vector2 textureWorldSize = worldSize + Vector2.one * (margin * 2f);

        const int textureWidth = 160;
        float pixelsPerUnit = textureWidth / textureWorldSize.x;
        int textureHeight = Mathf.Clamp(Mathf.RoundToInt(textureWorldSize.y * pixelsPerUnit), 16, 640);

        float thickness = worldThickness * pixelsPerUnit;
        float glowWidth = Mathf.Max(1f, worldGlowWidth * pixelsPerUnit);
        float a = worldSize.x * 0.5f * pixelsPerUnit;   // 가로 반지름
        float b = worldSize.y * 0.5f * pixelsPerUnit;   // 세로 반지름

        Texture2D texture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        for (int py = 0; py < textureHeight; ++py)
        {
            for (int px = 0; px < textureWidth; ++px)
            {
                float x = px + 0.5f - textureWidth * 0.5f;
                float y = py + 0.5f - textureHeight * 0.5f;

                // 타원 위 점까지의 거리 근사값 = f / |∇f|  (f = (x/a)² + (y/b)² - 1)
                float f = (x * x) / (a * a) + (y * y) / (b * b) - 1f;
                float gx = 2f * x / (a * a);
                float gy = 2f * y / (b * b);
                float gradient = Mathf.Max(0.0001f, Mathf.Sqrt(gx * gx + gy * gy));
                float distance = Mathf.Abs(f) / gradient;

                // 중심선: 굵기 안쪽은 불투명, 가장자리 1픽셀은 부드럽게
                float core = Mathf.Clamp01(thickness * 0.5f - distance + 0.5f);
                // 번지는 빛: 중심선에서 멀어질수록 부드럽게 사라짐
                float glowRatio = distance / (glowWidth * 0.5f);
                float glow = 0.45f * Mathf.Exp(-glowRatio * glowRatio);

                texture.SetPixel(px, py, new Color(1f, 1f, 1f, Mathf.Max(core, glow)));
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, textureWidth, textureHeight), new Vector2(0.5f, 0.5f), pixelsPerUnit);
    }

    // 가운데가 밝고 가장자리로 갈수록 투명해지는 원형 스프라이트를 코드로 생성
    private static Sprite GetGlowSprite()
    {
        if (null != glowSprite)
            return glowSprite;

        const int textureSize = 64;
        Texture2D texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        Vector2 center = new Vector2((textureSize - 1) * 0.5f, (textureSize - 1) * 0.5f);
        float radius = textureSize * 0.5f;

        for (int y = 0; y < textureSize; ++y)
        {
            for (int x = 0; x < textureSize; ++x)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center) / radius;
                float alpha = Mathf.Clamp01(1f - distance);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
            }
        }

        texture.Apply();

        // pixelsPerUnit = 텍스처 크기 → 1 x 1 유닛 크기의 스프라이트
        glowSprite = Sprite.Create(texture, new Rect(0f, 0f, textureSize, textureSize), new Vector2(0.5f, 0.5f), textureSize);
        return glowSprite;
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// 코드로 UI를 만들 때 쓰는 공용 함수 모음 (슬롯 선택창, ESC 메뉴)
public static class RuntimeUI
{
    private const int shapeTextureSize = 64;
    private const int roundedRadius = 16;

    private static Sprite roundedSprite;
    private static Sprite circleSprite;

    // 둥근 모서리 사각형 (Image.type = Sliced 로 쓰면 크기와 상관없이 모서리 유지)
    public static Sprite GetRoundedSprite()
    {
        if (null == roundedSprite)
        {
            Texture2D texture = CreateShapeTexture((x, y) =>
            {
                // 가장 가까운 모서리 원 중심까지의 거리로 둥근 모서리 계산
                float cx = Mathf.Clamp(x, roundedRadius, shapeTextureSize - roundedRadius);
                float cy = Mathf.Clamp(y, roundedRadius, shapeTextureSize - roundedRadius);
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                return Mathf.Clamp01(roundedRadius - distance);
            });

            Vector4 border = new Vector4(roundedRadius, roundedRadius, roundedRadius, roundedRadius);
            roundedSprite = Sprite.Create(texture, new Rect(0f, 0f, shapeTextureSize, shapeTextureSize), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        return roundedSprite;
    }

    // 원
    public static Sprite GetCircleSprite()
    {
        if (null == circleSprite)
        {
            float radius = shapeTextureSize * 0.5f;
            Texture2D texture = CreateShapeTexture((x, y) =>
                Mathf.Clamp01(radius - Vector2.Distance(new Vector2(x, y), new Vector2(radius, radius))));

            circleSprite = Sprite.Create(texture, new Rect(0f, 0f, shapeTextureSize, shapeTextureSize), new Vector2(0.5f, 0.5f), 100f);
        }

        return circleSprite;
    }

    private static Sprite softGlowSprite;

    // 가운데가 밝고 바깥으로 부드럽게 사라지는 빛 (버튼 뒤 후광 등)
    public static Sprite GetSoftGlowSprite()
    {
        if (null == softGlowSprite)
        {
            float radius = shapeTextureSize * 0.5f;
            Texture2D texture = CreateShapeTexture((x, y) =>
            {
                float t = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(radius, radius)) / radius);
                return t * t;
            });

            softGlowSprite = Sprite.Create(texture, new Rect(0f, 0f, shapeTextureSize, shapeTextureSize), new Vector2(0.5f, 0.5f), 100f);
        }

        return softGlowSprite;
    }

    // 꼭짓점(0~1 좌표, 순서대로 이은 다각형)으로 흰색 도형 스프라이트 생성 (하트, 방패, 번개 등)
    // 한 픽셀을 3x3으로 나눠 검사해서 가장자리를 부드럽게
    public static Sprite CreatePolygonSprite(int size, Vector2[] points)
    {
        const int samples = 3;
        return CreateShapeSprite(size, size, (u, v) =>
        {
            float pixel = 1f / size;
            int inside = 0;
            for (int sy = 0; sy < samples; ++sy)
            {
                for (int sx = 0; sx < samples; ++sx)
                {
                    float x = u + ((sx + 0.5f) / samples - 0.5f) * pixel;
                    float y = v + ((sy + 0.5f) / samples - 0.5f) * pixel;
                    if (IsInsidePolygon(points, x, y))
                        ++inside;
                }
            }
            return inside / (float)(samples * samples);
        });
    }

    private static bool IsInsidePolygon(Vector2[] points, float x, float y)
    {
        bool inside = false;
        for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
        {
            Vector2 a = points[i];
            Vector2 b = points[j];
            if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x)
                inside = !inside;
        }
        return inside;
    }

    // 원하는 크기의 흰색 도형 스프라이트 (u, v = 0~1 좌표 → 알파값 0~1)
    public static Sprite CreateShapeSprite(int width, int height, System.Func<float, float, float> alphaAt)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < height; ++y)
        {
            for (int x = 0; x < width; ++x)
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alphaAt((x + 0.5f) / width, (y + 0.5f) / height))));
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
    }

    // 픽셀 중심 좌표 → 알파값(0~1) 함수로 흰색 도형 텍스처 생성 (가장자리는 부드럽게)
    private static Texture2D CreateShapeTexture(System.Func<float, float, float> alphaAt)
    {
        Texture2D texture = new Texture2D(shapeTextureSize, shapeTextureSize, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < shapeTextureSize; ++y)
        {
            for (int x = 0; x < shapeTextureSize; ++x)
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alphaAt(x + 0.5f, y + 0.5f)));
        }

        texture.Apply();
        return texture;
    }

    // 둥근 모서리 이미지 설정 (cornerScale이 클수록 모서리가 작아짐)
    public static void MakeRounded(Image image, float cornerScale = 1f)
    {
        image.sprite = GetRoundedSprite();
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = cornerScale;
    }

    #region 배치 도우미
    public static RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    // 부모의 왼쪽 위 모서리 기준으로 배치 (현재 anchoredPosition 유지)
    public static void SetTopLeft(RectTransform rect)
    {
        Vector2 position = rect.anchoredPosition;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
    }

    // 부모를 꽉 채우되 inset만큼 안쪽으로 들어간 이미지 (테두리 표현용)
    public static Image CreateStretchImage(string name, Transform parent, float inset)
    {
        RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.zero);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);

        Image image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    // CreateText의 기본 여백 대신 원하는 여백으로
    public static void SetOffsets(RectTransform rect, float horizontal, float vertical)
    {
        rect.offsetMin = new Vector2(horizontal, vertical);
        rect.offsetMax = new Vector2(-horizontal, -vertical);
    }
    #endregion

    // 둥근 테두리 박스: 바깥 이미지(테두리 색) + 안쪽 이미지(바탕색)
    public class RoundedBox
    {
        public RectTransform rect;
        public Image border;
        public Image fill;
    }

    public static RoundedBox CreateRoundedBox(string name, Transform parent, Vector2 position, Vector2 size, Color borderColor, Color fillColor, float borderWidth = 2f, float cornerScale = 1f)
    {
        RoundedBox box = new RoundedBox();
        box.rect = CreateRect(name, parent, position, size);

        box.border = box.rect.gameObject.AddComponent<Image>();
        MakeRounded(box.border, cornerScale);
        box.border.color = borderColor;

        box.fill = CreateStretchImage("Fill", box.rect, borderWidth);
        MakeRounded(box.fill, cornerScale);
        box.fill.color = fillColor;

        return box;
    }

    // 프리팹에 이미 있는 이미지에 둥근 테두리 스타일 입히기
    // 원래 이미지는 테두리 색으로 바꾸고, 그 안쪽(글자 뒤)에 바탕 이미지를 추가해서 돌려줌
    public static Image StyleBordered(Image image, Color borderColor, Color fillColor, float cornerScale = 1f, float borderWidth = 2f)
    {
        MakeRounded(image, cornerScale);
        image.color = borderColor;

        Image fill = CreateStretchImage("Fill", image.transform, borderWidth);
        MakeRounded(fill, cornerScale);
        fill.color = fillColor;
        fill.transform.SetAsFirstSibling();
        return fill;
    }

    // 프리팹 버튼을 새 스타일로: 색 변화 끄고 마우스를 올리면 살짝 커지게
    public static void StyleButtonHover(Button button, float hoverScale = 1.05f)
    {
        button.transition = Selectable.Transition.None;

        if (null == button.GetComponent<UIHoverScale>())
            button.gameObject.AddComponent<UIHoverScale>().hoverScale = hoverScale;
    }

    // 둥근 테두리 버튼 (마우스를 올리면 살짝 커짐)
    public static Button CreateRoundedButton(RoundedBox box, float hoverScale, UnityAction onClick)
    {
        Button button = box.rect.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = box.border;
        button.onClick.AddListener(() =>
        {
            AudioManager.instance?.PlaySFX("BtnSound");
            onClick?.Invoke();
        });

        UIHoverScale hover = box.rect.gameObject.AddComponent<UIHoverScale>();
        hover.hoverScale = hoverScale;
        return button;
    }

    // 화면 전체를 덮는 오버레이 캔버스 (버튼 클릭을 받도록 GraphicRaycaster 포함)
    public static GameObject CreateCanvas(string name, int sortingOrder)
    {
        GameObject root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        return root;
    }

    // 부모 전체를 덮는 이미지 (어두운 배경 등)
    public static Image CreateFullImage(string name, Transform parent, Color color, bool blockRaycast)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = obj.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = blockRaycast;
        return image;
    }

    // 부모 가운데 기준 위치/크기의 패널
    public static RectTransform CreatePanel(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = obj.GetComponent<Image>();
        image.color = color;
        return rect;
    }

    // 부모 영역을 꽉 채우는 한글 지원 텍스트
    public static TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize, TextAlignmentOptions alignment)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(16f, 4f);
        rect.offsetMax = new Vector2(-16f, -4f);

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset koreanFont = GamePopup.GetKoreanFont();
        if (null != koreanFont)
            tmp.font = koreanFont;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 16f;
        tmp.fontSizeMax = fontSize;
        tmp.color = Color.white;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }

    // 부모 가운데 기준 위치/크기의 버튼 (글자 포함)
    public static Button CreateButton(string name, Transform parent, string label, Vector2 position, Vector2 size, Color color, float fontSize, UnityAction onClick)
    {
        RectTransform rect = CreatePanel(name, parent, position, size, color);

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.onClick.AddListener(() =>
        {
            AudioManager.instance?.PlaySFX("BtnSound");
            onClick?.Invoke();
        });

        CreateText("Label", rect, label, fontSize, TextAlignmentOptions.Center);
        return button;
    }
}

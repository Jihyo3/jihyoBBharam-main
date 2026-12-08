using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 체력/스태미나바 왼쪽에 스킬 아이콘(K, L)과 회피 반격 준비 표시를 한 줄로 나열
// 보유한 스킬만 보이고, 쿨타임 동안은 어두운 덮개가 시계 방향으로 줄어듦
public class SkillHud : MonoBehaviour
{
    private class SkillIcon
    {
        public GameObject root;
        public Image icon;
        public Image cooldownCover;
    }

    private const float iconSize = 52f;
    private const float iconGap = 8f;

    private static Sprite whiteSprite;

    private PlayerSkills skills;
    private PlayerController controller;
    private readonly SkillIcon[] icons = new SkillIcon[(int)SkillType.COUNTEND];

    // anchoredPosition: 아이콘 줄의 오른쪽 끝 위치 (하단 가운데 기준) → 바 왼쪽에 붙여서 나열
    public static SkillHud Create(Transform parent, Vector2 anchoredPosition, PlayerController controller)
    {
        GameObject root = new GameObject("SkillHud", typeof(RectTransform));
        root.transform.SetParent(parent, false);

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2((iconSize + iconGap) * (int)SkillType.COUNTEND, iconSize);

        SkillHud hud = root.AddComponent<SkillHud>();
        hud.controller = controller;
        hud.skills = controller.Skills;
        hud.Build();

        return hud;
    }

    private void Build()
    {
        Sprite bulletSprite = null;
        if (null != controller.bulletPrefab)
        {
            SpriteRenderer bulletRenderer = controller.bulletPrefab.GetComponentInChildren<SpriteRenderer>();
            if (null != bulletRenderer)
                bulletSprite = bulletRenderer.sprite;
        }

        string[] keyLabels = { "K", "L", "C" };

        for (int i = 0; i < icons.Length; ++i)
        {
            SkillType type = (SkillType)i;
            SkillIcon skillIcon = new SkillIcon();

            // 배경 상자
            skillIcon.root = new GameObject(type + "Icon", typeof(RectTransform), typeof(Image));
            skillIcon.root.transform.SetParent(transform, false);
            // 줄의 오른쪽 끝 기준으로 배치 (위치는 Update에서 보유 스킬 수에 맞춰 다시 계산)
            RectTransform rect = skillIcon.root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(iconSize, iconSize);
            Image background = skillIcon.root.GetComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.6f);
            background.raycastTarget = false;

            // 스킬 그림 (총알 그림을 스킬 색으로)
            skillIcon.icon = CreateImage("Icon", skillIcon.root.transform, 6f);
            skillIcon.icon.sprite = bulletSprite;
            skillIcon.icon.preserveAspect = true;
            skillIcon.icon.color = PlayerSkills.GetColor(type);

            // 쿨타임 덮개 (원형으로 줄어듦)
            skillIcon.cooldownCover = CreateImage("Cooldown", skillIcon.root.transform, 0f);
            skillIcon.cooldownCover.sprite = GetWhiteSprite();
            skillIcon.cooldownCover.color = new Color(0f, 0f, 0f, 0.7f);
            skillIcon.cooldownCover.type = Image.Type.Filled;
            skillIcon.cooldownCover.fillMethod = Image.FillMethod.Radial360;
            skillIcon.cooldownCover.fillOrigin = (int)Image.Origin360.Top;
            skillIcon.cooldownCover.fillClockwise = false;
            skillIcon.cooldownCover.fillAmount = 0f;

            // 키 표시
            GameObject labelObject = new GameObject("Key", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(skillIcon.root.transform, false);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(1f, 0f);
            labelRect.anchorMax = new Vector2(1f, 0f);
            labelRect.pivot = new Vector2(1f, 0f);
            labelRect.anchoredPosition = new Vector2(-2f, 0f);
            labelRect.sizeDelta = new Vector2(24f, 22f);
            TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
            label.text = keyLabels[i];
            label.fontSize = 18f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.BottomRight;
            label.color = Color.white;
            label.outlineWidth = 0.25f;
            label.outlineColor = new Color32(0, 0, 0, 255);
            label.raycastTarget = false;

            icons[i] = skillIcon;
        }
    }

    private static Image CreateImage(string name, Transform parent, float padding)
    {
        GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);

        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(padding, padding);
        rect.offsetMax = new Vector2(-padding, -padding);

        Image image = imageObject.GetComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    private static Sprite GetWhiteSprite()
    {
        if (null == whiteSprite)
        {
            Texture2D texture = new Texture2D(4, 4);
            Color[] pixels = new Color[16];
            for (int i = 0; i < pixels.Length; ++i)
                pixels[i] = Color.white;
            texture.SetPixels(pixels);
            texture.Apply();
            whiteSprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
        }

        return whiteSprite;
    }

    // 플레이 중 스크립트가 다시 불러와지면(재컴파일) 코드로 만든 아이콘 정보가 지워지므로 다시 생성
    private bool IsBuilt()
    {
        for (int i = 0; i < icons.Length; ++i)
        {
            if (null == icons[i] || null == icons[i].root)
                return false;
        }

        return true;
    }

    private void Rebuild()
    {
        for (int i = transform.childCount - 1; 0 <= i; --i)
            Destroy(transform.GetChild(i).gameObject);

        Build();
    }

    private void Update()
    {
        if (null == controller && null != GameManager.Instance.Player)
            controller = GameManager.Instance.Player.controller;

        if (null == controller)
            return;

        if (null == skills)
            skills = controller.Skills;

        if (null == skills)
            return;

        if (!IsBuilt())
            Rebuild();

        // 보유한 스킬만 K → L → C 순서로 왼쪽부터 빈칸 없이 나열하고, 줄의 오른쪽 끝을 바 왼쪽에 맞춤
        int ownedCount = 0;
        for (int i = 0; i < icons.Length; ++i)
        {
            if (skills.Has((SkillType)i))
                ++ownedCount;
        }

        float rowWidth = ownedCount * iconSize + Mathf.Max(0, ownedCount - 1) * iconGap;
        int visibleIndex = 0;

        for (int i = 0; i < icons.Length; ++i)
        {
            SkillType type = (SkillType)i;
            bool owned = skills.Has(type);

            icons[i].root.SetActive(owned);
            if (!owned)
                continue;

            ((RectTransform)icons[i].root.transform).anchoredPosition = new Vector2(-rowWidth + visibleIndex * (iconSize + iconGap), 0f);
            ++visibleIndex;

            if (SkillType.Counter == type)
            {
                // 패시브: 슬라이드 직후 발동 가능할 때만 밝게
                bool ready = controller.IsCounterReady;
                Color color = PlayerSkills.GetColor(type);
                color.a = ready ? 1f : 0.3f;
                icons[i].icon.color = color;
                icons[i].cooldownCover.fillAmount = 0f;
            }
            else
            {
                icons[i].cooldownCover.fillAmount = skills.GetCooldownRatio(type);
            }
        }
    }
}

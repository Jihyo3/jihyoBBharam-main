using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 상점: STATS 탭(체력/공격/방어/스태미나)과 SKILLS 탭(차지샷/산탄/회피 반격)
// 두 탭의 슬롯을 같은 그리드에 넣고, 선택한 탭의 슬롯만 켜서 보여줌 (그리드는 켜진 슬롯만 배치)
public class StatUpgradePopup : MonoBehaviour
{
    [SerializeField]
    private GameObject slotPrefab;

    private List<UpgradeSlot> upgradeSlotList = new List<UpgradeSlot>();
    private UpgradeSlot upgradeSlot;
    private GameObject obj;

    private readonly List<GameObject> statSlots = new List<GameObject>();
    private readonly List<GameObject> skillSlots = new List<GameObject>();

    private Image statTabImage;
    private Image skillTabImage;

    // 선택된 탭은 주황, 나머지는 어두운 바탕 (테두리는 둘 다 금색)
    private static readonly Color selectedTabColor = UITheme.ButtonOpenFill;
    private static readonly Color normalTabColor = UITheme.ButtonFill;

    private void Start()
    {
        StyleShopPanel();

        for(int i = 0; i < 4; i++)
        {
            obj = Instantiate(slotPrefab,transform);
            upgradeSlot = obj.GetComponent<UpgradeSlot>();
            upgradeSlot.InitSlot(i);
            upgradeSlotList.Add(upgradeSlot);
            statSlots.Add(obj);
        }

        for (int i = 0; i < (int)SkillType.COUNTEND; i++)
        {
            obj = Instantiate(slotPrefab, transform);
            upgradeSlot = obj.GetComponent<UpgradeSlot>();
            upgradeSlot.InitSkillSlot((SkillType)i);
            upgradeSlotList.Add(upgradeSlot);
            skillSlots.Add(obj);
        }

        statTabImage = CreateTabButton("STATS", -90f, () => ShowTab(false));
        skillTabImage = CreateTabButton("SKILLS", 90f, () => ShowTab(true));

        ShowTab(false);
    }

    private void ShowTab(bool showSkills)
    {
        foreach (GameObject slot in statSlots)
            slot.SetActive(!showSkills);

        foreach (GameObject slot in skillSlots)
            slot.SetActive(showSkills);

        statTabImage.color = showSkills ? normalTabColor : selectedTabColor;
        skillTabImage.color = showSkills ? selectedTabColor : normalTabColor;
    }

    // 상점 창을 다른 UI(조작법/슬롯 선택/일시정지)와 같은 스타일로
    // 구조: StatUpgrade 안에 BlackPanel(창 배경)과 이 오브젝트 StatUpgradePanel(슬롯 그리드)
    private void StyleShopPanel()
    {
        Transform blackPanel = (null != transform.parent) ? transform.parent.Find("BlackPanel") : null;
        Image background = (null != blackPanel) ? blackPanel.GetComponent<Image>() : null;
        if (null != background)
            RuntimeUI.StyleBordered(background, UITheme.GoldSoft, UITheme.PopupFill);

        // 그리드 패널의 분홍색 반투명 이미지는 숨김 (클릭 영역은 유지)
        Image gridImage = GetComponent<Image>();
        if (null != gridImage)
            gridImage.color = Color.clear;
    }

    // 패널 바로 위에 탭 버튼 생성 (그리드 배치에서는 제외)
    // 돌려주는 이미지는 탭 바탕 (선택 여부에 따라 색이 바뀜)
    private Image CreateTabButton(string label, float x, UnityEngine.Events.UnityAction onClick)
    {
        RuntimeUI.RoundedBox tab = RuntimeUI.CreateRoundedBox(label + "Tab", transform, new Vector2(x, 10f), new Vector2(170f, 50f), UITheme.GoldBorder, normalTabColor);
        tab.rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        tab.rect.anchorMin = new Vector2(0.5f, 1f);
        tab.rect.anchorMax = new Vector2(0.5f, 1f);
        tab.rect.pivot = new Vector2(0.5f, 0f);

        RuntimeUI.CreateRoundedButton(tab, 1.04f, onClick);

        GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(tab.rect, false);

        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = label;
        text.fontSize = 28f;
        text.fontStyle = FontStyles.Bold;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        return tab.fill;
    }
}

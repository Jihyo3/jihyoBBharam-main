using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RestBtn : MonoBehaviour
{
    HealthSystem healthSystem;

    float healValue;
    [SerializeField] int healPrice;            // 1스테이지 가격
    [SerializeField] int pricePerStage = 5;    // 스테이지가 1 오를 때마다 추가되는 가격

    [Header("Price Text")]
    [SerializeField] TextMeshProUGUI announcementTxt; // 비워두면 같은 UI 안의 "AnnouncementTxt"를 찾아 사용
    [SerializeField] string announcementTxtName = "AnnouncementTxt";

    [Header("Popup Message")]
    [SerializeField] string fullHealthMessage = "이미 체력이 가득 차 있습니다.";
    [SerializeField] string notEnoughGoldMessage = "골드가 부족합니다.";

    // 스테이지 1: 10G, 스테이지 2: 15G, 스테이지 3: 20G ...
    private int CurrentPrice => healPrice + pricePerStage * (Mathf.Max(1, GameManager.Instance.STAGE) - 1);

    private void Start()
    {
        if (null == announcementTxt)
            announcementTxt = FindAnnouncementText();

        StyleInn();
        UpdatePriceText();
    }

    // 여관 창을 다른 UI(조작법/슬롯 선택/일시정지)와 같은 스타일로
    // 구조: ImagePanel(창) 안에 AnnouncementTxt(안내 문구)와 RestBtn(이 버튼, 글자 RestTxt)
    private void StyleInn()
    {
        // 창: 금색 둥근 테두리 + 어두운 바탕
        Image panel = (null != transform.parent) ? transform.parent.GetComponent<Image>() : null;
        if (null != panel)
            RuntimeUI.StyleBordered(panel, UITheme.GoldSoft, UITheme.PopupFill);

        if (null != announcementTxt)
        {
            announcementTxt.color = Color.white;
            announcementTxt.fontStyle = FontStyles.Bold;
        }

        // 버튼: 금색 테두리 + 주황 바탕 + 흰 글자, 마우스를 올리면 살짝 커짐
        Image buttonImage = GetComponent<Image>();
        if (null != buttonImage)
            RuntimeUI.StyleBordered(buttonImage, UITheme.GoldBorder, UITheme.ButtonOpenFill);

        Button button = GetComponent<Button>();
        if (null != button)
            RuntimeUI.StyleButtonHover(button);

        foreach (TextMeshProUGUI label in GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            label.color = Color.white;
            label.fontStyle = FontStyles.Bold;
        }
    }

    private void OnEnable()
    {
        UpdatePriceText();
    }

    // 안내 문구("Hp = 10G ...")의 가격 숫자만 현재 가격으로 교체
    private void UpdatePriceText()
    {
        if (null == announcementTxt)
            return;

        // 가격은 금색으로 강조 (색 코드는 0~9, A~F만 써서 "숫자+G" 패턴과 겹치지 않음)
        string gold = ColorUtility.ToHtmlStringRGB(UITheme.Gold);
        string text = Regex.Replace(announcementTxt.text, @"<color=#[0-9A-F]+>(\d+G)</color>", "$1");
        announcementTxt.text = Regex.Replace(text, @"\d+G", $"<color=#{gold}>{CurrentPrice}G</color>");
    }

    // 가까운 상위 오브젝트부터 올라가며 안내 문구 텍스트를 찾음
    private TextMeshProUGUI FindAnnouncementText()
    {
        for (Transform parent = transform.parent; null != parent; parent = parent.parent)
        {
            foreach (TextMeshProUGUI text in parent.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (text.name == announcementTxtName)
                    return text;
            }
        }

        return null;
    }

    public void RestHpFill()
    {
        healthSystem = GameManager.Instance.Player.GetComponent<HealthSystem>(); // 싱글톤으로 만들어둔 경우엔 이렇게 사용

        int price = CurrentPrice;

        if(healthSystem.MaxHealth <= healthSystem.CurrentHealth)
        {
            GamePopup.Show(fullHealthMessage);
        }
        else
        {
            if(GameManager.Instance.GOLD < price)
            {
                GamePopup.Show(notEnoughGoldMessage);
            }
            else
            {
                healValue = healthSystem.MaxHealth;

                // 회복이 실제로 적용됐을 때만 골드 차감
                if (healthSystem.ChangeHealth(healValue))
                {
                    GameManager.Instance.UseGold(price);
                    AudioManager.instance?.PlaySFX("Heal");

                    // 여관 이용 직후 자동 저장
                    SaveSystem.AutoSave();
                }
            }
        }
    }
}

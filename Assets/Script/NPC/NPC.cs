using UnityEngine;

public enum NPCType
{
    StatUpgrade,
    Rest
}
public class NPC : MonoBehaviour
{
    public NPCType npcType;

    public GameObject inputKey;
    public GameObject shopUI;

    [SerializeField]
    private bool isOpen = false;

    private PlayerController playerController;

    private void Start()
    {
        if (null != GameManager.Instance.Player)
        {
            playerController = GameManager.Instance.Player.controller;
            playerController.OnInteraction += InterAction;
        }
    }

    private void OnDestroy()
    {
        if (null != playerController)
            playerController.OnInteraction -= InterAction;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if(collision.gameObject.layer == 6)
        {
            inputKey.SetActive(true);
            isOpen = true;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.gameObject.layer == 6)
        {
            inputKey.SetActive(false);
            isOpen = false;
            shopUI.SetActive(false);
        }
    }

    public void InterAction()
    {
        if(isOpen)
        {
            shopUI.SetActive(true);
        }
    }
}

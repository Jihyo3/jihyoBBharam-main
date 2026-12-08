using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class CameraSetting : MonoBehaviour
{
    // Start is called before the first frame update
    [SerializeField]
    private Unity.Cinemachine.CinemachineVirtualCameraBase cinemachine;

    private void Start()
    {
        if (null != cinemachine && null != GameManager.Instance.Player)
            cinemachine.Follow = GameManager.Instance.Player.transform;
    }
}

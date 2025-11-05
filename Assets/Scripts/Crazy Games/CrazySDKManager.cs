using CrazyGames;
using UnityEngine;

public class CrazySDKManager : MonoBehaviour
{
    void Start()
    {
        CrazySDK.Init(() => {
            Debug.Log("CrazyGames SDK Initialized!");
        });
    }
}

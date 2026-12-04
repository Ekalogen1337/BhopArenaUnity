using UnityEngine;

public class BhopBootstrap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartGame()
    {
        if (FindObjectOfType<BhopGameManager>() != null) return;
        var root = new GameObject("Bhop Arena");
        root.AddComponent<BhopGameManager>();
        root.AddComponent<BhopMobileHUD>();
    }
}

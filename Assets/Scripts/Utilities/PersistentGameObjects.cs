using UnityEngine;

/// <summary>Keeps the shared root across loads while allowing a retry to replace the player and HUD.</summary>
[DefaultExecutionOrder(-1000)]
public sealed class PersistentGameObjects : MonoBehaviour
{
    [SerializeField] private GameObject playerStuff;
    public static PersistentGameObjects Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;

    private void Awake()
    {
        if (!Instance)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            return;
        }

        // A reloaded level supplies a fresh player with its scene-authored setup.
        if (!Instance.playerStuff)
        {
            playerStuff.transform.SetParent(Instance.transform, true);
            Instance.playerStuff = playerStuff;
        }
        else
        {
            var spawn = playerStuff.GetComponentInChildren<LocomotionController>(true);
            var player = Instance.playerStuff.GetComponentInChildren<LocomotionController>(true);
            gameObject.SetActive(false);
            Instance.SetPlayerActive(playerStuff.activeSelf);
            if (spawn && player && player.isActiveAndEnabled)
                player.ResetPositionRotation(spawn.transform.position, spawn.transform.rotation);
        }
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    public void SetPlayerActive(bool active)
    {
        if (playerStuff) playerStuff.SetActive(active);
    }

    public void PrepareForRestart()
    {
        if (!playerStuff) return;
        SetPlayerActive(false);
        Destroy(playerStuff);
        playerStuff = null;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}

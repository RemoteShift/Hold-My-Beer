using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The level's loss condition: when the player's health reaches 0 the run ends. The stats stop,
/// the game freezes, the player's controls switch off and the cursor is freed for the game over screens.
/// </summary>
[DefaultExecutionOrder(10000)]
public class GameOverController : MonoBehaviour
{
    [Tooltip("The player only exists once this has started gameplay. Leave empty if the player is there from the start.")]
    [SerializeField] private GameplayStarter starter;
    [SerializeField] private RunStats stats;

    [Tooltip("Raised once the game has frozen, for the game over screens.")]
    public UnityEvent onGameOver = new UnityEvent();

    [Tooltip("Plays after the game freezes. Must ignore the listener pause to be heard.")]
    [SerializeField] private AudioSource gameOverMusic;

    public bool IsGameOver { get; private set; }

    private PlayerHealth playerHealth;
    private Camera frozenCamera;
    private Vector3 cameraPosition;
    private Quaternion cameraRotation;
    private float cameraFieldOfView;

    private void LateUpdate()
    {
        if (!IsGameOver || !frozenCamera) return;
        frozenCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
        frozenCamera.fieldOfView = cameraFieldOfView;
    }

    private void OnEnable() => HookUpPlayer();

    private void Update()
    {
        // Gameplay-only scene setups can activate the player without the storyboard starter.
        if (!playerHealth) HookUpPlayer();
    }

    private void OnDestroy()
    {
        if (playerHealth) playerHealth.OnDied -= HandlePlayerDied;

        // Never leave the next scene frozen or silent
        if (!IsGameOver) return;

        PlayerParryFeedback.CancelActiveFreeze();
        Time.timeScale = 1f;
        AudioListener.pause = false;
        StopMusic();
    }

    private void HookUpPlayer()
    {
        if (playerHealth) return;
        playerHealth = FindFirstObjectByType<PlayerHealth>();
        if (!playerHealth) return;

        // This level ends the run on death instead of respawning the player
        playerHealth.RespawnOnDeath = false;
        playerHealth.OnDied += HandlePlayerDied;
    }

    private void HandlePlayerDied()
    {
        if (IsGameOver) return;
        IsGameOver = true;

        if (stats) stats.End();

        FreezeGame();
        onGameOver.Invoke();
        if (gameOverMusic) { gameOverMusic.ignoreListenerPause = true; AudioVolumeChannel.Ensure(gameOverMusic, AudioVolumeChannel.Channel.Music).SetPlaybackGain(1f); gameOverMusic.Play(); }
    }

    public void StopMusic()
    {
        if (gameOverMusic) gameOverMusic.Stop();
    }

    private void FreezeGame()
    {
        // Stops enemies, physics and timers in one go
        PlayerParryFeedback.CancelActiveFreeze();
        Time.timeScale = 0f;

        // Audio ignores the time scale, so looping sounds such as footsteps would carry on forever.
        // This pauses every sound at once. A game over sound would need ignoreListenerPause set.
        AudioListener.pause = true;

        var locomotion = FindFirstObjectByType<LocomotionController>();
        if (locomotion) locomotion.canMove = false;

        // Also stops the mouse from turning the camera
        var look = FindFirstObjectByType<CameraLook>();
        if (look) { look.UnlockCursor(); look.enabled = false; }
        frozenCamera = Camera.main;
        if (frozenCamera)
        {
            cameraPosition = frozenCamera.transform.position;
            cameraRotation = frozenCamera.transform.rotation;
            cameraFieldOfView = frozenCamera.fieldOfView;
        }

        // No more beering, pushing or jumping. Menu clicks use the UI's own input, so they still work.
        var input = FindFirstObjectByType<InputHandler>();
        if (input) input.enabled = false;
    }
}

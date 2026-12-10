using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// When the level completes, waits a beat and then loads the next level behind the loading screen, with a short message.
/// Listens to the level directly rather than going through the results screen, which is switched off in this scene.
/// </summary>
public sealed class LevelTransition : MonoBehaviour
{
    [Tooltip("The level whose completion triggers the transition. Use the real level manager, not the tutorial.")]
    [SerializeField] private LevelManager level;
    [Tooltip("Name of the scene to load. It must be in the Build Settings.")]
    [SerializeField] private string nextScene = "Level 2";
    [Tooltip("Shown on the loading screen. Supports TextMeshPro rich text.")]
    [SerializeField] private string message = "<i>Ground floor cleared!</i>";
    [Tooltip("Real seconds to let the \"Level Complete\" banner be seen before the loading screen takes over.")]
    [SerializeField, Min(0f)] private float delaySeconds = 1.5f;

    private bool started;

    private void OnEnable()
    {
        if (level) level.onLevelComplete.AddListener(Begin);
        else Debug.LogWarning("LevelTransition has no LevelManager assigned, so it will never fire.", this);
    }

    private void OnDisable()
    {
        if (level) level.onLevelComplete.RemoveListener(Begin);
    }

    public void Begin()
    {
        if (started) return;
        started = true;
        StartCoroutine(LoadAfterDelay());
    }

    private IEnumerator LoadAfterDelay()
    {
        if (delaySeconds > 0f) yield return new WaitForSecondsRealtime(delaySeconds);

        if (LoadingScreen.Instance) LoadingScreen.Instance.LoadScene(nextScene, message);
        else SceneManager.LoadScene(nextScene);
    }
}

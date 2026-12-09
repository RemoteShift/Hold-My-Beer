using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Routes retries, returns to the title, and victories through the loading screen.
/// </summary>
[DefaultExecutionOrder(-900)]
public class LevelRestarter : MonoBehaviour
{
    [SerializeField] private StatsScreen statsScreen;
    [SerializeField] private GameplayStarter starter;
    [Tooltip("Switched off when a retry skips the menu.")]
    [SerializeField] private Camera menuCamera;

    [SerializeField] private BottleResultsScreen resultsScreen;
    [Tooltip("The first level's score to carry forward when its real encounter ends.")]
    [SerializeField] private RunStats firstLevelStats;
    public static RunResults CompletedLevelResults { get; private set; }
    [Tooltip("Scene to load after victory. Leave empty on the final level to return to the title.")]
    [SerializeField] private string nextLevel;
    private const string TitleScene = "Assets/_Testing/Scenes/Level 1.unity";
    private bool transitioning;

    // Survives the reload, telling the fresh copy of the level to skip its intro
    private static bool skipIntroOnLoad;
    private static bool returnToMainMenu;

    // Static fields can outlive a Play session in the Editor, so start each one clean
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        skipIntroOnLoad = false;
        returnToMainMenu = false;
        CompletedLevelResults = default;
    }

    private void Awake()
    {
        if (firstLevelStats) CompletedLevelResults = default;
        if (returnToMainMenu && gameObject.scene.path == TitleScene)
        {
            returnToMainMenu = false;
            if (starter) starter.PrepareForMainMenu();
            var menu = FindFirstObjectByType<GreenWellMenu>(FindObjectsInactive.Include);
            if (menu)
            {
                // The title shares the Level 1 scene, whose editor setup may hide the menu.
                for (var parent = menu.transform; parent; parent = parent.parent)
                    parent.gameObject.SetActive(true);
            }
        }
    }

    private void OnEnable()
    {
        if (firstLevelStats) firstLevelStats.Level.onLevelComplete.AddListener(CompleteFirstLevel);
        if (resultsScreen) resultsScreen.onFinished.AddListener(GoToMainMenu);
        if (!statsScreen) return;

        statsScreen.onTryAgain.AddListener(TryAgain);
        statsScreen.onMainMenu.AddListener(GoToMainMenu);
    }

    private void OnDisable()
    {
        if (firstLevelStats && firstLevelStats.Level) firstLevelStats.Level.onLevelComplete.RemoveListener(CompleteFirstLevel);
        if (resultsScreen) resultsScreen.onFinished.RemoveListener(GoToMainMenu);
        if (!statsScreen) return;

        statsScreen.onTryAgain.RemoveListener(TryAgain);
        statsScreen.onMainMenu.RemoveListener(GoToMainMenu);
    }

    private IEnumerator Start()
    {
        if (!skipIntroOnLoad) yield break;
        skipIntroOnLoad = false;

        // Waits a frame so the main menu has finished setting itself up before it's put away
        yield return null;

        if (menuCamera)
        {
            menuCamera.enabled = false;

            var listener = menuCamera.GetComponent<AudioListener>();
            if (listener) listener.enabled = false;
        }

        if (starter) starter.StartGameplay();
    }

    public void TryAgain()
    {
        LoadLevel(SceneManager.GetActiveScene().path, true, true);
    }

    public void GoToMainMenu()
    {
        if (transitioning) return;
        returnToMainMenu = true;
        LoadLevel(TitleScene, true, false);
    }

    private void CompleteFirstLevel()
    {
        if (transitioning) return;
        firstLevelStats.End();
        CompletedLevelResults = RunResults.From(firstLevelStats);
        ContinueAfterVictory();
    }

    private void ContinueAfterVictory()
    {
        if (!string.IsNullOrEmpty(nextLevel) && Application.CanStreamedLevelBeLoaded(nextLevel))
            LoadLevel(nextLevel, false, false);
        else GoToMainMenu();
    }

    private void LoadLevel(string scene, bool replacePlayer, bool skipIntro)
    {
        if (transitioning) return;
        transitioning = true;
        skipIntroOnLoad = skipIntro;
        PlayerParryFeedback.CancelActiveFreeze();
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (replacePlayer && PersistentGameObjects.Instance) PersistentGameObjects.Instance.PrepareForRestart();
        if (LoadingScreen.Instance) LoadingScreen.Instance.LoadScene(scene);
        else SceneManager.LoadScene(scene);
    }
}

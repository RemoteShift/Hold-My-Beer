using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Shows the skip hint only during the opening storyboard and handles its shortcut.
/// </summary>
[RequireComponent(typeof(GameplayStarter))]
public class StoryboardSkip : MonoBehaviour
{
    [SerializeField] private Key skipKey = Key.L;
    [SerializeField] private CutsceneCameraPath storyboard;
    [SerializeField] private CanvasGroup skipPrompt;

    private GameplayStarter starter;

    private void Awake()
    {
        starter = GetComponent<GameplayStarter>();
        SetPromptVisible(false);
    }

    private void Update()
    {
        bool canSkip = !starter.HasStarted && storyboard && storyboard.IsPlaying;
        SetPromptVisible(canSkip);
        if (!canSkip) return;

        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard[skipKey].wasPressedThisFrame)
        {
            storyboard.onFinished.Invoke();
            SetPromptVisible(false);
        }
    }

    private void OnDisable()
    {
        SetPromptVisible(false);
    }

    private void SetPromptVisible(bool visible)
    {
        if (!skipPrompt) return;
        skipPrompt.alpha = visible ? 1f : 0f;
        skipPrompt.interactable = false;
        skipPrompt.blocksRaycasts = false;
    }
}

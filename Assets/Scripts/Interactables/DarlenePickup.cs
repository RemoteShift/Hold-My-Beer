using UnityEngine;

/// <summary>The final reward must be deliberately picked up with the normal interact action.</summary>
public sealed class DarlenePickup : MonoBehaviour
{
    public RoomProgression progression;
    public TMPro.TMP_Text prompt;
    private InputHandler input;
    private PlayerAim aim;
    private bool claimed;

    private void Update()
    {
        if (input || !InputHandler.TryGetInstance(out input)) return;
        aim = input.GetComponentInChildren<PlayerAim>();
        if (!aim) aim = FindFirstObjectByType<PlayerAim>();
        input.OnInteractPressed += TryPickup;
    }

    private void LateUpdate()
    {
        if (!prompt) return;
        bool nearby = aim && Vector3.Distance(aim.transform.position, transform.position) < 5f;
        prompt.gameObject.SetActive(nearby && !claimed);
        if (!nearby) return;
        prompt.text = progression.EnemiesCleared
            ? input.GetPromptBindingDisplay(InputHandler.PromptAction.Interact, out _, out _) + " - Take Darlene"
            : "Clear all enemies to claim Darlene";
        if (Camera.main) prompt.transform.rotation = Camera.main.transform.rotation;
    }

    private void TryPickup()
    {
        if (claimed || Time.timeScale <= 0f || !aim || !progression.EnemiesCleared) return;
        if (aim.FindAimed<DarlenePickup>() != this) return;
        claimed = progression.ClaimDarlene();
        if (claimed) gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (input) input.OnInteractPressed -= TryPickup;
        input = null;
    }
}

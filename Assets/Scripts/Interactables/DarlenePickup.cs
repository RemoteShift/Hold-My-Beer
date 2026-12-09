using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Level 2 reward lighting and screen prompts, shown once all rooms are cleared.</summary>
public sealed class DarlenePickup : MonoBehaviour
{
    public RoomProgression progression;

    [Header("Picks out the weapon")]
    [Tooltip("Spotlight aimed at Darlene. Switched on once the enemies are cleared.")]
    [SerializeField] private Light spotlight;
    [SerializeField, Range(0f, 0.5f)] private float pulseAmount = 0.25f;
    [SerializeField, Min(0f)] private float pulseSpeed = 2.5f;

    [Header("Room lighting during pickup")]
    [SerializeField, Range(0f, 1f)] private float roomLightMultiplier = 0.15f;
    [SerializeField, Min(0f)] private float roomLightFadeDuration = 1f;

    [Header("Screen prompts")]
    [Tooltip("Band behind the objective text. Shown from the moment the enemies are cleared until Darlene is taken.")]
    [SerializeField] private GameObject objectivePanel;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private string objectiveLabel = "Pick up Darlene in the private office.";
    [Tooltip("Button prompt, shown only while the player is looking at Darlene within reach.")]
    public TMP_Text prompt;
    [SerializeField] private string takeLabel = "Pick up Darlene";

    private InputHandler input;
    private PlayerAim aim;
    private bool claimed;
    private bool shown;
    private float spotlightBaseIntensity;
    private readonly List<Light> roomLights = new();
    private readonly List<float> roomLightIntensities = new();
    private bool roomLightingCaptured;
    private float roomLightFadeElapsed;
    private float ambientIntensity;
    private float reflectionIntensity;
    private Color ambientSky;
    private Color ambientEquator;
    private Color ambientGround;

    private void Awake()
    {
        if (spotlight) spotlightBaseIntensity = spotlight.intensity;
        if (!progression) Debug.LogWarning("DarlenePickup has no RoomProgression assigned.", this);
        // PlayerAim ignores trigger colliders, so this needs a solid one to be pickable
        if (!GetComponentInChildren<Collider>()) Debug.LogWarning("DarlenePickup needs a collider so the player can aim at it.", this);
    }

    private void OnEnable()
    {
        PromptAppearance.Apply(objectiveText);
        PromptAppearance.Apply(prompt);
        if (objectiveText) objectiveText.alignment = TextAlignmentOptions.Center;
        if (prompt) prompt.alignment = TextAlignmentOptions.Center;
        SetShown(false);
    }

    private void Update()
    {
        if (!input && InputHandler.TryGetInstance(out input)) input.OnInteractPressed += TryPickup;

        // The player is switched off while the menu and cutscene play, so it can't be found up front.
        // Keep looking until it exists, but only once the pickup is actually needed.
        if (!aim && progression && progression.EnemiesCleared)
        {
            if (input) aim = input.GetComponentInChildren<PlayerAim>();
            if (!aim) aim = FindFirstObjectByType<PlayerAim>();
        }
    }

    private void LateUpdate()
    {
        var open = progression && progression.EnemiesCleared && !claimed;
        if (open != shown) SetShown(open);
        if (!open) return;

        roomLightFadeElapsed += Time.deltaTime;
        var fade = roomLightFadeDuration > 0f ? Mathf.Clamp01(roomLightFadeElapsed / roomLightFadeDuration) : 1f;
        ApplyRoomLighting(Mathf.Lerp(1f, roomLightMultiplier, Mathf.SmoothStep(0f, 1f, fade)));

        // A gentle pulse so the light reads as "this one"
        if (spotlight)
            spotlight.intensity = spotlightBaseIntensity * (1f + pulseAmount * Mathf.Sin(Time.time * pulseSpeed));

        UpdateTakePrompt();
    }

    private void UpdateTakePrompt()
    {
        if (!prompt) return;
        var looking = aim && Time.timeScale > 0f && aim.FindAimed<DarlenePickup>() == this;
        if (prompt.gameObject.activeSelf != looking) prompt.gameObject.SetActive(looking);
        if (!looking) return;

        var text = InputPromptText.Control(prompt.spriteAsset, InputHandler.PromptAction.Interact) + " " + takeLabel;
        if (prompt.text != text) prompt.text = text;
    }

    private void SetShown(bool on)
    {
        shown = on;
        if (on) CaptureRoomLighting();
        else RestoreRoomLighting();
        if (spotlight) spotlight.gameObject.SetActive(on);
        if (on && objectiveText) objectiveText.text = objectiveLabel;
        if (objectivePanel) objectivePanel.SetActive(on);
        if (!on && prompt) prompt.gameObject.SetActive(false);
    }

    private void CaptureRoomLighting()
    {
        if (roomLightingCaptured) return;

        // Include inactive fixtures so they stay dim if enabled during the pickup.
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            foreach (var light in root.GetComponentsInChildren<Light>(true))
            {
                if (light == spotlight) continue;
                roomLights.Add(light);
                roomLightIntensities.Add(light.intensity);
            }
        }

        ambientIntensity = RenderSettings.ambientIntensity;
        reflectionIntensity = RenderSettings.reflectionIntensity;
        ambientSky = RenderSettings.ambientSkyColor;
        ambientEquator = RenderSettings.ambientEquatorColor;
        ambientGround = RenderSettings.ambientGroundColor;
        roomLightFadeElapsed = 0f;
        roomLightingCaptured = true;
    }

    private void ApplyRoomLighting(float multiplier)
    {
        if (!roomLightingCaptured) return;
        for (var i = 0; i < roomLights.Count; i++)
            if (roomLights[i]) roomLights[i].intensity = roomLightIntensities[i] * multiplier;

        // Color-based ambient modes need their colors dimmed as well as skybox intensity.
        RenderSettings.ambientIntensity = ambientIntensity * multiplier;
        RenderSettings.reflectionIntensity = reflectionIntensity * multiplier;
        RenderSettings.ambientSkyColor = ambientSky * multiplier;
        RenderSettings.ambientEquatorColor = ambientEquator * multiplier;
        RenderSettings.ambientGroundColor = ambientGround * multiplier;
    }

    private void RestoreRoomLighting()
    {
        if (!roomLightingCaptured) return;
        ApplyRoomLighting(1f);
        roomLightingCaptured = false;
        roomLights.Clear();
        roomLightIntensities.Clear();
    }

    private void TryPickup()
    {
        if (claimed || Time.timeScale <= 0f || !aim || !progression || !progression.EnemiesCleared) return;
        if (aim.FindAimed<DarlenePickup>() != this) return;

        claimed = progression.ClaimDarlene();
        if (!claimed) return;

        SetShown(false);
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (input) input.OnInteractPressed -= TryPickup;
        input = null;
        if (shown) SetShown(false);
    }
}

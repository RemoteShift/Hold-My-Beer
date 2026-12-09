using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Level 1's reward. Lives on the one hat the player is meant to take. Once the last enemy is out of the fight:
/// a spotlight (a child of this hat) picks it out, the HUD tells the player to go and get it, and looking at it
/// within reach brings up a "press the button" prompt. Modeled on DarlenePickup.
/// </summary>
public sealed class HatPonchoPickup : MonoBehaviour
{
    [SerializeField] private LevelManager level;

    [Header("Picks out the right hat")]
    [Tooltip("Spot light that is a child of this hat. Switched on once the enemies are cleared.")]
    [SerializeField] private Light spotlight;
    [SerializeField, Range(0f, 0.5f)] private float pulseAmount = 0.25f;
    [SerializeField, Min(0f)] private float pulseSpeed = 2.5f;

    [Header("Room lighting during pickup")]
    [SerializeField, Range(0f, 1f)] private float roomLightMultiplier = 0.15f;
    [SerializeField, Min(0f)] private float roomLightFadeDuration = 1f;

    [Header("Screen prompts")]
    [Tooltip("Band behind the objective text. Shown from the moment the enemies are cleared until the hat is taken.")]
    [SerializeField] private GameObject objectivePanel;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private string objectiveLabel = "Pick up the hat";
    [Tooltip("Button prompt, shown only while the player is looking at this hat within reach.")]
    [SerializeField] private TMP_Text takePrompt;
    [SerializeField] private string takeLabel = "Pick up the hat";

    [Header("Taken with the hat")]
    [Tooltip("Anything else that goes with it, such as a poncho model. Hidden when the hat is taken.")]
    [SerializeField] private GameObject[] alsoTaken;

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
        if (!level) Debug.LogWarning("HatPonchoPickup has no LevelManager assigned.", this);
        // PlayerAim ignores trigger colliders, so this needs a solid one to be pickable
        if (!GetComponentInChildren<Collider>()) Debug.LogWarning("HatPonchoPickup needs a collider so the player can aim at it.", this);
    }

    private void OnEnable()
    {
        PromptAppearance.Apply(objectiveText);
        PromptAppearance.Apply(takePrompt);
        if (objectiveText) objectiveText.alignment = TextAlignmentOptions.Center;
        if (takePrompt) takePrompt.alignment = TextAlignmentOptions.Center;
        SetShown(false);
    }

    private void Update()
    {
        if (!input && InputHandler.TryGetInstance(out input)) input.OnInteractPressed += TryPickup;

        // The player is switched off while the menu and cutscene play, so it can't be found up front.
        // Keep looking until it exists, but only once the pickup is actually needed.
        if (!aim && level && level.EnemiesCleared)
        {
            if (input) aim = input.GetComponentInChildren<PlayerAim>();
            if (!aim) aim = FindFirstObjectByType<PlayerAim>();
        }
    }

    private void LateUpdate()
    {
        var open = level && level.EnemiesCleared && !claimed;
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
        if (!takePrompt) return;
        var looking = aim && Time.timeScale > 0f && aim.FindAimed<HatPonchoPickup>() == this;
        if (takePrompt.gameObject.activeSelf != looking) takePrompt.gameObject.SetActive(looking);
        if (!looking) return;

        var text = InputPromptText.Control(takePrompt.spriteAsset, InputHandler.PromptAction.Interact) + " " + takeLabel;
        if (takePrompt.text != text) takePrompt.text = text;
    }

    private void SetShown(bool on)
    {
        shown = on;
        if (on) CaptureRoomLighting();
        else RestoreRoomLighting();
        if (spotlight) spotlight.gameObject.SetActive(on);
        if (on && objectiveText) objectiveText.text = objectiveLabel;
        if (objectivePanel) objectivePanel.SetActive(on);
        if (!on && takePrompt) takePrompt.gameObject.SetActive(false);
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
        if (claimed || Time.timeScale <= 0f || !aim || !level || !level.EnemiesCleared) return;
        if (aim.FindAimed<HatPonchoPickup>() != this) return;

        claimed = level.ClaimReward();
        if (!claimed) return;

        SetShown(false);
        if (alsoTaken != null)
        {
            foreach (var item in alsoTaken)
                if (item) item.SetActive(false);
        }
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (input) input.OnInteractPressed -= TryPickup;
        input = null;
        if (shown) SetShown(false);
    }
}

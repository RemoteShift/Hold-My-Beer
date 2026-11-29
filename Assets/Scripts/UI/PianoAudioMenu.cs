using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

/// <summary>Shared world-space piano controls, accessible from the title or pause menu.</summary>
public sealed class PianoAudioMenu : MonoBehaviour
{
    public SharedSettingsMenus sharedMenus;
    public Camera menuCamera;
    public CinemachineBrain cameraBrain;
    public Transform audioView;
    public CanvasGroup panel;
    public UnityEngine.UI.Slider musicSlider, sfxSlider;
    public UnityEngine.UI.Button backButton, openButton;
    [Min(0.05f)] public float travelSeconds = SharedSettingsMenus.DefaultTravelSeconds;
    public bool IsOpen { get; private set; }
    public bool IsTransitioning { get; private set; }
    private Vector3 homePosition;
    private Quaternion homeRotation;
    private float homeFov, homeNear;
    private bool brainWasEnabled;
    private Coroutine travel;
    private CanvasGroup menuOptions;
    private bool menuWasInteractable, menuBlockedRaycasts;
    private bool restoreNavigationSelection;
    private readonly Dictionary<AudioSource, bool> musicPauseOverrides = new Dictionary<AudioSource, bool>();
    private AudioSource sfxPreview;
    private float nextSfxPreviewTime;


    private void Awake()
    {
        panel.interactable = panel.blocksRaycasts = false;
        musicSlider.SetValueWithoutNotify(AudioVolumeChannel.MusicVolume);
        sfxSlider.SetValueWithoutNotify(AudioVolumeChannel.SfxVolume);
        musicSlider.onValueChanged.AddListener(AudioVolumeChannel.SetMusicVolume);
        sfxSlider.onValueChanged.AddListener(ChangeSfxVolume);
        backButton.onClick.AddListener(Close);
    }

    private void Update()
    {
        if (!IsOpen) return;
        if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)) Close();
    }

    public void Open()
    {
        if (IsOpen || IsTransitioning || !menuCamera || !audioView) return;
        musicSlider.SetValueWithoutNotify(AudioVolumeChannel.MusicVolume);
        sfxSlider.SetValueWithoutNotify(AudioVolumeChannel.SfxVolume);
        restoreNavigationSelection = !IsPointerActivation();
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        homePosition = menuCamera.transform.position;
        homeRotation = menuCamera.transform.rotation;
        homeFov = menuCamera.fieldOfView;
        homeNear = menuCamera.nearClipPlane;
        brainWasEnabled = cameraBrain && cameraBrain.enabled;
        if (cameraBrain) cameraBrain.enabled = false;
        menuCamera.nearClipPlane = 0.03f;
        // Keep the chalkboard visible while the camera visits the piano.
        menuOptions = sharedMenus.mainMenuOptions;
        if (menuOptions)
        {
            menuWasInteractable = menuOptions.interactable;
            menuBlockedRaycasts = menuOptions.blocksRaycasts;
            menuOptions.interactable = menuOptions.blocksRaycasts = false;
        }
        IsOpen = true;
        BeginAudioPreview();
        BeginTravel(audioView.position, audioView.rotation, 60f, true);
    }

    public void Close()
    {
        if (!IsOpen) return;
        if (IsPointerActivation()) restoreNavigationSelection = false;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        IsOpen = false;
        EndAudioPreview();
        PlayerPrefs.Save();
        panel.interactable = panel.blocksRaycasts = false;
        BeginTravel(homePosition, homeRotation, homeFov, false);
    }

    private void BeginTravel(Vector3 position, Quaternion rotation, float fov, bool opening)
    {
        if (travel != null) StopCoroutine(travel);
        travel = StartCoroutine(MoveCamera(position, rotation, fov, opening));
    }

    private IEnumerator MoveCamera(Vector3 position, Quaternion rotation, float fov, bool opening)
    {
        IsTransitioning = true;
        panel.interactable = panel.blocksRaycasts = false;
        var startPosition = menuCamera.transform.position;
        var startRotation = menuCamera.transform.rotation;
        float startFov = menuCamera.fieldOfView;
        for (float time = 0f; time < travelSeconds; time += Time.unscaledDeltaTime)
        {
            float t = SharedSettingsMenus.TravelCurve.Evaluate(time / travelSeconds);
            menuCamera.transform.SetPositionAndRotation(
                Vector3.Lerp(startPosition, position, t), Quaternion.Slerp(startRotation, rotation, t));
            menuCamera.fieldOfView = Mathf.Lerp(startFov, fov, t);
            yield return null;
        }
        menuCamera.transform.SetPositionAndRotation(position, rotation);
        menuCamera.fieldOfView = fov;
        panel.interactable = panel.blocksRaycasts = opening;
        if (!opening)
        {
            menuCamera.nearClipPlane = homeNear;
            if (cameraBrain) cameraBrain.enabled = brainWasEnabled;
            if (menuOptions)
            {
                menuOptions.interactable = menuWasInteractable;
                menuOptions.blocksRaycasts = menuBlockedRaycasts;
            }
        }
        IsTransitioning = false;
        travel = null;
        if (EventSystem.current)
            EventSystem.current.SetSelectedGameObject(restoreNavigationSelection
                ? (opening ? musicSlider.gameObject : openButton && openButton.gameObject.activeInHierarchy ? openButton.gameObject : null)
                : null);
    }

    private static bool IsPointerActivation()
    {
        // Button.onClick runs on release, so include the release frame.
        return (Mouse.current != null &&
                (Mouse.current.leftButton.isPressed || Mouse.current.leftButton.wasReleasedThisFrame)) ||
               (Touchscreen.current != null &&
                (Touchscreen.current.primaryTouch.press.isPressed ||
                 Touchscreen.current.primaryTouch.press.wasReleasedThisFrame));
    }

    private void BeginAudioPreview()
    {
        // Keep gameplay paused while allowing the existing music to continue.
        foreach (var channel in FindObjectsByType<AudioVolumeChannel>(FindObjectsSortMode.None))
        {
            if (channel.channel != AudioVolumeChannel.Channel.Music) continue;
            var source = channel.GetComponent<AudioSource>();
            if (!source || musicPauseOverrides.ContainsKey(source)) continue;
            musicPauseOverrides.Add(source, source.ignoreListenerPause);
            source.ignoreListenerPause = true;
        }
        nextSfxPreviewTime = 0f;
    }

    private void ChangeSfxVolume(float value)
    {
        AudioVolumeChannel.SetSfxVolume(value);
        if (!IsOpen) return;
        if (value <= 0f)
        {
            if (sfxPreview) sfxPreview.Stop();
            nextSfxPreviewTime = 0f;
            return;
        }
        if (!sfxPreview)
        {
            if (!LocomotionController.TryGetInstance(out var player) || !player.jumpSound) return;
            var previewObject = new GameObject("Audio Settings SFX Preview");
            previewObject.transform.SetParent(transform, false);
            sfxPreview = previewObject.AddComponent<AudioSource>();
            sfxPreview.playOnAwake = false;
            sfxPreview.ignoreListenerPause = true;
            sfxPreview.spatialBlend = 0f;
            sfxPreview.clip = player.jumpSound;
            // Match the sound's normal in-game level before applying the SFX setting.
            var playerChannel = player.audioSource ? player.audioSource.GetComponent<AudioVolumeChannel>() : null;
            sfxPreview.volume = playerChannel ? playerChannel.AuthoredVolume : 1f;
            previewObject.AddComponent<AudioVolumeChannel>().SetChannel(AudioVolumeChannel.Channel.Sfx);
        }
        // Dragging updates the playing sample's volume immediately without layering sounds.
        if (Time.unscaledTime < nextSfxPreviewTime) return;
        sfxPreview.Play();
        nextSfxPreviewTime = Time.unscaledTime + 0.15f;
    }

    private void EndAudioPreview()
    {
        foreach (var entry in musicPauseOverrides)
            if (entry.Key) entry.Key.ignoreListenerPause = entry.Value;
        musicPauseOverrides.Clear();
        if (sfxPreview) sfxPreview.Stop();
    }

    private void OnDisable() { EndAudioPreview(); }

    private void OnDestroy()
    {
        EndAudioPreview();
        if (musicSlider) musicSlider.onValueChanged.RemoveListener(AudioVolumeChannel.SetMusicVolume);
        if (sfxSlider) sfxSlider.onValueChanged.RemoveListener(ChangeSfxVolume);
        if (backButton) backButton.onClick.RemoveListener(Close);
    }
}

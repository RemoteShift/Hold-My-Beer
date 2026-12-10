using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Serialization;

/// <summary>
/// The first game over screen: the frozen bar blurs, then a red "DEAD" settles
/// into place. After a hold it hands over to whatever comes next, such as the stats screen.
/// Runs on real time, since the game itself is frozen.
/// </summary>
public class DeadScreen : MonoBehaviour
{
    [SerializeField] private GameOverController gameOver;
    [Tooltip("The screen's canvas. Switched off until the player dies.")]
    [SerializeField] private GameObject screenRoot;
    [SerializeField] private CanvasGroup blackout;
    [SerializeField] private CanvasGroup title;

    [SerializeField] private Shader backgroundBlurShader;
    private RenderTexture backgroundTexture;

    [Header("Timing (real seconds)")]
    [FormerlySerializedAs("fadeToBlackSeconds")]
    [SerializeField, Min(0f)] private float backgroundFadeSeconds = 0.2f;
    [SerializeField, Min(0f)] private float titleSeconds = 0.15f;
    [SerializeField, Min(0f)] private float holdSeconds = 0.5f;

    [Tooltip("The title starts this much bigger and shrinks into place as it fades in.")]
    [SerializeField, Min(1f)] private float titleStartScale = 1.3f;

    [Tooltip("Raised once the screen has been held, e.g. to show the stats.")]
    public UnityEvent onFinished = new UnityEvent();

    public bool IsShowing { get; private set; }

    private void Awake()
    {
        if (screenRoot) screenRoot.SetActive(false);
    }

    private void OnEnable()
    {
        if (gameOver) gameOver.onGameOver.AddListener(Show);
    }

    private void OnDisable()
    {
        if (gameOver) gameOver.onGameOver.RemoveListener(Show);
    }

    public void Show()
    {
        if (IsShowing) return;
        IsShowing = true;

        CaptureBackground();
        ApplyBackground(blackout.gameObject);
        StartCoroutine(Play());
    }

    /// <summary>Hides the screen, e.g. when the stats screen takes over.</summary>
    public void Hide()
    {
        if (screenRoot) screenRoot.SetActive(false);
    }

    // Reuse the same frozen view when the stats replace the DEAD title.
    public void ApplyBackground(GameObject target)
    {
        if (!target || !backgroundTexture) return;
        var image = target.GetComponent<Image>();
        if (image) image.enabled = false;
        var child = target.transform.Find("Blurred Camera");
        var raw = child ? child.GetComponent<RawImage>() : null;
        if (!raw)
        {
            var view = new GameObject("Blurred Camera", typeof(RectTransform), typeof(RawImage));
            view.transform.SetParent(target.transform, false);
            view.transform.SetAsFirstSibling();
            raw = view.GetComponent<RawImage>();
            raw.rectTransform.anchorMin = Vector2.zero;
            raw.rectTransform.anchorMax = Vector2.one;
            raw.rectTransform.offsetMin = raw.rectTransform.offsetMax = Vector2.zero;
        }
        raw.texture = backgroundTexture;
        raw.color = Color.white;
        raw.raycastTarget = false;
    }

    private void CaptureBackground()
    {
        var camera = Camera.main;
        if (!camera || !backgroundBlurShader) return;
        var source = RenderTexture.GetTemporary(Mathf.Max(1, camera.pixelWidth),
            Mathf.Max(1, camera.pixelHeight), 24, RenderTextureFormat.ARGB32);
        var scratch = RenderTexture.GetTemporary(Mathf.Max(1, source.width / 2),
            Mathf.Max(1, source.height / 2), 0, RenderTextureFormat.ARGB32);
        scratch.filterMode = FilterMode.Bilinear;
        scratch.wrapMode = TextureWrapMode.Clamp;
        var material = new Material(backgroundBlurShader);
        var previous = RenderTexture.active;
        bool previousSRGB = GL.sRGBWrite;
        var hiddenCanvases = new List<Canvas>();
        try
        {
            // Camera-space HUD also renders in a single-camera request.
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (canvas.enabled && canvas.renderMode != RenderMode.WorldSpace)
                {
                    hiddenCanvases.Add(canvas);
                    canvas.enabled = false;
                }
            // Render only the player's camera, without HUD or death UI.
            RenderPipeline.SubmitRenderRequest(camera,
                new UniversalRenderPipeline.SingleCameraRequest { destination = source });
            backgroundTexture = new RenderTexture(scratch.width, scratch.height, 0, RenderTextureFormat.ARGB32)
            { name = "Death Camera Background", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            backgroundTexture.Create();
            GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Graphics.Blit(source, backgroundTexture);
            for (int i = 0; i < 3; i++)
            {
                material.SetVector("_Direction", new Vector4(2.5f / scratch.width, 0, 0, 0));
                Graphics.Blit(backgroundTexture, scratch, material);
                material.SetVector("_Direction", new Vector4(0, 2.5f / scratch.height, 0, 0));
                Graphics.Blit(scratch, backgroundTexture, material);
            }
        }
        finally
        {
            foreach (var canvas in hiddenCanvases) if (canvas) canvas.enabled = true;
            RenderTexture.active = previous;
            GL.sRGBWrite = previousSRGB;
            RenderTexture.ReleaseTemporary(source);
            RenderTexture.ReleaseTemporary(scratch);
            Destroy(material);
        }
    }

    private void OnDestroy()
    {
        if (backgroundTexture) { backgroundTexture.Release(); Destroy(backgroundTexture); }
    }

    private IEnumerator Play()
    {
        screenRoot.SetActive(true);
        blackout.alpha = 0f;
        title.alpha = 0f;

        for (var t = 0f; t < backgroundFadeSeconds; t += Time.unscaledDeltaTime)
        {
            blackout.alpha = t / backgroundFadeSeconds;
            yield return null;
        }

        blackout.alpha = 1f;

        var titleTransform = title.transform;
        for (var t = 0f; t < titleSeconds; t += Time.unscaledDeltaTime)
        {
            var progress = Mathf.SmoothStep(0f, 1f, t / titleSeconds);
            title.alpha = progress;
            titleTransform.localScale = Vector3.one * Mathf.Lerp(titleStartScale, 1f, progress);
            yield return null;
        }

        title.alpha = 1f;
        titleTransform.localScale = Vector3.one;

        yield return new WaitForSecondsRealtime(holdSeconds);

        onFinished.Invoke();
    }
}

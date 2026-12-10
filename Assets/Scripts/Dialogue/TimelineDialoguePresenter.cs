using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using Yarn.Unity;

/// <summary>Shows one Yarn line per Timeline signal, without pausing the cutscene.</summary>
public sealed class TimelineDialoguePresenter : DialoguePresenterBase
{
    [SerializeField] private DialogueRunner runner;
    [SerializeField] private PlayableDirector director;
    [SerializeField] private CanvasGroup subtitlePanel;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private string startNode = "OpeningCutscene";
    [SerializeField] private Vector2 subtitlePadding = new Vector2(40f, 24f);
    [SerializeField, Min(0f)] private float minimumPanelHeight = 180f;

    private float lastPanelWidth = -1f;
    private string lastLayoutText;

    private int pendingAdvances;
    private int session;
    private bool sessionActive;
    private bool started;
    private bool completed;
    private bool runInFlight;

    private void OnEnable()
    {
        director.played += OnPlayed;
        director.stopped += OnStopped;
        HideSubtitle();
    }

    private void OnDisable()
    {
        director.played -= OnPlayed;
        director.stopped -= OnStopped;
        StopDialogue();
    }

    private void OnPlayed(PlayableDirector source)
    {
        // Play is also raised when resuming: retain the current line in that case.
        if (sessionActive) return;
        sessionActive = true;
        started = false;
        completed = false;
        pendingAdvances = 0;
        HideSubtitle();
    }

    private void OnStopped(PlayableDirector source)
    {
        StopDialogue();
        sessionActive = false;
    }

    /// <summary>First signal starts the node; each later signal advances exactly one line.</summary>
    public void AdvanceDialogue()
    {
        // Ignore edit-mode scrubbing, signals outside playback, and extra signals after the node ends.
        if (!Application.isPlaying || !sessionActive || completed) return;
        if (!started)
        {
            started = true;
            RunSequence(session).Forget();
        }
        else
        {
            // Queue signals arriving while Yarn is preparing the next line.
            pendingAdvances++;
        }
    }

    private async YarnTask RunSequence(int requestedSession)
    {
        // A rapid stop/replay must let the previous runner finish cancelling first.
        await YarnTask.WaitUntil(() => !runInFlight || requestedSession != session);
        if (requestedSession != session) return;
        runInFlight = true;
        try
        {
            await runner.RunDialogue(startNode);
        }
        finally
        {
            runInFlight = false;
            if (requestedSession == session)
            {
                completed = true;
                HideSubtitle();
            }
        }
    }

    public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        int lineSession = session;
        subtitleText.text = line.Text.Text;
        UpdateSubtitleLayout();
        subtitlePanel.alpha = 1f;
        await YarnTask.WaitUntil(() => pendingAdvances > 0 || token.IsNextContentRequested || lineSession != session);
        if (lineSession != session || token.IsNextContentRequested) return;
        pendingAdvances--;
        HideSubtitle();
    }

    private void LateUpdate()
    {
        // Reflow a visible line if the window or canvas width changes during playback.
        if (subtitlePanel && subtitlePanel.alpha > 0f) UpdateSubtitleLayout();
    }

    private void UpdateSubtitleLayout()
    {
        if (!subtitlePanel || !subtitleText) return;
        var panelRect = (RectTransform)subtitlePanel.transform;
        float width = panelRect.rect.width;
        if (Mathf.Approximately(width, lastPanelWidth) && subtitleText.text == lastLayoutText) return;
        lastPanelWidth = width;
        lastLayoutText = subtitleText.text;

        var textRect = subtitleText.rectTransform;
        textRect.offsetMin = subtitlePadding;
        textRect.offsetMax = -subtitlePadding;
        float textWidth = Mathf.Max(1f, width - subtitlePadding.x * 2f);
        float textHeight = subtitleText.GetPreferredValues(subtitleText.text, textWidth, Mathf.Infinity).y;
        panelRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            Mathf.Max(minimumPanelHeight, Mathf.Ceil(textHeight) + subtitlePadding.y * 2f));
    }

    /// <summary>Hides the current line during a gap; the next advance still moves to the next line.</summary>
    public void HideSubtitle()
    {
        if (subtitlePanel) subtitlePanel.alpha = 0f;
        if (subtitleText) subtitleText.text = string.Empty;
    }

    /// <summary>Ends this playback's dialogue. The next cutscene playback starts at the first line.</summary>
    public void StopDialogue()
    {
        session++;
        pendingAdvances = 0;
        completed = true;
        HideSubtitle();
        if (runner) runner.Stop().Forget();
    }

    public override YarnTask OnDialogueCompleteAsync(CancellationToken token)
    {
        HideSubtitle();
        return YarnTask.CompletedTask;
    }
}

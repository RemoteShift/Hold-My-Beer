using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Non-blocking Level 2 hints, remembered across retries for this app session.</summary>
[DisallowMultipleComponent]
public sealed class CocktailTutorial : MonoBehaviour
{
    private static bool heldOnce, completed;
    private CocktailBrewer brewer;
    private PlayerHealth health;
    private IngredientInventory ingredients;
    private BeerInventory beers;
    private GameObject canvasRoot;
    private TMP_Text hint;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => heldOnce = completed = false;

    private void Awake()
    {
        brewer = GetComponent<CocktailBrewer>();
        health = GetComponent<PlayerHealth>();
        ingredients = GetComponent<IngredientInventory>();
        beers = GetComponent<BeerInventory>();
    }

    private void OnEnable()
    {
        brewer.OnMixed += OnUsed;
    }

    private void OnDisable()
    {
        brewer.OnMixed -= OnUsed;
        if (canvasRoot) canvasRoot.SetActive(false);
    }

    private bool CanTeach => SceneManager.GetActiveScene().name == "Level 2" &&
        brewer.isActiveAndEnabled && !completed && (!health || !health.IsDead) &&
        InputHandler.Instance && InputHandler.Instance.isActiveAndEnabled &&
        !InputHandler.Instance.ActionsBlocked && !InputHandler.Instance.PauseInput &&
        Time.timeScale > 0f && !AudioListener.pause;

    private void OnUsed()
    {
        if (CanTeach && brewer.IsCrafting) completed = true;
    }

    private bool CanBrewAny()
    {
        foreach (var recipe in CocktailRecipes.All)
            if (ingredients.CanAfford(recipe, beers, out _)) return true;
        return false;
    }

    private void LateUpdate()
    {
        string text = "";
        if (CanTeach && CanBrewAny())
        {
            if (brewer.IsCrafting)
            {
                heldOnce = true;
                if (!ingredients.CanAfford(brewer.SelectedRecipe, beers, out _))
                    text = InputPromptText.Icon(null, "mouse_scroll") + " Scroll to a cocktail you can brew";
                else
                    text = InputPromptText.Icon(null, "mouse_left") + " Left click to use cocktail";
            }
            else if (!heldOnce)
                text = "Hold " + InputPromptText.Icon(null, "keyboard_q") + " to aim a cocktail";
        }

        if (text.Length == 0)
        {
            if (canvasRoot) canvasRoot.SetActive(false);
            return;
        }
        if (!canvasRoot) CreateHint();
        canvasRoot.SetActive(true);
        hint.text = text;
    }

    private void CreateHint()
    {
        canvasRoot = new GameObject("Cocktail control hints", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasRoot.transform.SetParent(transform, false);
        var canvas = canvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 15;
        var scaler = canvasRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .5f;

        var label = new GameObject("Hints", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(canvasRoot.transform, false);
        hint = label.GetComponent<TextMeshProUGUI>();
        PromptAppearance.Apply(hint);
        hint.fontSize = 24f;
        hint.alignment = TextAlignmentOptions.Center;
        var rect = hint.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0f);
        rect.pivot = new Vector2(.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 100f);
        rect.sizeDelta = new Vector2(900f, 90f);
    }
}

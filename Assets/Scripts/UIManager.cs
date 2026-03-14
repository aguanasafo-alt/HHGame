using UnityEngine;
using TMPro;
using System.Collections;

public class UIManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject dialogPanel;
    public TextMeshProUGUI characterNameText;
    public TextMeshProUGUI dialogContentText;
    public GameObject continueIndicator;

    public GameObject missionPanel;
    public TextMeshProUGUI missionText;
    public CanvasGroup fadeCanvasGroup;

    [Header("Text Colors")]
    public Color linaTextColor = new Color(0.6f, 0.2f, 1.0f);
    public Color playerTextColor = new Color(0.0f, 0.0f, 0.55f);

    [Header("Panel Fade")]
    public float panelFadeDuration = 0.15f;

    [Header("Typewriter")]
    public float typewriterCharDelay = 0.03f;

    public static UIManager Instance;

    private CanvasGroup dialogCanvasGroup;
    private CanvasGroup missionCanvasGroup;
    private Coroutine typewriterRoutine;
    private Coroutine dialogFadeRoutine;
    private Coroutine missionFadeRoutine;
    private string fullDialogText;

    public bool IsTypewriterRunning => typewriterRoutine != null;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        dialogCanvasGroup = dialogPanel.GetComponent<CanvasGroup>() ?? dialogPanel.AddComponent<CanvasGroup>();
        if (missionPanel != null)
            missionCanvasGroup = missionPanel.GetComponent<CanvasGroup>() ?? missionPanel.AddComponent<CanvasGroup>();

        InitPanel(dialogCanvasGroup, dialogPanel);
        if (missionPanel != null) InitPanel(missionCanvasGroup, missionPanel);
        if (continueIndicator != null) continueIndicator.SetActive(false);

        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 1f;
            fadeCanvasGroup.gameObject.SetActive(true);
        }
    }

    void InitPanel(CanvasGroup cg, GameObject panel)
    {
        cg.alpha = 0f;
        cg.interactable = false;
        cg.blocksRaycasts = false;
        panel.SetActive(false);
    }

    // --- Dialog ---

    public void ShowDialog(Actor actor, string characterName, string text, bool isThought)
    {
        dialogContentText.color = actor == Actor.Lina ? linaTextColor : playerTextColor;
        dialogContentText.fontStyle = isThought ? FontStyles.Italic : FontStyles.Bold;
        characterNameText.text = characterName;

        if (continueIndicator != null) continueIndicator.SetActive(false);

        dialogPanel.SetActive(true);
        if (dialogFadeRoutine != null) StopCoroutine(dialogFadeRoutine);
        dialogFadeRoutine = StartCoroutine(FadePanelProcess(dialogCanvasGroup, 1f, panelFadeDuration));

        fullDialogText = text;
        if (typewriterRoutine != null) StopCoroutine(typewriterRoutine);
        typewriterRoutine = StartCoroutine(TypewriterProcess(text));
    }

    // Instantly completes the typewriter — first click finishes text, second click advances
    public void CompleteTypewriter()
    {
        if (typewriterRoutine != null) { StopCoroutine(typewriterRoutine); typewriterRoutine = null; }
        dialogContentText.text = fullDialogText;
        if (continueIndicator != null) continueIndicator.SetActive(true);
    }

    public void HideDialog()
    {
        if (typewriterRoutine != null) { StopCoroutine(typewriterRoutine); typewriterRoutine = null; }
        if (continueIndicator != null) continueIndicator.SetActive(false);
        if (dialogFadeRoutine != null) StopCoroutine(dialogFadeRoutine);
        dialogFadeRoutine = StartCoroutine(FadePanelProcess(dialogCanvasGroup, 0f, panelFadeDuration, dialogPanel));
    }

    IEnumerator TypewriterProcess(string text)
    {
        dialogContentText.text = "";
        foreach (char c in text)
        {
            dialogContentText.text += c;
            yield return new WaitForSeconds(typewriterCharDelay);
        }
        typewriterRoutine = null;
        if (continueIndicator != null) continueIndicator.SetActive(true);
    }

    // --- Mission ---

    public void ShowMission(string text)
    {
        if (missionPanel == null) return;
        missionText.text = text;
        missionPanel.SetActive(true);
        if (missionFadeRoutine != null) StopCoroutine(missionFadeRoutine);
        missionFadeRoutine = StartCoroutine(FadePanelProcess(missionCanvasGroup, 1f, panelFadeDuration));
    }

    public void HideMission()
    {
        if (missionPanel == null) return;
        if (missionFadeRoutine != null) StopCoroutine(missionFadeRoutine);
        missionFadeRoutine = StartCoroutine(FadePanelProcess(missionCanvasGroup, 0f, panelFadeDuration, missionPanel));
    }

    // --- Panel fade helper ---

    IEnumerator FadePanelProcess(CanvasGroup cg, float targetAlpha, float duration, GameObject disableOnComplete = null)
    {
        float startAlpha = cg.alpha;
        float t = 0f;
        cg.interactable = targetAlpha > 0f;
        cg.blocksRaycasts = targetAlpha > 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            cg.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
            yield return null;
        }
        cg.alpha = targetAlpha;
        if (disableOnComplete != null && targetAlpha == 0f) disableOnComplete.SetActive(false);
    }

    // --- Scene fade (used by SceneDirector) ---

    public IEnumerator FadeProcess(float startAlpha, float endAlpha, float duration)
    {
        if (fadeCanvasGroup == null) yield break;
        fadeCanvasGroup.gameObject.SetActive(true);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
            yield return null;
        }
        fadeCanvasGroup.alpha = endAlpha;
        if (endAlpha == 0f) fadeCanvasGroup.gameObject.SetActive(false);
    }
}

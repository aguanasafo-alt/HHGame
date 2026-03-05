using UnityEngine;
using TMPro;
using System.Collections;

public class UIManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject dialogPanel;
    public TextMeshProUGUI characterNameText;
    public TextMeshProUGUI dialogContentText;

    // NEW: Mission UI
    public GameObject missionPanel;
    public TextMeshProUGUI missionText;
    public CanvasGroup fadeCanvasGroup;

    [Header("Text Colors")]
    // Defaulting to a Purple and a Dark Blue, but you can change these in Inspector!
    public Color linaTextColor = new Color(0.6f, 0.2f, 1.0f); // Purple
    public Color playerTextColor = new Color(0.0f, 0.0f, 0.55f); // Dark Blue

    public static UIManager Instance;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        HideDialog();
        HideMission(); 

        if (fadeCanvasGroup != null) 
        {
            fadeCanvasGroup.alpha = 1f; // 1 = Black, 0 = Clear
            fadeCanvasGroup.gameObject.SetActive(true);
        }
    }

    public void ShowDialog(string characterName, string text, bool isThought)
    {
        dialogPanel.SetActive(true);
        characterNameText.text = characterName;
        dialogContentText.text = text;

        // 1. SET COLOR based on who is speaking
        if (characterName == "Lina")
        {
            dialogContentText.color = linaTextColor;
        }
        else // Assumes it is Jose/Player
        {
            dialogContentText.color = playerTextColor;
        }

        // 2. SET STYLE based on if it's a thought or speech
        if (isThought)
        {
            dialogContentText.fontStyle = FontStyles.Italic;
        }
        else
        {
            dialogContentText.fontStyle = FontStyles.Bold;
        }
    }

    public void HideDialog()
    {
        dialogPanel.SetActive(false);
    }

    public void ShowMission(string text)
    {
        if (missionPanel != null)
        {
            missionPanel.SetActive(true);
            missionText.text = text;
        }
    }

    public void HideMission()
    {
        if (missionPanel != null) missionPanel.SetActive(false);
    }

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
        
        // If we faded to Clear (0), we can disable the object so it doesn't block clicks
        if (endAlpha == 0f) fadeCanvasGroup.gameObject.SetActive(false);
    }
}
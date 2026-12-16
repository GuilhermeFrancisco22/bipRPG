using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CreditsPanel : MonoBehaviour
{
    [Header("Dados")]
    public CreditsData creditsData;
    public MainMenu mainMenu;

    [Header("Interface")]
    public ScrollRect scrollRect;
    public RectTransform content;
    public TMP_Text creditsText;
    public Button closeButton;

    [Header("Rolagem")]
    [Min(0f)] public float scrollSpeed = 35f;

    private void OnEnable()
    {
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(CloseCredits);
        }

        if (creditsData == null)
        {
            Debug.LogError("CreditsPanel precisa de um CreditsData vinculado.", this);
            return;
        }

        if (scrollRect == null || content == null || creditsText == null)
        {
            Debug.LogError("CreditsPanel precisa do ScrollRect, conteúdo e texto vinculados.", this);
            return;
        }

        creditsText.text = BuildCreditsText();
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 0f;
    }

    private void OnDisable()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseCredits);
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            if (mainMenu == null)
            {
                Debug.LogError("CreditsPanel precisa de um MainMenu para fechar com Esc.", this);
                return;
            }

            CloseCredits();
            return;
        }

        if (scrollRect == null || content == null || scrollRect.viewport == null)
        {
            return;
        }

        float scrollableHeight = content.rect.height - scrollRect.viewport.rect.height;
        if (scrollableHeight <= 0f)
        {
            scrollRect.verticalNormalizedPosition = 1f;
            return;
        }

        float normalizedSpeed = Mathf.Max(0f, scrollSpeed) / scrollableHeight;
        scrollRect.verticalNormalizedPosition = Mathf.MoveTowards(
            scrollRect.verticalNormalizedPosition,
            1f,
            normalizedSpeed * Time.unscaledDeltaTime);
    }

    private void CloseCredits()
    {
        if (mainMenu == null)
        {
            Debug.LogError("CreditsPanel precisa de um MainMenu para voltar ao menu.", this);
            return;
        }

        mainMenu.CloseCredits();
    }

    private string BuildCreditsText()
    {
        if (creditsData.sections == null || creditsData.sections.Count == 0)
        {
            Debug.LogError("CreditsData precisa conter ao menos uma seção.", creditsData);
            return string.Empty;
        }

        StringBuilder text = new StringBuilder();
        foreach (CreditsData.Section section in creditsData.sections)
        {
            if (section == null)
            {
                Debug.LogError("CreditsData contém uma seção nula.", creditsData);
                continue;
            }

            if (!string.IsNullOrWhiteSpace(section.title))
            {
                text.Append("<b>")
                    .Append(EscapeRichText(section.title))
                    .Append("</b>\n");
            }

            if (section.lines != null)
            {
                foreach (string line in section.lines)
                {
                    text.Append(EscapeRichText(line ?? string.Empty)).Append('\n');
                }
            }

            text.Append('\n');
        }

        return text.ToString();
    }

    private static string EscapeRichText(string value)
    {
        return value
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;");
    }
}

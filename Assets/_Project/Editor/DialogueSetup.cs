using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class DialogueSetup : EditorWindow
{
    [MenuItem("BipRPG/Dialogue/Criar Sistema de Diálogo")]
    private static void CriarSistemaDialogo()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abra uma cena antes de criar o sistema de diálogo.");
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Criar Sistema de Diálogo");

        Canvas canvas = FindOverlayCanvas(scene);
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("DialogueCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasObj, "Criar Canvas de Diálogo");
            canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
        }

        Transform panelTransform = canvas.transform.Find("DialoguePanel");
        GameObject panelObj;
        if (panelTransform != null)
        {
            panelObj = panelTransform.gameObject;
        }
        else
        {
            panelObj = new GameObject("DialoguePanel", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(panelObj, "Criar DialoguePanel");
            panelObj.transform.SetParent(canvas.transform, false);

            RectTransform rect = panelObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 28f);
            rect.sizeDelta = new Vector2(0f, 230f);

            Image image = panelObj.GetComponent<Image>();
            image.color = new Color(0.025f, 0.04f, 0.07f, 0.92f);
            image.raycastTarget = false;
        }
        panelObj.SetActive(false);

        TMP_Text nameText = null;
        Transform nameTransform = panelObj.transform.Find("NameText");
        if (nameTransform != null)
        {
            nameText = nameTransform.GetComponent<TMP_Text>();
        }

        if (nameText == null)
        {
            GameObject nameObj;
            if (nameTransform == null)
            {
                nameObj = new GameObject("NameText", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(nameObj, "Criar NameText");
                nameObj.transform.SetParent(panelObj.transform, false);
                nameTransform = nameObj.transform;
            }
            else
            {
                nameObj = nameTransform.gameObject;
            }

            nameText = nameObj.GetComponent<TMP_Text>();
            if (nameText == null)
            {
                nameText = Undo.AddComponent<TextMeshProUGUI>(nameObj);
            }

            RectTransform nameRect = nameObj.GetComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0f, 1f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.pivot = new Vector2(0.5f, 1f);
            nameRect.anchoredPosition = new Vector2(0f, -24f);
            nameRect.sizeDelta = new Vector2(-72f, 48f);

            nameText.fontSize = 32f;
            nameText.fontStyle = FontStyles.Bold;
            nameText.color = Color.white;
            nameText.alignment = TextAlignmentOptions.TopLeft;
            nameText.raycastTarget = false;
            nameText.text = "Nome";
        }

        TMP_Text lineText = null;
        Transform lineTransform = panelObj.transform.Find("LineText");
        if (lineTransform != null)
        {
            lineText = lineTransform.GetComponent<TMP_Text>();
        }

        if (lineText == null)
        {
            GameObject lineObj;
            if (lineTransform == null)
            {
                lineObj = new GameObject("LineText", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(lineObj, "Criar LineText");
                lineObj.transform.SetParent(panelObj.transform, false);
                lineTransform = lineObj.transform;
            }
            else
            {
                lineObj = lineTransform.gameObject;
            }

            lineText = lineObj.GetComponent<TMP_Text>();
            if (lineText == null)
            {
                lineText = Undo.AddComponent<TextMeshProUGUI>(lineObj);
            }

            RectTransform lineRect = lineObj.GetComponent<RectTransform>();
            lineRect.anchorMin = Vector2.zero;
            lineRect.anchorMax = Vector2.one;
            lineRect.offsetMin = new Vector2(36f, 24f);
            lineRect.offsetMax = new Vector2(-36f, -72f);

            lineText.fontSize = 27f;
            lineText.color = Color.white;
            lineText.alignment = TextAlignmentOptions.TopLeft;
            lineText.raycastTarget = false;
            lineText.text = "Fala";
        }

        Transform dialogueUITransform = canvas.transform.Find("DialogueUI");
        GameObject dialogueUIObj;
        DialogueUI dialogueUI;
        if (dialogueUITransform != null)
        {
            dialogueUIObj = dialogueUITransform.gameObject;
            dialogueUI = dialogueUIObj.GetComponent<DialogueUI>();
            if (dialogueUI == null)
            {
                dialogueUI = Undo.AddComponent<DialogueUI>(dialogueUIObj);
            }
        }
        else
        {
            dialogueUIObj = new GameObject("DialogueUI");
            Undo.RegisterCreatedObjectUndo(dialogueUIObj, "Criar DialogueUI");
            dialogueUIObj.transform.SetParent(canvas.transform, false);
            dialogueUI = Undo.AddComponent<DialogueUI>(dialogueUIObj);
        }

        Undo.RecordObject(dialogueUI, "Configurar DialogueUI");
        dialogueUI.dialoguePanel = panelObj;
        dialogueUI.nameText = nameText;
        dialogueUI.lineText = lineText;

        PlayerMovement playerMovement = FindPlayerMovement(scene);
        if (playerMovement != null)
        {
            dialogueUI.playerMovement = playerMovement;
        }
        else
        {
            Debug.LogWarning("PlayerMovement (Bip) não encontrado na cena.");
        }

        EditorUtility.SetDirty(dialogueUI);
        EditorUtility.SetDirty(panelObj);
        EditorUtility.SetDirty(nameText);
        EditorUtility.SetDirty(lineText);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log("Sistema de diálogo criado com sucesso!", dialogueUIObj);
    }

    [MenuItem("BipRPG/Dialogue/Criar Sistema de Diálogo", true)]
    private static bool CanCreateDialogueSystem()
    {
        Scene scene = SceneManager.GetActiveScene();
        return scene.IsValid() &&
               scene.isLoaded &&
               !EditorApplication.isPlayingOrWillChangePlaymode &&
               FindPlayerMovement(scene) != null;
    }

    private static Canvas FindOverlayCanvas(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
            {
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    return canvas;
                }
            }
        }

        return null;
    }

    private static PlayerMovement FindPlayerMovement(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (PlayerMovement candidate in root.GetComponentsInChildren<PlayerMovement>(true))
            {
                if (candidate.GetComponentInParent<TrainingDummy>() != null)
                {
                    continue;
                }

                Transform ancestor = candidate.transform;
                while (ancestor != null)
                {
                    if (ancestor.name == "Bip" || ancestor.CompareTag("Player"))
                    {
                        return candidate;
                    }

                    ancestor = ancestor.parent;
                }
            }
        }

        return null;
    }
}
using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;

[System.Serializable]
public class UISetupHelper : MonoBehaviour
{
    [Header("Auto-Setup UI")]
    [SerializeField] private bool setupUI = false;
    
    [Header("References")]
    public Canvas mainCanvas;
    public ObjectDetectionManager detectionManager;
    
    [Header("UI Colors")]
    public Color buttonColor = new Color(0.29f, 0.56f, 0.89f, 1f); // Blue
    public Color buttonTextColor = Color.white;
    public Color panelColor = new Color(0f, 0f, 0f, 0.8f); // Semi-transparent black
    public Color statusTextColor = Color.white;
    
    // Add this flag to prevent multiple executions
    private bool isCreatingUI = false;
    
    void OnValidate()
    {
        if (setupUI && !isCreatingUI && !Application.isPlaying)
        {
            setupUI = false;
            // Use EditorApplication.delayCall to ensure proper execution
            EditorApplication.delayCall += CreateCompleteUI;
        }
    }
    
    [ContextMenu("Setup Complete UI")]
    public void CreateCompleteUI()
    {
        if (Application.isPlaying || isCreatingUI) return;
        
        isCreatingUI = true;
        
        try
        {
            Debug.Log("Setting up AR Object Detection UI...");
            
            // Find detection manager if not assigned
            if (detectionManager == null)
            {
                detectionManager = FindObjectOfType<ObjectDetectionManager>();
                if (detectionManager != null)
                {
                    Debug.Log("✅ Found ObjectDetectionManager automatically");
                }
                else
                {
                    Debug.LogWarning("⚠️ ObjectDetectionManager not found! Please assign it manually.");
                }
            }
            
            // Create main canvas if it doesn't exist
            if (mainCanvas == null)
            {
                CreateMainCanvas();
            }
            
            // Verify canvas was created successfully
            if (mainCanvas == null)
            {
                Debug.LogError("Failed to create or find main canvas!");
                return;
            }
            
            // Clear existing UI elements to avoid duplicates
            ClearExistingUI();
            
            // Create all UI elements with null checks
            Debug.Log("Creating UI elements...");
            CreateCameraPreview();
            CreateCaptureButton();
            CreateStatusText();
            CreateLoadingPanel();
            CreateResultPanel();
            CreateBoundingBoxParent();
            
            // CRITICAL: Setup button connections AFTER UI creation
            SetupButtonConnections();
            
            // Mark scene as dirty to save changes
            EditorUtility.SetDirty(gameObject);
            if (mainCanvas != null)
                EditorUtility.SetDirty(mainCanvas.gameObject);
            if (detectionManager != null)
                EditorUtility.SetDirty(detectionManager.gameObject);
            
            Debug.Log("✅ UI Setup Complete! Created all UI elements and connected buttons.");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error during UI setup: {e.Message}\n{e.StackTrace}");
        }
        finally
        {
            isCreatingUI = false;
        }
    }
    
    void ClearExistingUI()
    {
        if (mainCanvas == null) return;
        
        // Remove existing UI elements to avoid duplicates
        Transform[] children = new Transform[mainCanvas.transform.childCount];
        for (int i = 0; i < mainCanvas.transform.childCount; i++)
        {
            children[i] = mainCanvas.transform.GetChild(i);
        }
        
        foreach (Transform child in children)
        {
            DestroyImmediate(child.gameObject);
        }
        
        Debug.Log("Cleared existing UI elements");
    }
    
    void CreateMainCanvas()
    {
        // First check if there's already a canvas in the scene
        Canvas existingCanvas = FindObjectOfType<Canvas>();
        if (existingCanvas != null && existingCanvas.name.Contains("AR"))
        {
            mainCanvas = existingCanvas;
            Debug.Log("Found existing AR Canvas");
            return;
        }
        
        GameObject canvasGO = new GameObject("AR Canvas");
        mainCanvas = canvasGO.AddComponent<Canvas>();
        
        if (mainCanvas == null)
        {
            Debug.LogError("Failed to add Canvas component!");
            return;
        }
        
        mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        mainCanvas.sortingOrder = 10;
        
        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        
        canvasGO.AddComponent<GraphicRaycaster>();
        
        Debug.Log("Created main canvas");
    }
    
    void CreateCameraPreview()
    {
        GameObject previewGO = new GameObject("Camera Preview");
        previewGO.transform.SetParent(mainCanvas.transform, false);
        
        RawImage rawImage = previewGO.AddComponent<RawImage>();
        rawImage.color = new Color(0.2f, 0.2f, 0.2f, 1f); // Dark gray placeholder
        
        RectTransform rect = previewGO.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        
        Debug.Log("✓ Created camera preview");
    }
    
    void CreateCaptureButton()
    {
        GameObject buttonGO = new GameObject("Capture Button");
        buttonGO.transform.SetParent(mainCanvas.transform, false);
        
        // Add Image component first, then Button
        Image buttonImage = buttonGO.AddComponent<Image>();
        buttonImage.color = buttonColor;
        
        Button button = buttonGO.AddComponent<Button>();
        
        // Create button text
        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(buttonGO.transform, false);
        
        Text buttonText = textGO.AddComponent<Text>();
        buttonText.text = "CAPTURE & DETECT";
        buttonText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        buttonText.fontSize = 24;
        buttonText.color = buttonTextColor;
        buttonText.alignment = TextAnchor.MiddleCenter;
        
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        
        // Position button
        RectTransform buttonRect = buttonGO.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0f);
        buttonRect.anchorMax = new Vector2(0.5f, 0f);
        buttonRect.anchoredPosition = new Vector2(0, 120);
        buttonRect.sizeDelta = new Vector2(300, 80);
        
        Debug.Log("✓ Created capture button");
    }
    
    void CreateStatusText()
    {
        GameObject statusGO = new GameObject("Status Text");
        statusGO.transform.SetParent(mainCanvas.transform, false);
        
        Text statusText = statusGO.AddComponent<Text>();
        statusText.text = "Ready to capture";
        statusText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        statusText.fontSize = 28;
        statusText.color = statusTextColor;
        statusText.alignment = TextAnchor.MiddleCenter;
        
        // Add outline for better visibility
        Outline outline = statusGO.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2, 2);
        
        RectTransform rect = statusGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(0, -100);
        rect.sizeDelta = new Vector2(-40, 60);
        
        Debug.Log("✓ Created status text");
    }
    
    void CreateLoadingPanel()
    {
        GameObject panelGO = new GameObject("Loading Panel");
        panelGO.transform.SetParent(mainCanvas.transform, false);
        
        Image panelImage = panelGO.AddComponent<Image>();
        panelImage.color = panelColor;
        
        RectTransform panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        
        // Create loading text
        GameObject textGO = new GameObject("Loading Text");
        textGO.transform.SetParent(panelGO.transform, false);
        
        Text loadingText = textGO.AddComponent<Text>();
        loadingText.text = "Processing Image...";
        loadingText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        loadingText.fontSize = 32;
        loadingText.color = Color.white;
        loadingText.alignment = TextAnchor.MiddleCenter;
        
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        
        panelGO.SetActive(false);
        
        Debug.Log("✓ Created loading panel");
    }
    
    void CreateResultPanel()
    {
        GameObject panelGO = new GameObject("Result Panel");
        panelGO.transform.SetParent(mainCanvas.transform, false);
        
        Image panelImage = panelGO.AddComponent<Image>();
        panelImage.color = panelColor;
        
        RectTransform panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(600, 800);
        
        // Create result image
        GameObject imageGO = new GameObject("Result Image");
        imageGO.transform.SetParent(panelGO.transform, false);
        
        RawImage resultImage = imageGO.AddComponent<RawImage>();
        
        RectTransform imageRect = imageGO.GetComponent<RectTransform>();
        imageRect.anchorMin = new Vector2(0.1f, 0.5f);
        imageRect.anchorMax = new Vector2(0.9f, 0.9f);
        imageRect.offsetMin = Vector2.zero;
        imageRect.offsetMax = Vector2.zero;
        
        // Create result text
        GameObject textGO = new GameObject("Result Text");
        textGO.transform.SetParent(panelGO.transform, false);
        
        Text resultText = textGO.AddComponent<Text>();
        resultText.text = "Detection Results";
        resultText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        resultText.fontSize = 20;
        resultText.color = Color.white;
        resultText.alignment = TextAnchor.UpperLeft;
        
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.1f, 0.1f);
        textRect.anchorMax = new Vector2(0.9f, 0.45f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        
        // Create close button
        GameObject closeButtonGO = new GameObject("Close Button");
        closeButtonGO.transform.SetParent(panelGO.transform, false);
        
        // Add Image component first, then Button
        Image closeButtonImage = closeButtonGO.AddComponent<Image>();
        closeButtonImage.color = new Color(0.8f, 0.2f, 0.2f, 1f); // Red
        
        Button closeButton = closeButtonGO.AddComponent<Button>();
        
        GameObject closeTextGO = new GameObject("Text");
        closeTextGO.transform.SetParent(closeButtonGO.transform, false);
        
        Text closeText = closeTextGO.AddComponent<Text>();
        closeText.text = "CLOSE";
        closeText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        closeText.fontSize = 20;
        closeText.color = Color.white;
        closeText.alignment = TextAnchor.MiddleCenter;
        
        RectTransform closeTextRect = closeTextGO.GetComponent<RectTransform>();
        closeTextRect.anchorMin = Vector2.zero;
        closeTextRect.anchorMax = Vector2.one;
        closeTextRect.offsetMin = Vector2.zero;
        closeTextRect.offsetMax = Vector2.zero;
        
        RectTransform closeButtonRect = closeButtonGO.GetComponent<RectTransform>();
        closeButtonRect.anchorMin = new Vector2(0.3f, 0.02f);
        closeButtonRect.anchorMax = new Vector2(0.7f, 0.08f);
        closeButtonRect.offsetMin = Vector2.zero;
        closeButtonRect.offsetMax = Vector2.zero;
        
        panelGO.SetActive(false);
        
        Debug.Log("✓ Created result panel with close button");
    }
    
    void CreateBoundingBoxParent()
    {
        GameObject parentGO = new GameObject("Bounding Box Parent");
        parentGO.transform.SetParent(mainCanvas.transform, false);
        
        RectTransform rect = parentGO.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        
        Debug.Log("✓ Created bounding box parent");
    }
    
    // CRITICAL: Setup button connections after UI creation
    void SetupButtonConnections()
    {
        if (detectionManager == null)
        {
            Debug.LogError("❌ Cannot setup button connections - ObjectDetectionManager is null!");
            return;
        }
        
        Debug.Log("🔗 Setting up button connections...");
        
        // Find and assign UI components
        RawImage cameraPreview = mainCanvas.GetComponentInChildren<RawImage>();
        if (cameraPreview != null && cameraPreview.name == "Camera Preview")
        {
            detectionManager.cameraPreview = cameraPreview;
            Debug.Log("✅ Camera preview assigned");
        }
        
        // Find capture button
        Button[] buttons = mainCanvas.GetComponentsInChildren<Button>(true);
        foreach (Button btn in buttons)
        {
            if (btn.name == "Capture Button")
            {
                detectionManager.captureButton = btn;
                Debug.Log("✅ Capture button assigned");
                break;
            }
        }
        
        // Find close button
        foreach (Button btn in buttons)
        {
            if (btn.name == "Close Button")
            {
                detectionManager.closeButton = btn;
                Debug.Log("✅ Close button assigned");
                break;
            }
        }
        
        // Find status text
        Text[] texts = mainCanvas.GetComponentsInChildren<Text>(true);
        foreach (Text txt in texts)
        {
            if (txt.name == "Status Text")
            {
                detectionManager.statusText = txt;
                Debug.Log("✅ Status text assigned");
                break;
            }
        }
        
        // Find result text
        foreach (Text txt in texts)
        {
            if (txt.name == "Result Text")
            {
                detectionManager.resultText = txt;
                Debug.Log("✅ Result text assigned");
                break;
            }
        }
        
        // Find result image
        RawImage[] images = mainCanvas.GetComponentsInChildren<RawImage>(true);
        foreach (RawImage img in images)
        {
            if (img.name == "Result Image")
            {
                detectionManager.resultImage = img;
                Debug.Log("✅ Result image assigned");
                break;
            }
        }
        
        // Find panels
        Transform loadingPanel = mainCanvas.transform.Find("Loading Panel");
        if (loadingPanel != null)
        {
            detectionManager.loadingPanel = loadingPanel.gameObject;
            Debug.Log("✅ Loading panel assigned");
        }
        
        Transform resultPanel = mainCanvas.transform.Find("Result Panel");
        if (resultPanel != null)
        {
            detectionManager.resultPanel = resultPanel.gameObject;
            Debug.Log("✅ Result panel assigned");
        }
        
        // Find bounding box parent
        Transform bboxParent = mainCanvas.transform.Find("Bounding Box Parent");
        if (bboxParent != null)
        {
            detectionManager.boundingBoxParent = bboxParent;
            detectionManager.arCanvas = mainCanvas;
            Debug.Log("✅ Bounding box parent assigned");
        }
        
        Debug.Log("🔗 Button connections setup complete!");
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(UISetupHelper))]
public class UISetupHelperEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        GUILayout.Space(10);
        
        UISetupHelper helper = (UISetupHelper)target;
        
        if (GUILayout.Button("Setup Complete UI", GUILayout.Height(40)))
        {
            helper.CreateCompleteUI();
        }
        
        GUILayout.Space(5);
        
        if (GUILayout.Button("Find Detection Manager"))
        {
            helper.detectionManager = FindObjectOfType<ObjectDetectionManager>();
            if (helper.detectionManager != null)
            {
                Debug.Log("Found ObjectDetectionManager!");
                EditorUtility.SetDirty(helper);
            }
            else
            {
                Debug.LogWarning("ObjectDetectionManager not found in scene.");
            }
        }
        
        GUILayout.Space(5);
        
        if (GUILayout.Button("Test Button Connections"))
        {
            if (helper.detectionManager != null)
            {
                Debug.Log("=== TESTING BUTTON CONNECTIONS ===");
                Debug.Log($"Capture Button: {(helper.detectionManager.captureButton != null ? "✅" : "❌")}");
                Debug.Log($"Close Button: {(helper.detectionManager.closeButton != null ? "✅" : "❌")}");
                Debug.Log($"Result Panel: {(helper.detectionManager.resultPanel != null ? "✅" : "❌")}");
                Debug.Log($"Status Text: {(helper.detectionManager.statusText != null ? "✅" : "❌")}");
                
                // Test manual close
                if (helper.detectionManager.closeButton != null)
                {
                    Debug.Log("📝 Close button found - testing manual trigger...");
                    helper.detectionManager.CloseResults();
                }
            }
            else
            {
                Debug.LogWarning("ObjectDetectionManager not assigned!");
            }
        }
        
        GUILayout.Space(5);
        
        if (GUILayout.Button("Clear All UI"))
        {
            if (helper.mainCanvas != null)
            {
                DestroyImmediate(helper.mainCanvas.gameObject);
                helper.mainCanvas = null;
                if (helper.detectionManager != null)
                {
                    // Clear references
                    helper.detectionManager.captureButton = null;
                    helper.detectionManager.closeButton = null;
                    helper.detectionManager.resultPanel = null;
                    helper.detectionManager.statusText = null;
                    EditorUtility.SetDirty(helper.detectionManager);
                }
                EditorUtility.SetDirty(helper);
                Debug.Log("Cleared all UI elements");
            }
        }
    }
}
#endif

#endif
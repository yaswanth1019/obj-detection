using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System.IO;
using System;

[System.Serializable]
public class DetectionResult
{
    public string filename;
    public ImageSize image_size;
    public Prediction prediction;
}

[System.Serializable]
public class ImageSize
{
    public int width;
    public int height;
}

[System.Serializable]
public class Prediction
{
    public int class_id;
    public int coco_category_id;
    public string class_name;
    public float confidence;
    public BoundingBox bbox;
}

[System.Serializable]
public class BoundingBox
{
    public float[] raw;
    public float[] scaled;
    public string format;
}

public class ObjectDetectionManager : MonoBehaviour
{
    [Header("AR Components")]
    public ARCameraManager arCameraManager;
    public Camera arCamera;
    public ARImageCapture arImageCapture;

    [Header("UI Components")]
    public Button captureButton;
    public Text statusText;
    public Text resultText;
    public RawImage resultImage;
    public GameObject loadingPanel;
    public GameObject resultPanel;
    public RawImage cameraPreview;
    
    [Header("UI Buttons")]
    public Button closeButton;

    [Header("API Configuration")]
    public string apiBaseUrl = "http://localhost:8000/";
    [Range(0.1f, 1.0f)]
    public float confidenceThreshold = 0.5f;

    [Header("Detection Visualization")]
    public GameObject boundingBoxPrefab;
    public Transform boundingBoxParent;
    public Canvas arCanvas;

    [Header("Debug Settings")]
    public bool enableDebugLogs = true;
    public Text debugText;

    private Texture2D capturedTexture;
    private List<GameObject> currentBoundingBoxes = new List<GameObject>();
    private bool isProcessing = false;
    private ARCameraBackground arCameraBackground;
    private ARSession arSession;
    private ARSessionOrigin arSessionOrigin;

    void Start()
    {
        Debug.Log("=== OBJECTDETECTIONMANAGER START ===");
        LogDebug("ObjectDetectionManager: Start() called");
        
        // Initialize AR components first
        InitializeARComponents();
        
        // Setup UI
        InitializeUI();
        
        UpdateStatus("Initializing AR...");
        UpdateDebugInfo("Starting AR initialization...");
        
        // FORCE show initial debug info
        Debug.Log("=== INITIAL STATE CHECK ===");
        Debug.Log($"Capture Button: {(captureButton != null ? "✅ FOUND" : "❌ NULL")}");
        Debug.Log($"Close Button: {(closeButton != null ? "✅ FOUND" : "❌ NULL")}");
        Debug.Log($"Status Text: {(statusText != null ? "✅ FOUND" : "❌ NULL")}");
        Debug.Log($"Result Panel: {(resultPanel != null ? "✅ FOUND" : "❌ NULL")}");
        Debug.Log($"Loading Panel: {(loadingPanel != null ? "✅ FOUND" : "❌ NULL")}");
        Debug.Log($"API Base URL: {apiBaseUrl}");
    }

    void InitializeARComponents()
    {
        LogDebug("Initializing AR Components...");

        // Find AR Session
        if (arSession == null)
        {
            arSession = FindObjectOfType<ARSession>();
            LogDebug($"AR Session found: {arSession != null}");
        }

        // Find AR Session Origin
        if (arSessionOrigin == null)
        {
            arSessionOrigin = FindObjectOfType<ARSessionOrigin>();
            LogDebug($"AR Session Origin found: {arSessionOrigin != null}");
        }

        // Find AR Camera Manager
        if (arCameraManager == null)
        {
            arCameraManager = FindObjectOfType<ARCameraManager>();
            LogDebug($"AR Camera Manager found: {arCameraManager != null}");
        }

        // Find AR Camera
        if (arCamera == null)
        {
            if (arCameraManager != null)
            {
                arCamera = arCameraManager.GetComponent<Camera>();
                LogDebug($"AR Camera found via ARCameraManager: {arCamera != null}");
            }
            
            if (arCamera == null)
            {
                Camera[] cameras = FindObjectsOfType<Camera>();
                foreach (Camera cam in cameras)
                {
                    if (cam.GetComponent<ARCameraManager>() != null || 
                        cam.GetComponent<ARCameraBackground>() != null)
                    {
                        arCamera = cam;
                        LogDebug($"AR Camera found via AR components: {arCamera != null}");
                        break;
                    }
                }
            }
            
            if (arCamera == null)
            {
                arCamera = Camera.main;
                LogDebug($"Using main camera as fallback: {arCamera != null}");
            }
        }

        // Get AR Camera Background component
        if (arCameraManager != null)
        {
            arCameraBackground = arCameraManager.GetComponent<ARCameraBackground>();
            LogDebug($"AR Camera Background found: {arCameraBackground != null}");
            
            if (arCameraBackground != null)
            {
                arCameraBackground.enabled = true;
                LogDebug("AR Camera Background enabled");
            }
        }

        // Find AR Image Capture
        if (arImageCapture == null)
        {
            arImageCapture = FindObjectOfType<ARImageCapture>();
            LogDebug($"AR Image Capture found: {arImageCapture != null}");
        }

        DebugARSetup();
    }

    void DebugARSetup()
    {
        LogDebug("=== AR SETUP DEBUG ===");
        LogDebug($"AR Session: {(arSession != null ? "✓" : "✗")}");
        LogDebug($"AR Session Origin: {(arSessionOrigin != null ? "✓" : "✗")}");
        LogDebug($"AR Camera Manager: {(arCameraManager != null ? "✓" : "✗")}");
        LogDebug($"AR Camera: {(arCamera != null ? "✓" : "✗")}");
        LogDebug($"AR Camera Background: {(arCameraBackground != null ? "✓" : "✗")}");
        
        if (arCamera != null)
        {
            LogDebug($"Camera Clear Flags: {arCamera.clearFlags}");
            LogDebug($"Camera Culling Mask: {arCamera.cullingMask}");
            LogDebug($"Camera Depth: {arCamera.depth}");
        }
        
        if (arCameraBackground != null)
        {
            LogDebug($"Background Enabled: {arCameraBackground.enabled}");
            LogDebug($"Background Material: {(arCameraBackground.material != null ? "✓" : "✗")}");
        }
    }

    void InitializeUI()
    {
        Debug.Log("=== INITIALIZING UI ===");
        
        // Setup capture button
        if (captureButton != null)
        {   
            captureButton.onClick.RemoveAllListeners();
            captureButton.onClick.AddListener(CaptureAndDetect);
            captureButton.interactable = true;
            
            LogDebug("✅ Capture button listener added and enabled");
            Debug.Log("✅ CAPTURE BUTTON SETUP COMPLETE");
        }
        else
        {
            // Try to find it
            captureButton = FindButtonByName("Capture Button");
            if (captureButton != null)
            {
                captureButton.onClick.RemoveAllListeners();
                captureButton.onClick.AddListener(CaptureAndDetect);
                captureButton.interactable = true;
                LogDebug("✅ Found and setup capture button");
            }
            else
            {
                LogDebug("❌ CRITICAL: Cannot find capture button!");
                Debug.LogError("❌ CAPTURE BUTTON IS NULL! UI WILL NOT WORK!");
            }
        }
        
        // Setup close button
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseResults);
            closeButton.interactable = true;
            
            LogDebug("✅ Close button listener added and enabled");
            Debug.Log("✅ CLOSE BUTTON SETUP COMPLETE");
        }
        else
        {
            // Try to find close button by name or by searching in result panel
            closeButton = FindButtonByName("Close Button");
            if (closeButton == null && resultPanel != null)
            {
                closeButton = resultPanel.GetComponentInChildren<Button>();
            }
            
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(CloseResults);
                closeButton.interactable = true;
                LogDebug("✅ Found and setup close button");
                Debug.Log("✅ CLOSE BUTTON FOUND AND SETUP");
            }
            else
            {
                LogDebug("❌ WARNING: Cannot find close button!");
                Debug.LogWarning("❌ CLOSE BUTTON NOT FOUND!");
            }
        }
        
        // Initialize panels
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(false);
            LogDebug("✅ Loading panel initialized");
        }
        else 
        {
            LogDebug("⚠️ Loading panel is NULL");
        }
        
        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
            LogDebug("✅ Result panel initialized");
        }
        else
        {
            LogDebug("⚠️ Result panel is NULL");
        }
        
        // DISABLE camera preview to prevent black screen
        if (cameraPreview != null)
        {
            LogDebug("Disabling camera preview to prevent black screen interference");
            cameraPreview.gameObject.SetActive(false);
        }
        
        Debug.Log("=== UI INITIALIZATION COMPLETE ===");
    }

    // Helper method to find buttons by name
    Button FindButtonByName(string buttonName)
    {
        Button[] allButtons = FindObjectsOfType<Button>();
        foreach (Button btn in allButtons)
        {
            if (btn.name.Contains(buttonName) || btn.name == buttonName)
            {
                return btn;
            }
        }
        return null;
    }

    void OnEnable()
    {
        LogDebug("ObjectDetectionManager: OnEnable() called");
        
        if (arCameraManager != null)
        {
            arCameraManager.frameReceived += OnCameraFrameReceived;
            LogDebug("Subscribed to ARCameraManager.frameReceived");
        }

        StartCoroutine(InitializeARSession());
    }

    void OnDisable()
    {
        LogDebug("ObjectDetectionManager: OnDisable() called");
        if (arCameraManager != null)
        {
            arCameraManager.frameReceived -= OnCameraFrameReceived;
            LogDebug("Unsubscribed from ARCameraManager.frameReceived");
        }
    }

    IEnumerator InitializeARSession()
    {
        LogDebug("Starting AR Session initialization...");
        UpdateStatus("Starting AR...");
        
        yield return null;
        yield return StartCoroutine(ForceSetupARCamera());

        if (arSession == null)
        {
            string error = "AR Session component not found! Please add AR Session to scene.";
            UpdateStatus(error);
            LogDebug(error);
        }

        if (arSessionOrigin == null)
        {
            string error = "AR Session Origin not found! Please add AR Session Origin to scene.";
            UpdateStatus(error);
            LogDebug(error);
        }

        if (arCameraManager == null)
        {
            string error = "AR Camera Manager not found! Please add AR Camera Manager to AR Camera.";
            UpdateStatus(error);
            LogDebug(error);
        }

        // Try to enable AR components if they exist
        if (arSession != null) arSession.enabled = true;
        if (arCameraManager != null) arCameraManager.enabled = true;
        if (arCameraBackground != null) arCameraBackground.enabled = true;
        
        LogDebug("AR components enabled (if they exist)");

        // Check AR availability
        UpdateStatus("Checking AR support...");
        yield return ARSession.CheckAvailability();
        
        LogDebug($"AR Session state after availability check: {ARSession.state}");
        
        if (ARSession.state == ARSessionState.Unsupported)
        {
            UpdateStatus("⚠️ AR not supported - using screenshot mode");
            LogDebug("AR not supported on this device - will use screenshot");
        }
        else
        {
            // Wait for session to initialize with timeout
            float timeout = 15f;
            float elapsed = 0f;
            
            UpdateStatus("Initializing AR session...");
            
            while (ARSession.state != ARSessionState.SessionTracking && elapsed < timeout)
            {
                string stateMsg = $"AR State: {ARSession.state}";
                LogDebug(stateMsg);
                
                switch (ARSession.state)
                {
                    case ARSessionState.None:
                        UpdateStatus("AR starting...");
                        break;
                    case ARSessionState.CheckingAvailability:
                        UpdateStatus("Checking AR availability...");
                        break;
                    case ARSessionState.NeedsInstall:
                        UpdateStatus("AR software needs installation");
                        break;
                    case ARSessionState.Installing:
                        UpdateStatus("Installing AR software...");
                        break;
                    case ARSessionState.SessionInitializing:
                        UpdateStatus("Initializing AR session...");
                        break;
                    case ARSessionState.Ready:
                        UpdateStatus("AR ready, starting tracking...");
                        break;
                }
                
                elapsed += Time.deltaTime;
                yield return new WaitForSeconds(0.1f);
            }

            if (elapsed >= timeout)
            {
                string error = $"AR session timeout. Using screenshot mode. Final state: {ARSession.state}";
                UpdateStatus(error);
                LogDebug(error);
            }
        }

        SetupARCamera();
        
        // ALWAYS show ready message - even if AR failed
        UpdateStatus($"📱 READY! API: {apiBaseUrl}detect/");
        LogDebug("Initialization complete - ready for capture");
        UpdateDebugInfo("System: Ready ✓");
        
        // FORCE test button after 2 seconds
        yield return new WaitForSeconds(2f);
        TestButtonConnection();
    }

    // Test if buttons are working
    void TestButtonConnection()
    {
        Debug.Log("=== TESTING BUTTON CONNECTION ===");
        
        if (captureButton == null)
        {
            Debug.LogError("❌ CAPTURE BUTTON IS STILL NULL!");
            UpdateStatus("❌ ERROR: Capture button not found!");
        }
        else
        {
            if (!captureButton.interactable)
            {
                Debug.LogWarning("⚠️ CAPTURE BUTTON IS NOT INTERACTABLE!");
                captureButton.interactable = true;
            }
            Debug.Log($"✅ Capture Button Status: Interactable={captureButton.interactable}");
        }
        
        // Test close button
        if (closeButton == null)
        {
            Debug.LogError("❌ CLOSE BUTTON IS STILL NULL!");
            // Try to find it again
            if (resultPanel != null)
            {
                closeButton = resultPanel.GetComponentInChildren<Button>();
                if (closeButton != null)
                {
                    closeButton.onClick.RemoveAllListeners();
                    closeButton.onClick.AddListener(CloseResults);
                    closeButton.interactable = true;
                    Debug.Log("✅ FOUND CLOSE BUTTON IN RESULT PANEL!");
                }
            }
        }
        else
        {
            if (!closeButton.interactable)
            {
                Debug.LogWarning("⚠️ CLOSE BUTTON IS NOT INTERACTABLE!");
                closeButton.interactable = true;
            }
            Debug.Log($"✅ Close Button Status: Interactable={closeButton.interactable}");
        }
        
        UpdateStatus($"📱 Ready! API: {apiBaseUrl}detect/");
    }

    IEnumerator ForceSetupARCamera()
    {
        LogDebug("FORCE SETUP AR CAMERA - Starting...");
        
        Camera[] allCameras = FindObjectsOfType<Camera>();
        ARCameraManager[] allCameraManagers = FindObjectsOfType<ARCameraManager>();
        ARCameraBackground[] allCameraBackgrounds = FindObjectsOfType<ARCameraBackground>();
        
        LogDebug($"Found {allCameras.Length} cameras, {allCameraManagers.Length} camera managers, {allCameraBackgrounds.Length} backgrounds");
        
        if (allCameraManagers.Length > 0)
        {
            arCameraManager = allCameraManagers[0];
            arCamera = arCameraManager.GetComponent<Camera>();
            
            if (arCamera != null)
            {
                arCamera.clearFlags = CameraClearFlags.SolidColor;
                arCamera.backgroundColor = Color.black;
                arCamera.cullingMask = -1;
                arCamera.depth = -1;
                arCamera.nearClipPlane = 0.1f;
                arCamera.farClipPlane = 1000f;
                
                LogDebug($"Camera settings forced: clearFlags={arCamera.clearFlags}, depth={arCamera.depth}");
            }
            
            arCameraManager.enabled = false;
            yield return null;
            arCameraManager.enabled = true;
            
            LogDebug("Camera Manager force-enabled");
        }
        
        if (allCameraBackgrounds.Length > 0)
        {
            arCameraBackground = allCameraBackgrounds[0];
            
            arCameraBackground.enabled = false;
            yield return null;
            arCameraBackground.enabled = true;
            
            if (arCameraBackground.material != null)
            {
                LogDebug($"Background material found: {arCameraBackground.material.name}");
            }
            else
            {
                LogDebug("WARNING: Background material is null!");
            }
            
            LogDebug("Camera Background force-enabled");
        }
        
        yield return new WaitForSeconds(0.5f);
        LogDebug("FORCE SETUP AR CAMERA - Complete");
    }

    void SetupARCamera()
    {
        LogDebug("Setting up AR Camera...");
        
        if (arCamera != null)
        {
            arCamera.clearFlags = CameraClearFlags.SolidColor;
            arCamera.backgroundColor = Color.black;
            arCamera.nearClipPlane = 0.1f;
            arCamera.farClipPlane = 1000f;
            arCamera.depth = -1;
            arCamera.cullingMask = -1;
            
            LogDebug($"Camera configured - Clear Flags: {arCamera.clearFlags}, Depth: {arCamera.depth}");
        }

        if (arCameraBackground != null)
        {
            for (int i = 0; i < 3; i++)
            {
                arCameraBackground.enabled = false;
                arCameraBackground.enabled = true;
            }
            LogDebug("AR Camera Background refreshed multiple times");
        }
    }

    private void OnCameraFrameReceived(ARCameraFrameEventArgs args)
    {
        if (arCameraBackground != null && arCameraBackground.material != null && arCameraBackground.material.mainTexture != null)
        {
            var texture = arCameraBackground.material.mainTexture;
            if (Time.frameCount % 60 == 0)
            {
                UpdateDebugInfo($"Camera: {texture.width}x{texture.height} ✓");
            }
        }
        
        if (cameraPreview != null && cameraPreview.gameObject.activeInHierarchy)
        {
            LogDebug("Disabling camera preview to prevent black screen");
            cameraPreview.gameObject.SetActive(false);
        }
    }

    // 🔥 FIXED MAIN METHOD - Now actually sends to API!
    public void CaptureAndDetect()
    {
        Debug.Log("🚀🚀🚀 CAPTURE AND DETECT BUTTON CLICKED! 🚀🚀🚀");
        LogDebug("=== CAPTURE AND DETECT CLICKED ===");
        UpdateStatus("🚀 BUTTON CLICKED! Processing...");
        
        if (isProcessing)
        {
            UpdateStatus("Already processing! Please wait...");
            LogDebug("Already processing, returning early");
            return;
        }

        Debug.Log($"Current AR Session State: {ARSession.state}");
        LogDebug($"Current AR Session State: {ARSession.state}");
        
        // Check if AR is available and working
        if (ARSession.state == ARSessionState.SessionTracking && arImageCapture != null && arImageCapture.IsImageReady())
        {
            UpdateStatus("📸 Using AR Camera capture...");
            LogDebug("Using AR camera capture - will send to API");
            arImageCapture.CaptureARImage(); // This will call the API
        }
        else
        {
            UpdateStatus("📸 Using screenshot capture...");
            LogDebug("Using screenshot capture - will send to API");
            StartCoroutine(CaptureScreenshotAndSendToAPI()); // 🔥 FIXED: Send to API
        }
    }

    // 🔥 NEW METHOD: Screenshot capture that ACTUALLY sends to API
    IEnumerator CaptureScreenshotAndSendToAPI()
    {
        Debug.Log("📸📸📸 SCREENSHOT CAPTURE WITH API STARTED 📸📸📸");
        LogDebug("=== SCREENSHOT CAPTURE WITH API STARTED ===");
        
        isProcessing = true;
        UpdateStatus("📸 Capturing screenshot...");
        
        if (captureButton != null)
        {
            captureButton.interactable = false;
            LogDebug("Capture button disabled");
        }
        
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(true);
            LogDebug("Loading panel shown");
        }

        yield return new WaitForEndOfFrame();

        byte[] imageBytes = null;
        bool captureSuccess = false;

        try
        {
            int width = Screen.width;
            int height = Screen.height;
            LogDebug($"Screen dimensions: {width}x{height}");
            Debug.Log($"📱 Screen size: {width}x{height}");

            capturedTexture = new Texture2D(width, height, TextureFormat.RGB24, false);
            capturedTexture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            capturedTexture.Apply();
            
            LogDebug($"✅ Screenshot captured successfully: {width}x{height}");
            Debug.Log("✅ SCREENSHOT CAPTURE SUCCESS!");
            UpdateStatus("📸 Screenshot captured! Encoding...");

            imageBytes = capturedTexture.EncodeToJPG(90);
            LogDebug($"✅ Image encoded to JPG: {imageBytes.Length / 1024}KB");
            Debug.Log($"✅ IMAGE ENCODED: {imageBytes.Length / 1024}KB");
            captureSuccess = true;
        }
        catch (System.Exception e)
        {
            LogDebug($"❌ Screenshot capture failed: {e.Message}");
            Debug.LogError($"❌ CAPTURE FAILED: {e.Message}");
            UpdateStatus($"❌ Capture failed: {e.Message}");
        }

        if (captureSuccess && imageBytes != null)
        {
            UpdateStatus($"📦 Image ready ({imageBytes.Length / 1024}KB). Sending to API...");
            Debug.Log("📦 IMAGE READY - SENDING TO API");

            // 🔥 CRITICAL FIX: Actually send to API instead of showing test result
            yield return StartCoroutine(SendImageToApi(imageBytes));
        }
        else
        {
            UpdateStatus("❌ Failed to capture image");
            Debug.LogError("❌ FAILED TO CAPTURE IMAGE");
            
            // Show test result only if capture failed
            ShowTestResult();
        }

        // Always reset UI state
        isProcessing = false;
        if (captureButton != null) captureButton.interactable = true;
        if (loadingPanel != null) loadingPanel.SetActive(false);
        LogDebug("=== SCREENSHOT CAPTURE WITH API ENDED ===");
        Debug.Log("📸 CAPTURE PROCESS COMPLETE");
    }

    // Keep old screenshot method for testing only
    IEnumerator CaptureScreenshot()
    {
        Debug.Log("📸📸📸 SCREENSHOT CAPTURE (TEST ONLY) STARTED 📸📸📸");
        LogDebug("=== SCREENSHOT CAPTURE FOR TESTING STARTED ===");
        
        isProcessing = true;
        UpdateStatus("📸 Capturing screenshot (test mode)...");
        
        if (captureButton != null)
        {
            captureButton.interactable = false;
            LogDebug("Capture button disabled");
        }
        
        if (loadingPanel != null)
        {
            loadingPanel.SetActive(true);
            LogDebug("Loading panel shown");
        }

        yield return new WaitForEndOfFrame();

        byte[] imageBytes = null;
        bool captureSuccess = false;

        try
        {
            int width = Screen.width;
            int height = Screen.height;
            LogDebug($"Screen dimensions: {width}x{height}");
            Debug.Log($"📱 Screen size: {width}x{height}");

            capturedTexture = new Texture2D(width, height, TextureFormat.RGB24, false);
            capturedTexture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            capturedTexture.Apply();
            
            LogDebug($"✅ Screenshot captured successfully: {width}x{height}");
            Debug.Log("✅ SCREENSHOT CAPTURE SUCCESS!");
            UpdateStatus("📸 Screenshot captured! Encoding...");

            imageBytes = capturedTexture.EncodeToJPG(90);
            LogDebug($"✅ Image encoded to JPG: {imageBytes.Length / 1024}KB");
            Debug.Log($"✅ IMAGE ENCODED: {imageBytes.Length / 1024}KB");
            captureSuccess = true;
        }
        catch (System.Exception e)
        {
            LogDebug($"❌ Screenshot capture failed: {e.Message}");
            Debug.LogError($"❌ CAPTURE FAILED: {e.Message}");
            UpdateStatus($"❌ Capture failed: {e.Message}");
        }

        if (captureSuccess && imageBytes != null)
        {
            UpdateStatus($"📦 Image ready ({imageBytes.Length / 1024}KB). Showing test result...");
            Debug.Log("📦 IMAGE READY - SHOWING TEST RESULT ONLY");

            ShowTestResult(); // Only show test result, don't send to API
        }
        else
        {
            UpdateStatus("❌ Failed to capture image");
            Debug.LogError("❌ FAILED TO CAPTURE IMAGE");
        }

        // Always reset UI state
        isProcessing = false;
        if (captureButton != null) captureButton.interactable = true;
        if (loadingPanel != null) loadingPanel.SetActive(false);
        LogDebug("=== SCREENSHOT CAPTURE (TEST) ENDED ===");
        Debug.Log("📸 TEST CAPTURE PROCESS COMPLETE");
    }

    void ShowTestResult()
    {
        Debug.Log("🎯 SHOWING TEST RESULT");
        LogDebug("Showing test detection result");
        UpdateStatus("✅ Test result displayed!");
        
        if (resultPanel != null)
        {
            resultPanel.SetActive(true);
            Debug.Log("✅ RESULT PANEL ACTIVATED");
            
            if (resultText != null)
            {
                resultText.text = "🎯 TEST DETECTION RESULT\n" +
                                "Object: Test Object\n" +
                                "Confidence: 95.0%\n" +
                                "Status: Capture Working! ✅\n" +
                                "Button Response: SUCCESS ✅\n" +
                                "Screenshot: Captured ✅\n\n" +
                                "⚠️ This is TEST data only!\n" +
                                "API may have failed to respond.";
                Debug.Log("✅ RESULT TEXT UPDATED");
            }
            
            if (resultImage != null && capturedTexture != null)
            {
                resultImage.texture = capturedTexture;
                LogDebug("✅ Captured image displayed in result panel");
                Debug.Log("✅ CAPTURED IMAGE DISPLAYED");
            }
        }
        else
        {
            Debug.LogError("❌ RESULT PANEL IS NULL!");
            UpdateStatus("❌ ERROR: Result panel not found!");
        }
    }

    public void UpdateStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
        else
        {
            Debug.LogWarning("⚠️ Status text is NULL!");
        }
        LogDebug($"Status: {message}");
    }

    void UpdateDebugInfo(string message)
    {
        if (debugText != null)
        {
            debugText.text = $"Debug: {message}\nAR State: {ARSession.state}\nTime: {Time.time:F1}s";
        }
    }

    void LogDebug(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[AR Debug] {message}");
        }
    }

    // FIXED CloseResults method with better error handling
    public void CloseResults()
    {
        Debug.Log("🚪🚪🚪 CLOSE RESULTS CLICKED! 🚪🚪🚪");
        LogDebug("=== CLOSE RESULTS CLICKED ===");
        UpdateStatus("🚪 Closing results...");
        
        try
        {
            if (resultPanel != null)
            {
                resultPanel.SetActive(false);
                Debug.Log("✅ RESULT PANEL CLOSED");
                LogDebug("✅ Result panel closed successfully");
            }
            else
            {
                Debug.LogError("❌ RESULT PANEL IS NULL!");
                LogDebug("❌ Cannot close result panel - it's null!");
            }
            
            ClearBoundingBoxes();
            UpdateStatus($"📱 Ready! API: {apiBaseUrl}detect/");
            LogDebug("=== CLOSE RESULTS COMPLETE ===");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ ERROR CLOSING RESULTS: {e.Message}");
            LogDebug($"❌ Error in CloseResults: {e.Message}");
            UpdateStatus("❌ Error closing results");
        }
    }

    void ClearBoundingBoxes()
    {
        foreach (GameObject box in currentBoundingBoxes)
        {
            if (box != null) Destroy(box);
        }
        currentBoundingBoxes.Clear();
    }

    // 🔥 FIXED API CALL METHOD
    public IEnumerator SendImageToApi(byte[] imageBytes)
    {
        LogDebug("=== SENDING TO API ===");
        UpdateStatus("🌐 Connecting to API...");
        Debug.Log($"🌐 API URL: {apiBaseUrl}detect/");

        WWWForm form = new WWWForm();
        form.AddBinaryData("file", imageBytes, "captured_image.jpg", "image/jpeg");

        string fullUrl = apiBaseUrl + "detect/";
        LogDebug($"API URL: {fullUrl}");
        UpdateStatus($"🌐 Sending to: {fullUrl}");

        using (UnityEngine.Networking.UnityWebRequest www = UnityEngine.Networking.UnityWebRequest.Post(fullUrl, form))
        {
            www.timeout = 30;
            
            var operation = www.SendWebRequest();
            
            while (!operation.isDone)
            {
                float progress = operation.progress * 100f;
                UpdateStatus($"🌐 Uploading... {progress:F0}%");
                yield return null;
            }

            LogDebug($"API Response Code: {www.responseCode}");
            LogDebug($"API Result: {www.result}");
            Debug.Log($"🌐 API Response Code: {www.responseCode}");
            Debug.Log($"🌐 API Result: {www.result}");

            if (www.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                string error = $"❌ API Error ({www.responseCode}): {www.error}";
                UpdateStatus(error);
                LogDebug(error);
                LogDebug($"Response Text: {www.downloadHandler.text}");
                Debug.LogError($"❌ API FAILED: {error}");
                Debug.LogError($"❌ Response Text: {www.downloadHandler.text}");
                
                // Show test result if API fails
                ShowTestResult();
            }
            else
            {
                string response = www.downloadHandler.text;
                LogDebug($"✅ API Response received: {response.Length} characters");
                LogDebug($"Response content: {response}");
                Debug.Log($"✅ API SUCCESS! Response: {response.Length} chars");
                Debug.Log($"✅ Response content: {response}");
                UpdateStatus("✅ Response received! Processing...");
                ProcessDetectionResult(response);
            }
        }

        LogDebug("=== API CALL COMPLETE ===");
        Debug.Log("🌐 API CALL COMPLETE");
    }

    void ProcessDetectionResult(string jsonResponse)
    {
        try
        {
            LogDebug($"Processing JSON: {jsonResponse}");
            Debug.Log($"🔍 Processing detection result...");
            
            DetectionResult result = JsonUtility.FromJson<DetectionResult>(jsonResponse);

            if (result.prediction.confidence < confidenceThreshold)
            {
                string lowConfMsg = $"Low confidence: {result.prediction.class_name} ({result.prediction.confidence * 100:F1}%)";
                UpdateStatus(lowConfMsg);
                LogDebug(lowConfMsg);
                Debug.Log($"⚠️ {lowConfMsg}");
                return;
            }

            string detectedMsg = $"Detected: {result.prediction.class_name} ({result.prediction.confidence * 100:F1}%)";
            UpdateStatus(detectedMsg);
            LogDebug(detectedMsg);
            Debug.Log($"🎯 {detectedMsg}");
            
            DisplayResults(result);
            ShowBoundingBox(result.prediction.bbox, result.prediction.class_name, result.prediction.confidence);
        }
        catch (System.Exception e)
        {
            string error = $"Parse error: {e.Message}";
            UpdateStatus(error);
            LogDebug($"{error}\nResponse: {jsonResponse}");
            Debug.LogError($"❌ JSON Parse Error: {error}");
            Debug.LogError($"❌ Raw response: {jsonResponse}");
            
            // Show test result if parsing fails
            ShowTestResult();
        }
    }

    void DisplayResults(DetectionResult result)
    {
        Debug.Log("📊 DISPLAYING REAL API RESULTS");
        LogDebug("Displaying real detection results from API");
        
        if (resultPanel != null)
        {
            resultPanel.SetActive(true);

            string resultString = $"🎯 REAL API DETECTION RESULT\n\n" +
                                $"Object: {result.prediction.class_name}\n" +
                                $"Confidence: {result.prediction.confidence * 100:F1}%\n" +
                                $"Class ID: {result.prediction.class_id}\n" +
                                $"COCO ID: {result.prediction.coco_category_id}\n" +
                                $"Image Size: {result.image_size.width}x{result.image_size.height}\n\n" +
                                $"✅ API Response: SUCCESS\n" +
                                $"✅ Data Source: Real API";

            if (resultText != null)
            {
                resultText.text = resultString;
                Debug.Log("✅ REAL RESULT TEXT UPDATED");
            }

            if (resultImage != null && capturedTexture != null)
            {
                resultImage.texture = capturedTexture;
                Debug.Log("✅ REAL RESULT IMAGE DISPLAYED");
            }
        }
        else
        {
            Debug.LogError("❌ RESULT PANEL IS NULL!");
        }
    }

    void ShowBoundingBox(BoundingBox bbox, string className, float confidence)
    {
        if (boundingBoxPrefab == null || boundingBoxParent == null) 
        {
            LogDebug("Bounding box prefab or parent not set, skipping bounding box display");
            return;
        }

        ClearBoundingBoxes();

        GameObject newBoundingBox = Instantiate(boundingBoxPrefab, boundingBoxParent);
        currentBoundingBoxes.Add(newBoundingBox);

        BoundingBoxVisualizer visualizer = newBoundingBox.GetComponent<BoundingBoxVisualizer>();
        if (visualizer != null)
        {
            visualizer.SetUpBoundingBox(className, confidence);
            visualizer.AnimateAppearance();
        }

        RectTransform bboxRect = newBoundingBox.GetComponent<RectTransform>();
        if (bbox != null && bbox.scaled != null && bbox.scaled.Length >= 4)
        {
            float x1 = bbox.scaled[0];
            float y1 = bbox.scaled[1];
            float x2 = bbox.scaled[2];
            float y2 = bbox.scaled[3];

            float width = Mathf.Abs(x2 - x1);
            float height = Mathf.Abs(y2 - y1);
            float centerX = (x1 + x2) / 2;
            float centerY = (y1 + y2) / 2;

            Vector2 screenPos = new Vector2(centerX, Screen.height - centerY);
            bboxRect.position = screenPos;
            bboxRect.sizeDelta = new Vector2(width, height);
            
            LogDebug($"Bounding box positioned at {screenPos} with size {width}x{height}");
        }
    }

    // 🧪 UPDATED MANUAL TESTING METHODS
    [ContextMenu("Manual Test Capture WITH API")]
    public void ManualTestCaptureWithAPI()
    {
        Debug.Log("🧪 MANUAL TEST WITH API TRIGGERED");
        UpdateStatus("🧪 Manual test with API...");
        StartCoroutine(CaptureScreenshotAndSendToAPI());
    }

    [ContextMenu("Manual Test Capture (Test Result Only)")]
    public void ManualTestCapture()
    {
        Debug.Log("🧪 MANUAL TEST (NO API) TRIGGERED");
        UpdateStatus("🧪 Manual test (no API)...");
        StartCoroutine(CaptureScreenshot());
    }

    [ContextMenu("Test API Connection")]
    public void TestAPIConnection()
    {
        Debug.Log("🌐 TESTING API CONNECTION");
        UpdateStatus("🌐 Testing API connection...");
        
        // Create a small test image (1x1 pixel red)
        Texture2D testTexture = new Texture2D(1, 1, TextureFormat.RGB24, false);
        testTexture.SetPixel(0, 0, Color.red);
        testTexture.Apply();
        
        byte[] testImageBytes = testTexture.EncodeToJPG(90);
        Destroy(testTexture);
        
        Debug.Log($"🌐 Created test image: {testImageBytes.Length} bytes");
        StartCoroutine(SendImageToApi(testImageBytes));
    }

    [ContextMenu("Check API URL")]
    public void CheckAPIURL()
    {
        Debug.Log($"🔗 Current API Base URL: {apiBaseUrl}");
        Debug.Log($"🔗 Full Detection URL: {apiBaseUrl}detect/");
        Debug.Log($"🔗 Confidence Threshold: {confidenceThreshold}");
        UpdateStatus($"API: {apiBaseUrl}detect/ | Confidence: {confidenceThreshold}");
    }

    [ContextMenu("Manual Show Result")]
    public void ManualShowResult()
    {
        Debug.Log("🧪 MANUAL SHOW RESULT");
        ShowTestResult();
    }

    [ContextMenu("Manual Close Result")]
    public void ManualCloseResult()
    {
        Debug.Log("🧪 MANUAL CLOSE RESULT");
        CloseResults();
    }

    [ContextMenu("Test Close Button")]
    public void TestCloseButton()
    {
        Debug.Log("🧪 TESTING CLOSE BUTTON");
        if (closeButton != null)
        {
            Debug.Log($"Close button found: {closeButton.name}");
            Debug.Log($"Close button interactable: {closeButton.interactable}");
            Debug.Log($"Close button listeners: {closeButton.onClick.GetPersistentEventCount()}");
            
            // Force trigger the close
            CloseResults();
        }
        else
        {
            Debug.LogError("❌ Close button is NULL!");
        }
    }

    [ContextMenu("Debug All Components")]
    public void DebugAllComponents()
    {
        Debug.Log("🔍 === DEBUGGING ALL COMPONENTS ===");
        Debug.Log($"Capture Button: {(captureButton != null ? "✅" : "❌")}");
        Debug.Log($"Close Button: {(closeButton != null ? " ✅" : "❌")}");
        Debug.Log($"Status Text: {(statusText != null ? "✅" : "❌")}");
        Debug.Log($"Result Text: {(resultText != null ? "✅" : "❌")}");
        Debug.Log($"Result Image: {(resultImage != null ? "✅" : "❌")}");
        Debug.Log($"Result Panel: {(resultPanel != null ? "✅" : "❌")}");
        Debug.Log($"Loading Panel: {(loadingPanel != null ? "✅" : "❌")}");
        Debug.Log($"AR Camera Manager: {(arCameraManager != null ? "✅" : "❌")}");
        Debug.Log($"AR Image Capture: {(arImageCapture != null ? "✅" : "❌")}");
        Debug.Log($"API Base URL: {apiBaseUrl}");
        Debug.Log($"Processing: {isProcessing}");
        Debug.Log($"AR Session State: {ARSession.state}");
        Debug.Log("🔍 === DEBUG COMPLETE ===");
    }
}
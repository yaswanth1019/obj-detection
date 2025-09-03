using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ARImageCapture : MonoBehaviour
{
    [Header("AR Components")]
    public ARCameraManager arCameraManager;

    [Header("Dependencies")]
    public ObjectDetectionManager detectionManager;

    [Header("Capture Settings")]
    [Range(0.1f, 1.0f)]
    public float imageScale = 1.0f;
    public bool useHighQuality = true;

    private XRCpuImage m_LastCpuImage;
    private bool m_ImageReady = false;

    void Start()
    {
        Debug.Log("ARImageCapture: Start() called");
        // Auto-find detection manager if not set
        if (detectionManager == null)
        {
            detectionManager = FindObjectOfType<ObjectDetectionManager>();
            Debug.Log("ARImageCapture: detectionManager set via FindObjectOfType");
        }

        if (arCameraManager == null)
        {
            arCameraManager = FindObjectOfType<ARCameraManager>();
            Debug.Log("ARImageCapture: arCameraManager set via FindObjectOfType");
        }
    }

    void OnEnable()
    {
        Debug.Log("ARImageCapture: OnEnable() called");
        if (arCameraManager != null)
        {
            arCameraManager.frameReceived += OnCameraFrameReceived;
            Debug.Log("ARImageCapture: Subscribed to arCameraManager.frameReceived");
        }
    }

    void OnDisable()
    {
        Debug.Log("ARImageCapture: OnDisable() called");
        if (arCameraManager != null)
        {
            arCameraManager.frameReceived -= OnCameraFrameReceived;
            Debug.Log("ARImageCapture: Unsubscribed from arCameraManager.frameReceived");
        }
    }

    void OnCameraFrameReceived(ARCameraFrameEventArgs args)
    {
        Debug.Log("ARImageCapture: OnCameraFrameReceived() called");
        // Dispose of the previous image to avoid memory leaks
        if (m_LastCpuImage.valid)
        {
            m_LastCpuImage.Dispose();
            Debug.Log("ARImageCapture: Previous CPU image disposed");
        }

        // Try to get the latest CPU image
        if (arCameraManager.TryAcquireLatestCpuImage(out m_LastCpuImage))
        {
            m_ImageReady = true;
            Debug.Log("ARImageCapture: Acquired latest CPU image");
        }
        else
        {
            m_ImageReady = false;
            Debug.LogWarning("ARImageCapture: Failed to acquire latest CPU image");
        }
    }

    public void CaptureARImage()
    {
        Debug.Log("ARImageCapture: CaptureARImage() called");
        if (!m_ImageReady || !m_LastCpuImage.valid)
        {
            Debug.LogWarning("ARImageCapture: No valid CPU image available for capture.");
            detectionManager?.UpdateStatus("No AR image available");
            return;
        }

        if (detectionManager == null)
        {
            Debug.LogError("ARImageCapture: ObjectDetectionManager reference is missing!.");
            return;
        }

        Debug.Log("ARImageCapture: Starting ProcessARImage coroutine");
        StartCoroutine(ProcessARImage());
    }

    IEnumerator ProcessARImage()
    {
        Debug.Log("ARImageCapture: ProcessARImage() started");
        detectionManager.UpdateStatus("Processing AR Camera image...");
        byte[] imageBytes = null;

        try
        {
            // calculate output dimensions with scaling
            int outputWidth = Mathf.RoundToInt(m_LastCpuImage.width * imageScale);
            int outputHeight = Mathf.RoundToInt(m_LastCpuImage.height * imageScale);

            // Ensure dimensions are valid
            outputWidth = Mathf.Max(outputWidth, 32);
            outputHeight = Mathf.Max(outputHeight, 32);

            Debug.Log($"ARImageCapture: Output dimensions set to {outputWidth}x{outputHeight}");

            var conersionParams = new XRCpuImage.ConversionParams
            {
                inputRect = new RectInt(0, 0, m_LastCpuImage.width, m_LastCpuImage.height),
                outputDimensions = new Vector2Int(outputWidth, outputHeight),
                outputFormat = useHighQuality ? TextureFormat.RGB24 : TextureFormat.RGBA32,
                transformation = XRCpuImage.Transformation.MirrorY
            };

            // calculate buffer size and create native array
            int size = m_LastCpuImage.GetConvertedDataSize(conersionParams);
            var buffer = new Unity.Collections.NativeArray<byte>(size, Unity.Collections.Allocator.Temp);
            Debug.Log($"ARImageCapture: Buffer allocated with size {size}");

            // convert the image
            m_LastCpuImage.Convert(conersionParams, buffer);
            Debug.Log("ARImageCapture: CPU image converted");

            // create texture and apply data
            var texture = new Texture2D(
                conersionParams.outputDimensions.x,
                conersionParams.outputDimensions.y,
                conersionParams.outputFormat,
                false
            );

            texture.LoadRawTextureData(buffer);
            texture.Apply();
            Debug.Log("ARImageCapture: Texture created and data applied");

            // Dispose of the buffer
            buffer.Dispose();
            Debug.Log("ARImageCapture: Buffer disposed");

            // convert to JPEG with high quality
            imageBytes = texture.EncodeToJPG(95);
            Debug.Log($"ARImageCapture: Texture encoded to JPG, size: {imageBytes.Length / 1024} KB");

            // clean up texture
            Destroy(texture);
            Debug.Log("ARImageCapture: Texture destroyed");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"ARImageCapture: Error processing AR image: {e.Message}");
            detectionManager?.UpdateStatus($"Error processing AR image: {e.Message}");
            yield break;
        }

        // Send to API through detection manager outside try-catch
        if (imageBytes != null)
        {
            Debug.Log("ARImageCapture: Sending image bytes to detectionManager.SendImageToApi");
            yield return detectionManager.StartCoroutine(detectionManager.SendImageToApi(imageBytes));
        }
        else
        {
            Debug.LogWarning("ARImageCapture: imageBytes is null, nothing to send to API");
        }
    }

    // public method to check if image is ready
    public bool IsImageReady()
    {
        Debug.Log("ARImageCapture: IsImageReady() called");
        return m_ImageReady && m_LastCpuImage.valid;
    }

    // public method to get current image info
    public string GetImageInfo()
    {
        Debug.Log("ARImageCapture: GetImageInfo() called");
        if (!m_LastCpuImage.valid)
        {
            return "No valid AR image available.";
        }

        return $"AR Image: {m_LastCpuImage.width}x{m_LastCpuImage.height}, Scale: {imageScale}, High Quality: {useHighQuality}";
    }

    void OnDestroy()
    {
        Debug.Log("ARImageCapture: OnDestroy() called");
        if (m_LastCpuImage.valid)
        {
            m_LastCpuImage.Dispose();
            Debug.Log("ARImageCapture: Last CPU image disposed in OnDestroy");
        }
    }
}
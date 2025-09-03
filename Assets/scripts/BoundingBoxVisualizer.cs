using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class BoundingBoxVisualizer : MonoBehaviour
{
    [Header("UI Components")]
    public Text labelText;
    public Image borderImage;

    [Header("Visual Settings")]
    public Color boundingBoxColor = Color.red;
    public float borderWidth = 2f;

    private string detectedClass;
    private float confidence;

    void Awake()
    {
        // Auto-setup if components are missing
        if (labelText == null)
        {
            CreateLabelText();
        }

        if (borderImage == null)
        {
            borderImage = GetComponent<Image>();
            if (borderImage == null)
            {
                borderImage = gameObject.AddComponent<Image>();
            }
        }

        SetupBorderImage();
    }

    void CreateLabelText()
    {
        GameObject textGO = new GameObject("Label Text");
        textGO.transform.SetParent(transform, false);

        labelText = textGO.AddComponent<Text>();
        labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        labelText.fontSize = 16;
        labelText.color = Color.white;
        labelText.alignment = TextAnchor.UpperLeft;

        // Add outline for better visibility
        Outline outline = textGO.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(1, 1);

        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0, 1);
        textRect.anchorMax = new Vector2(1, 1);
        textRect.anchoredPosition = new Vector2(0, 0);
        textRect.sizeDelta = new Vector2(0, 30);
    }

    void SetupBorderImage()
    {
        if (borderImage != null)
        {
            borderImage.color = new Color(boundingBoxColor.r, boundingBoxColor.g, boundingBoxColor.b, 0.3f);

            // Create border effect using outline
            Outline outline = GetComponent<Outline>();
            if (outline == null)
            {
                outline = gameObject.AddComponent<Outline>();
            }

            outline.effectColor = boundingBoxColor;
            outline.effectDistance = new Vector2(borderWidth, borderWidth);
        }
    }

    public void SetUpBoundingBox(string className, float detectionConfidence)
    {
        detectedClass = className;
        confidence = detectionConfidence;

        if (labelText != null)
        {
            labelText.text = $"{className}\n{confidence * 100:F1}%";
        }
    }

    public void AnimateAppearance()
    {
        // Simple scale animation using Unity's built-in animation system
        transform.localScale = Vector3.zero;
        StartCoroutine(ScaleAnimation());
    }

    private IEnumerator ScaleAnimation()
    {
        float duration = 0.3f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / duration;
            float scale = Mathf.Lerp(0, 1, progress);
            transform.localScale = new Vector3(scale, scale, scale);
            yield return null;
        }

        transform.localScale = Vector3.one;
    }
}

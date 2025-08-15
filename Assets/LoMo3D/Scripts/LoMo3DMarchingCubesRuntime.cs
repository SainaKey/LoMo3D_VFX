using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class LoMo3DMarchingCubesRuntime : MonoBehaviour
{
    [Header("Converter Reference")]
    public LoMo3DMarchingCubes converter;
    
    [Header("Runtime Settings")]
    public Texture2D defaultTexture;
    public bool autoRotate = true;
    public float rotationSpeed = 30f;
    
    [Header("UI References (Optional)")]
    public Button convertButton;
    public Slider isoLevelSlider;
    public Slider smoothingSlider;
    public Slider blurRadiusSlider;
    public Text statusText;
    
    private GameObject currentModel;
    private bool isConverting = false;
    
    void Start()
    {
        // Create converter if not assigned
        if (converter == null)
        {
            GameObject converterObj = new GameObject("LoMo3DMarchingCubes");
            converter = converterObj.AddComponent<LoMo3DMarchingCubes>();
        }
        
        // Setup UI if references are assigned
        SetupUI();
        
        // Convert default texture if assigned
        if (defaultTexture != null)
        {
            StartCoroutine(ConvertTextureCoroutine(defaultTexture));
        }
    }
    
    void Update()
    {
        // Rotate the model
        if (autoRotate && currentModel != null)
        {
            currentModel.transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
        }
        
        // Example: Press space to convert
        if (Input.GetKeyDown(KeyCode.Space) && !isConverting && defaultTexture != null)
        {
            StartCoroutine(ConvertTextureCoroutine(defaultTexture));
        }
    }
    
    void SetupUI()
    {
        if (convertButton != null)
        {
            convertButton.onClick.AddListener(() => {
                if (!isConverting && defaultTexture != null)
                {
                    StartCoroutine(ConvertTextureCoroutine(defaultTexture));
                }
            });
        }
        
        if (isoLevelSlider != null)
        {
            isoLevelSlider.value = converter.isoLevel;
            isoLevelSlider.onValueChanged.AddListener((value) => {
                converter.isoLevel = value;
                UpdateStatus($"Iso Level: {value:F2}");
            });
        }
        
        if (smoothingSlider != null)
        {
            smoothingSlider.value = converter.smoothingIterations;
            smoothingSlider.onValueChanged.AddListener((value) => {
                converter.smoothingIterations = Mathf.RoundToInt(value);
                UpdateStatus($"Smoothing: {converter.smoothingIterations}");
            });
        }
        
        if (blurRadiusSlider != null)
        {
            blurRadiusSlider.value = converter.blurRadius;
            blurRadiusSlider.onValueChanged.AddListener((value) => {
                converter.blurRadius = value;
                UpdateStatus($"Blur Radius: {value:F1}");
            });
        }
    }
    
    public void ConvertTexture(Texture2D texture)
    {
        if (!isConverting)
        {
            StartCoroutine(ConvertTextureCoroutine(texture));
        }
    }
    
    IEnumerator ConvertTextureCoroutine(Texture2D texture)
    {
        isConverting = true;
        UpdateStatus("Converting...");
        
        // Small delay to show status
        yield return null;
        
        // Destroy previous model
        if (currentModel != null)
        {
            Destroy(currentModel);
        }
        
        // Convert in next frame to avoid blocking
        yield return null;
        
        // Perform conversion
        float startTime = Time.realtimeSinceStartup;
        currentModel = converter.ConvertPNGTo3D(texture);
        float conversionTime = Time.realtimeSinceStartup - startTime;
        
        if (currentModel != null)
        {
            UpdateStatus($"Converted in {conversionTime:F2}s");
            
            // Optional: Position camera to view the model
            PositionCamera();
        }
        else
        {
            UpdateStatus("Conversion failed!");
        }
        
        isConverting = false;
    }
    
    void PositionCamera()
    {
        if (Camera.main != null && currentModel != null)
        {
            // Get bounds of the model
            Renderer renderer = currentModel.GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                Bounds bounds = renderer.bounds;
                float distance = bounds.size.magnitude * 1.5f;
                
                Camera.main.transform.position = bounds.center + new Vector3(0, 0, -distance);
                Camera.main.transform.LookAt(bounds.center);
            }
        }
    }
    
    void UpdateStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
        Debug.Log($"[LoMo3D] {message}");
    }
    
    // Method to load texture from file at runtime
    public void LoadTextureFromFile(string filePath)
    {
        StartCoroutine(LoadTextureCoroutine(filePath));
    }
    
    IEnumerator LoadTextureCoroutine(string filePath)
    {
        if (System.IO.File.Exists(filePath))
        {
            UpdateStatus("Loading texture...");
            
            byte[] fileData = System.IO.File.ReadAllBytes(filePath);
            Texture2D texture = new Texture2D(2, 2);
            
            if (texture.LoadImage(fileData))
            {
                yield return ConvertTextureCoroutine(texture);
            }
            else
            {
                UpdateStatus("Failed to load texture!");
            }
        }
        else
        {
            UpdateStatus("File not found!");
        }
    }
    
    // Method to convert from URL
    public void LoadTextureFromURL(string url)
    {
        StartCoroutine(LoadTextureFromURLCoroutine(url));
    }
    
    IEnumerator LoadTextureFromURLCoroutine(string url)
    {
        UpdateStatus("Downloading texture...");
        
        using (UnityEngine.Networking.UnityWebRequest www = UnityEngine.Networking.UnityWebRequestTexture.GetTexture(url))
        {
            yield return www.SendWebRequest();
            
            if (www.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                Texture2D texture = UnityEngine.Networking.DownloadHandlerTexture.GetContent(www);
                yield return ConvertTextureCoroutine(texture);
            }
            else
            {
                UpdateStatus($"Download failed: {www.error}");
            }
        }
    }
    
    // Method to capture and convert screenshot
    public void ConvertScreenshot()
    {
        StartCoroutine(CaptureScreenshotCoroutine());
    }
    
    IEnumerator CaptureScreenshotCoroutine()
    {
        UpdateStatus("Capturing screenshot...");
        
        // Wait for end of frame
        yield return new WaitForEndOfFrame();
        
        // Capture screenshot
        Texture2D screenshot = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        screenshot.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        screenshot.Apply();
        
        // Convert it
        yield return ConvertTextureCoroutine(screenshot);
        
        // Clean up
        Destroy(screenshot);
    }
    
    // Method to convert render texture
    public void ConvertRenderTexture(RenderTexture renderTexture)
    {
        if (renderTexture != null)
        {
            StartCoroutine(ConvertRenderTextureCoroutine(renderTexture));
        }
    }
    
    IEnumerator ConvertRenderTextureCoroutine(RenderTexture renderTexture)
    {
        UpdateStatus("Converting render texture...");
        
        // Create temporary texture
        RenderTexture currentRT = RenderTexture.active;
        RenderTexture.active = renderTexture;
        
        Texture2D texture = new Texture2D(renderTexture.width, renderTexture.height, TextureFormat.RGBA32, false);
        texture.ReadPixels(new Rect(0, 0, renderTexture.width, renderTexture.height), 0, 0);
        texture.Apply();
        
        RenderTexture.active = currentRT;
        
        // Convert it
        yield return ConvertTextureCoroutine(texture);
        
        // Clean up
        Destroy(texture);
    }
}
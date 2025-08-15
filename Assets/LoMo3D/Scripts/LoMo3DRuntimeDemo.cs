using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class LoMo3DRuntimeDemo : MonoBehaviour
{
    [Header("Converters")]
    public LoMo3DConverter voxelConverter;
    public LoMo3DMarchingCubes smoothConverter;
    
    [Header("Test Textures")]
    public Texture2D[] demoTextures;
    public int currentTextureIndex = 0;
    
    [Header("Display Settings")]
    public float spacing = 5f;
    public bool autoRotate = true;
    public float rotationSpeed = 30f;
    
    [Header("UI Elements (Optional)")]
    public Text infoText;
    public Button nextTextureButton;
    public Button voxelButton;
    public Button smoothButton;
    public Toggle autoRotateToggle;
    
    private GameObject voxelModel;
    private GameObject smoothModel;
    private bool isConverting = false;
    
    void Start()
    {
        // Create converters if not assigned
        if (voxelConverter == null)
        {
            GameObject voxelObj = new GameObject("VoxelConverter");
            voxelConverter = voxelObj.AddComponent<LoMo3DConverter>();
        }
        
        if (smoothConverter == null)
        {
            GameObject smoothObj = new GameObject("SmoothConverter");
            smoothConverter = smoothObj.AddComponent<LoMo3DMarchingCubes>();
        }
        
        // Setup UI
        SetupUI();
        
        // Convert first texture if available
        if (demoTextures != null && demoTextures.Length > 0)
        {
            StartCoroutine(ConvertBothStyles(demoTextures[0]));
        }
        
        UpdateInfoText();
    }
    
    void Update()
    {
        // Rotate models
        if (autoRotate)
        {
            if (voxelModel != null)
                voxelModel.transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
            
            if (smoothModel != null)
                smoothModel.transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
        }
        
        // Keyboard shortcuts
        if (!isConverting)
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow))
                PreviousTexture();
            else if (Input.GetKeyDown(KeyCode.RightArrow))
                NextTexture();
            else if (Input.GetKeyDown(KeyCode.V))
                ConvertVoxelOnly();
            else if (Input.GetKeyDown(KeyCode.S))
                ConvertSmoothOnly();
            else if (Input.GetKeyDown(KeyCode.B))
                ConvertBoth();
            else if (Input.GetKeyDown(KeyCode.R))
                autoRotate = !autoRotate;
        }
    }
    
    void SetupUI()
    {
        if (nextTextureButton != null)
        {
            nextTextureButton.onClick.AddListener(NextTexture);
        }
        
        if (voxelButton != null)
        {
            voxelButton.onClick.AddListener(ConvertVoxelOnly);
        }
        
        if (smoothButton != null)
        {
            smoothButton.onClick.AddListener(ConvertSmoothOnly);
        }
        
        if (autoRotateToggle != null)
        {
            autoRotateToggle.isOn = autoRotate;
            autoRotateToggle.onValueChanged.AddListener((value) => autoRotate = value);
        }
    }
    
    void NextTexture()
    {
        if (demoTextures == null || demoTextures.Length == 0) return;
        
        currentTextureIndex = (currentTextureIndex + 1) % demoTextures.Length;
        ConvertBoth();
    }
    
    void PreviousTexture()
    {
        if (demoTextures == null || demoTextures.Length == 0) return;
        
        currentTextureIndex--;
        if (currentTextureIndex < 0) currentTextureIndex = demoTextures.Length - 1;
        ConvertBoth();
    }
    
    void ConvertBoth()
    {
        if (demoTextures != null && currentTextureIndex < demoTextures.Length)
        {
            StartCoroutine(ConvertBothStyles(demoTextures[currentTextureIndex]));
        }
    }
    
    void ConvertVoxelOnly()
    {
        if (demoTextures != null && currentTextureIndex < demoTextures.Length)
        {
            StartCoroutine(ConvertVoxelCoroutine(demoTextures[currentTextureIndex]));
        }
    }
    
    void ConvertSmoothOnly()
    {
        if (demoTextures != null && currentTextureIndex < demoTextures.Length)
        {
            StartCoroutine(ConvertSmoothCoroutine(demoTextures[currentTextureIndex]));
        }
    }
    
    IEnumerator ConvertBothStyles(Texture2D texture)
    {
        if (texture == null) yield break;
        
        isConverting = true;
        UpdateInfoText("Converting both styles...");
        
        // Convert voxel style
        yield return ConvertVoxelCoroutine(texture);
        
        // Convert smooth style
        yield return ConvertSmoothCoroutine(texture);
        
        // Position models side by side
        if (voxelModel != null)
            voxelModel.transform.position = Vector3.left * spacing;
        
        if (smoothModel != null)
            smoothModel.transform.position = Vector3.right * spacing;
        
        // Position camera to see both
        PositionCameraForBoth();
        
        isConverting = false;
        UpdateInfoText();
    }
    
    IEnumerator ConvertVoxelCoroutine(Texture2D texture)
    {
        UpdateInfoText("Converting voxel style...");
        
        // Destroy previous
        if (voxelModel != null)
            Destroy(voxelModel);
        
        yield return null;
        
        // Convert
        float startTime = Time.realtimeSinceStartup;
        voxelModel = voxelConverter.ConvertPNGTo3D(texture);
        float conversionTime = Time.realtimeSinceStartup - startTime;
        
        Debug.Log($"[Voxel] Converted in {conversionTime:F2}s");
        UpdateInfoText($"Voxel converted in {conversionTime:F2}s");
        
        yield return new WaitForSeconds(0.5f);
    }
    
    IEnumerator ConvertSmoothCoroutine(Texture2D texture)
    {
        UpdateInfoText("Converting smooth style...");
        
        // Destroy previous
        if (smoothModel != null)
            Destroy(smoothModel);
        
        yield return null;
        
        // Convert
        float startTime = Time.realtimeSinceStartup;
        smoothModel = smoothConverter.ConvertPNGTo3D(texture);
        float conversionTime = Time.realtimeSinceStartup - startTime;
        
        Debug.Log($"[Smooth] Converted in {conversionTime:F2}s");
        UpdateInfoText($"Smooth converted in {conversionTime:F2}s");
        
        yield return new WaitForSeconds(0.5f);
    }
    
    void PositionCameraForBoth()
    {
        if (Camera.main == null) return;
        
        // Calculate combined bounds
        Bounds combinedBounds = new Bounds(Vector3.zero, Vector3.zero);
        bool hasBounds = false;
        
        if (voxelModel != null)
        {
            Renderer renderer = voxelModel.GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                combinedBounds = renderer.bounds;
                hasBounds = true;
            }
        }
        
        if (smoothModel != null)
        {
            Renderer renderer = smoothModel.GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                if (hasBounds)
                    combinedBounds.Encapsulate(renderer.bounds);
                else
                    combinedBounds = renderer.bounds;
            }
        }
        
        // Position camera
        float distance = combinedBounds.size.magnitude * 1.2f;
        Camera.main.transform.position = combinedBounds.center + new Vector3(0, distance * 0.3f, -distance);
        Camera.main.transform.LookAt(combinedBounds.center);
    }
    
    void UpdateInfoText(string message = null)
    {
        if (infoText == null) return;
        
        if (message != null)
        {
            infoText.text = message;
        }
        else
        {
            string textureName = demoTextures != null && currentTextureIndex < demoTextures.Length 
                ? demoTextures[currentTextureIndex].name 
                : "None";
                
            infoText.text = $"Texture: {textureName} ({currentTextureIndex + 1}/{demoTextures?.Length ?? 0})\n" +
                          $"Controls: ← → (switch texture), V (voxel), S (smooth), B (both), R (rotation)\n" +
                          $"Left: Voxel Style | Right: Smooth Style";
        }
    }
    
    // Public method to add textures at runtime
    public void AddTexture(Texture2D texture)
    {
        if (texture == null) return;
        
        // Expand array
        if (demoTextures == null)
        {
            demoTextures = new Texture2D[] { texture };
        }
        else
        {
            Texture2D[] newArray = new Texture2D[demoTextures.Length + 1];
            demoTextures.CopyTo(newArray, 0);
            newArray[newArray.Length - 1] = texture;
            demoTextures = newArray;
        }
        
        // Convert the new texture
        currentTextureIndex = demoTextures.Length - 1;
        ConvertBoth();
    }
}
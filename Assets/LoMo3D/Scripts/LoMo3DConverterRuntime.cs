using UnityEngine;
using System.Collections;

public class LoMo3DConverterRuntime : MonoBehaviour
{
    [Header("Converter Reference")]
    public LoMo3DConverter converter;
    
    [Header("Runtime Settings")]
    public Texture2D defaultTexture;
    public bool autoRotate = true;
    public float rotationSpeed = 30f;
    
    private GameObject currentModel;
    private bool isConverting = false;
    
    void Start()
    {
        // Create converter if not assigned
        if (converter == null)
        {
            GameObject converterObj = new GameObject("LoMo3DConverter");
            converter = converterObj.AddComponent<LoMo3DConverter>();
        }
        
        // Convert default texture if assigned
        if (defaultTexture != null)
        {
            ConvertTexture(defaultTexture);
        }
    }
    
    void Update()
    {
        // Rotate the model
        if (autoRotate && currentModel != null)
        {
            currentModel.transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
        }
        
        // Example controls
        if (Input.GetKeyDown(KeyCode.V) && !isConverting && defaultTexture != null)
        {
            ConvertTexture(defaultTexture);
        }
    }
    
    public void ConvertTexture(Texture2D texture)
    {
        if (isConverting || texture == null) return;
        
        StartCoroutine(ConvertTextureCoroutine(texture));
    }
    
    IEnumerator ConvertTextureCoroutine(Texture2D texture)
    {
        isConverting = true;
        Debug.Log("[LoMo3D Voxel] Starting conversion...");
        
        // Destroy previous model
        if (currentModel != null)
        {
            Destroy(currentModel);
        }
        
        // Wait a frame to ensure destruction
        yield return null;
        
        // Perform conversion
        float startTime = Time.realtimeSinceStartup;
        currentModel = converter.ConvertPNGTo3D(texture);
        float conversionTime = Time.realtimeSinceStartup - startTime;
        
        if (currentModel != null)
        {
            Debug.Log($"[LoMo3D Voxel] Converted in {conversionTime:F2}s");
            
            // Optional: Position camera
            PositionCamera();
        }
        else
        {
            Debug.LogError("[LoMo3D Voxel] Conversion failed!");
        }
        
        isConverting = false;
    }
    
    void PositionCamera()
    {
        if (Camera.main != null && currentModel != null)
        {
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
    
    // Load texture from file path
    public void LoadAndConvertTexture(string filePath)
    {
        Texture2D texture = converter.LoadPNG(filePath);
        if (texture != null)
        {
            ConvertTexture(texture);
        }
        else
        {
            Debug.LogError($"[LoMo3D Voxel] Failed to load texture from: {filePath}");
        }
    }
    
    // Convert sprite to texture and then to 3D
    public void ConvertSprite(Sprite sprite)
    {
        if (sprite == null) return;
        
        // Create texture from sprite
        Texture2D texture = new Texture2D((int)sprite.rect.width, (int)sprite.rect.height);
        Color[] pixels = sprite.texture.GetPixels(
            (int)sprite.textureRect.x,
            (int)sprite.textureRect.y,
            (int)sprite.textureRect.width,
            (int)sprite.textureRect.height
        );
        texture.SetPixels(pixels);
        texture.Apply();
        
        ConvertTexture(texture);
    }
}
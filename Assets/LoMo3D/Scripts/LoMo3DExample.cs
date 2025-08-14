using UnityEngine;

public class LoMo3DExample : MonoBehaviour
{
    [Header("Settings")]
    public LoMo3DConverter converter;
    public string pngFilePath = "path/to/your/logo.png";
    public Texture2D testTexture;
    
    [Header("Animation")]
    public bool autoRotate = true;
    public float rotationSpeed = 30f;
    
    private GameObject generatedModel;
    
    void Start()
    {
        // Create converter if not assigned
        if (converter == null)
        {
            GameObject converterObj = new GameObject("LoMo3DConverter");
            converter = converterObj.AddComponent<LoMo3DConverter>();
        }
        
        // Example 1: Convert from file path
        if (!string.IsNullOrEmpty(pngFilePath) && System.IO.File.Exists(pngFilePath))
        {
            Texture2D loadedTexture = converter.LoadPNG(pngFilePath);
            if (loadedTexture != null)
            {
                generatedModel = converter.ConvertPNGTo3D(loadedTexture);
                Debug.Log($"Successfully converted PNG from path: {pngFilePath}");
            }
        }
        // Example 2: Convert from assigned texture
        else if (testTexture != null)
        {
            generatedModel = converter.ConvertPNGTo3D(testTexture);
            Debug.Log($"Successfully converted assigned texture: {testTexture.name}");
        }
        else
        {
            Debug.LogWarning("No PNG file path or texture assigned!");
        }
    }
    
    void Update()
    {
        // Rotate the generated model
        if (autoRotate && generatedModel != null)
        {
            generatedModel.transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
        }
    }
    
    // Runtime conversion example
    public void ConvertNewTexture(Texture2D newTexture)
    {
        // Destroy previous model
        if (generatedModel != null)
        {
            Destroy(generatedModel);
        }
        
        // Create new model
        generatedModel = converter.ConvertPNGTo3D(newTexture);
    }
    
    // Export mesh as asset (Editor only)
    #if UNITY_EDITOR
    [ContextMenu("Export Current Model as Asset")]
    void ExportAsAsset()
    {
        if (generatedModel == null)
        {
            Debug.LogError("No model to export!");
            return;
        }
        
        MeshFilter meshFilter = generatedModel.GetComponentInChildren<MeshFilter>();
        if (meshFilter == null || meshFilter.mesh == null)
        {
            Debug.LogError("No mesh found in model!");
            return;
        }
        
        string path = UnityEditor.EditorUtility.SaveFilePanelInProject(
            "Save Mesh Asset",
            "LoMo3D_Mesh",
            "asset",
            "Save mesh as asset file"
        );
        
        if (!string.IsNullOrEmpty(path))
        {
            UnityEditor.AssetDatabase.CreateAsset(meshFilter.mesh, path);
            UnityEditor.AssetDatabase.SaveAssets();
            Debug.Log($"Mesh saved to: {path}");
        }
    }
    #endif
}
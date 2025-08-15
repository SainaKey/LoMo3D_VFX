using UnityEngine;
using UnityEngine.VFX;

[System.Serializable]
public class MeshData
{
    public Vector3[] vertices;
    public int[] triangles;
    public Color[] colors;
    public Vector3[] normals;
    public Bounds bounds;
}

public class LoMo3DExample : MonoBehaviour
{
    [Header("Settings")]
    public LoMo3DConverter converter;
    public string pngFilePath = "path/to/your/logo.png";
    public Texture2D testTexture;
    
    [Header("Animation")]
    public bool autoRotate = true;
    public float rotationSpeed = 30f;
    
    [Header("Generated Model Reference")]
    [SerializeField] private GameObject generatedModel;
    [SerializeField] private Mesh generatedMesh;
    
    // Public properties to access the generated assets
    public GameObject GeneratedModel => generatedModel;
    public Mesh GeneratedMesh => generatedMesh;
    [SerializeField] private VisualEffect  visualEffect;
    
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
                ExtractMeshReference();
                Debug.Log($"Successfully converted PNG from path: {pngFilePath}");
                // VFX Graphにメッシュを設定
                if (visualEffect != null && generatedMesh != null)
                {
                    visualEffect.SetMesh("LogoMesh", generatedMesh);
                    
                    // デバッグ情報
                    Debug.Log($"[VFX] Mesh set to VFX Graph: {generatedMesh.name}");
                    Debug.Log($"[VFX] Vertex count: {generatedMesh.vertexCount}");
                    Debug.Log($"[VFX] Bounds: {generatedMesh.bounds}");
                    
                    // VFXを再初期化（必要な場合）
                    visualEffect.Reinit();
                    visualEffect.Play();
                }
                else
                {
                    Debug.LogWarning("[VFX] VisualEffect or Mesh is null!");
                }
                
            }
        }
        // Example 2: Convert from assigned texture
        else if (testTexture != null)
        {
            generatedModel = converter.ConvertPNGTo3D(testTexture);
            ExtractMeshReference();
            Debug.Log($"Successfully converted assigned texture: {testTexture.name}");
            
            // VFX Graphにメッシュを設定
            if (visualEffect != null && generatedMesh != null)
            {
                visualEffect.SetMesh("LogoMesh", generatedMesh);
                visualEffect.Reinit();
                visualEffect.Play();
            }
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
        ExtractMeshReference();
        
        // Update VFX Graph
        if (visualEffect != null && generatedMesh != null)
        {
            visualEffect.SetMesh("LogoMesh", generatedMesh);
            visualEffect.Reinit();
            visualEffect.Play();
        }
    }
    
    // Extract mesh reference from the generated model
    private void ExtractMeshReference()
    {
        if (generatedModel != null)
        {
            MeshFilter meshFilter = generatedModel.GetComponentInChildren<MeshFilter>();
            if (meshFilter != null)
            {
                generatedMesh = meshFilter.mesh;
                Debug.Log($"Mesh extracted: {generatedMesh.vertexCount} vertices, {generatedMesh.triangles.Length / 3} triangles");
            }
            else
            {
                Debug.LogWarning("No MeshFilter found in generated model!");
            }
        }
    }
    
    // Get mesh data
    public MeshData GetMeshData()
    {
        if (generatedMesh == null) return null;
        
        return new MeshData
        {
            vertices = generatedMesh.vertices,
            triangles = generatedMesh.triangles,
            colors = generatedMesh.colors,
            normals = generatedMesh.normals,
            bounds = generatedMesh.bounds
        };
    }
    
    // Save mesh as asset
    public void SaveMeshAsAsset(string assetName = null)
    {
        #if UNITY_EDITOR
        if (generatedMesh == null)
        {
            Debug.LogError("No mesh to save!");
            return;
        }
        
        string path = UnityEditor.EditorUtility.SaveFilePanelInProject(
            "Save Mesh Asset",
            assetName ?? "LoMo3D_Mesh",
            "asset",
            "Save mesh as asset file"
        );
        
        if (!string.IsNullOrEmpty(path))
        {
            // Create a copy of the mesh to save
            Mesh meshCopy = Instantiate(generatedMesh);
            meshCopy.name = System.IO.Path.GetFileNameWithoutExtension(path);
            
            UnityEditor.AssetDatabase.CreateAsset(meshCopy, path);
            UnityEditor.AssetDatabase.SaveAssets();
            Debug.Log($"Mesh saved to: {path}");
        }
        #else
        Debug.LogWarning("SaveMeshAsAsset is only available in Unity Editor!");
        #endif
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
    
    // VFX Graph用のメッシュ準備
    public void PrepareForVFX()
    {
        if (generatedMesh == null) return;
        
        // メッシュの法線を確認・修正
        if (generatedMesh.normals.Length == 0)
        {
            generatedMesh.RecalculateNormals();
            Debug.Log("[VFX] Normals recalculated");
        }
        
        // メッシュのバウンズを確認
        generatedMesh.RecalculateBounds();
        
        // UVがない場合は生成（VFXで必要な場合）
        if (generatedMesh.uv.Length == 0)
        {
            Vector2[] uvs = new Vector2[generatedMesh.vertices.Length];
            for (int i = 0; i < uvs.Length; i++)
            {
                uvs[i] = new Vector2(
                    generatedMesh.vertices[i].x / generatedMesh.bounds.size.x + 0.5f,
                    generatedMesh.vertices[i].y / generatedMesh.bounds.size.y + 0.5f
                );
            }
            generatedMesh.uv = uvs;
            Debug.Log("[VFX] UVs generated");
        }
        
        // VFXに設定
        if (visualEffect != null)
        {
            visualEffect.SetMesh("LogoMesh", generatedMesh);
            visualEffect.SetFloat("MeshScale", Mathf.Max(generatedMesh.bounds.size.x, generatedMesh.bounds.size.y));
            visualEffect.SetVector3("MeshCenter", generatedMesh.bounds.center);
            visualEffect.Reinit();
            visualEffect.Play();
            
            Debug.Log("[VFX] Mesh prepared and set to VFX Graph");
        }
    }
    
    // テスト用：シンプルなキューブメッシュで確認
    [ContextMenu("Test with Cube Mesh")]
    public void TestWithCubeMesh()
    {
        generatedMesh = GameObject.CreatePrimitive(PrimitiveType.Cube).GetComponent<MeshFilter>().sharedMesh;
        
        if (visualEffect != null)
        {
            visualEffect.SetMesh("LogoMesh", generatedMesh);
            visualEffect.Reinit();
            visualEffect.Play();
            Debug.Log("[VFX] Test cube mesh set");
        }
    }
}
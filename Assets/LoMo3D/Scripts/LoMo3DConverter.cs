using System.Collections.Generic;
using UnityEngine;

public class LoMo3DConverter : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float extrusionDepth = 10f;
    [SerializeField] private float pixelSize = 1f;
    [SerializeField] private Material defaultMaterial;
    
    [Header("Material Properties")]
    [Range(0f, 1f)] public float metallic = 0f;
    [Range(0f, 1f)] public float smoothness = 0.5f;
    
    private struct PixelData
    {
        public bool isActive;
        public Color color;
    }
    
    public GameObject ConvertPNGTo3D(Texture2D texture)
    {
        if (texture == null)
        {
            Debug.LogError("Texture is null!");
            return null;
        }
        
        // Create parent object
        GameObject parentObject = new GameObject("LoMo3D_Model");
        
        // Get pixel data
        int width = texture.width;
        int height = texture.height;
        Color[] pixels = texture.GetPixels();
        
        // Create 2D array for pixel states
        PixelData[,] pixelGrid = new PixelData[width, height];
        
        // Process pixels
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int idx = y * width + x;
                Color pixelColor = pixels[idx];
                
                pixelGrid[x, y] = new PixelData
                {
                    isActive = pixelColor.a > 0.5f, // Alpha > 128/255
                    color = pixelColor
                };
            }
        }
        
        // Create mesh
        Mesh combinedMesh = CreateVoxelMesh(pixelGrid, width, height);
        
        // Create mesh renderer
        GameObject meshObject = new GameObject("Mesh");
        meshObject.transform.parent = parentObject.transform;
        
        MeshFilter meshFilter = meshObject.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = meshObject.AddComponent<MeshRenderer>();
        
        meshFilter.mesh = combinedMesh;
        
        // Apply material
        if (defaultMaterial == null)
        {
            // Try to use our custom vertex color shader first
            Shader vertexColorShader = Shader.Find("LoMo3D/VertexColorLit");
            if (vertexColorShader == null)
            {
                vertexColorShader = Shader.Find("Standard");
            }
            defaultMaterial = new Material(vertexColorShader);
        }
        
        Material mat = new Material(defaultMaterial);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Glossiness", smoothness);
        
        // Enable vertex colors if using standard shader
        if (mat.shader.name == "Standard")
        {
            mat.EnableKeyword("_VERTEXCOLOR");
        }
        
        meshRenderer.material = mat;
        
        // Center the object
        CenterObject(parentObject);
        
        return parentObject;
    }
    
    private Mesh CreateVoxelMesh(PixelData[,] pixelGrid, int width, int height)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        List<Color> colors = new List<Color>();
        List<Vector3> normals = new List<Vector3>();
        
        // Process each pixel
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (pixelGrid[x, y].isActive)
                {
                    // Calculate position (centered)
                    float posX = (x - width / 2f) * pixelSize;
                    float posY = (height / 2f - y) * pixelSize;
                    float posZ = 0;
                    
                    // Check neighbors for optimization
                    bool hasLeft = x > 0 && pixelGrid[x - 1, y].isActive;
                    bool hasRight = x < width - 1 && pixelGrid[x + 1, y].isActive;
                    bool hasTop = y > 0 && pixelGrid[x, y - 1].isActive;
                    bool hasBottom = y < height - 1 && pixelGrid[x, y + 1].isActive;
                    
                    // Create optimized box
                    CreateOptimizedVoxel(
                        vertices, triangles, colors, normals,
                        new Vector3(posX, posY, posZ),
                        pixelSize, pixelSize, extrusionDepth,
                        !hasLeft, !hasRight, !hasTop, !hasBottom,
                        pixelGrid[x, y].color
                    );
                }
            }
        }
        
        // Create mesh
        Mesh mesh = new Mesh();
        mesh.name = "LoMo3D_VoxelMesh";
        
        // Use 32-bit indices for large meshes
        if (vertices.Count > 65535)
        {
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }
        
        mesh.vertices = vertices.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.colors = colors.ToArray();
        mesh.normals = normals.ToArray();
        
        // Calculate bounds
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        
        return mesh;
    }
    
    private void CreateOptimizedVoxel(
        List<Vector3> vertices, List<int> triangles, 
        List<Color> colors, List<Vector3> normals,
        Vector3 position, float width, float height, float depth,
        bool showLeft, bool showRight, bool showTop, bool showBottom,
        Color color)
    {
        float hw = width / 2f;
        float hh = height / 2f;
        float hd = depth / 2f;
        
        int vertexStart = vertices.Count;
        
        // Front face - outer side (always visible)
        vertices.Add(position + new Vector3(-hw, -hh, hd));
        vertices.Add(position + new Vector3(hw, -hh, hd));
        vertices.Add(position + new Vector3(hw, hh, hd));
        vertices.Add(position + new Vector3(-hw, hh, hd));
        
        for (int i = 0; i < 4; i++)
        {
            colors.Add(color);
            normals.Add(Vector3.forward);
        }
        
        triangles.Add(vertexStart);
        triangles.Add(vertexStart + 2);
        triangles.Add(vertexStart + 1);
        triangles.Add(vertexStart);
        triangles.Add(vertexStart + 3);
        triangles.Add(vertexStart + 2);
        
        // Front face - inner side (for double-sided rendering)
        vertexStart = vertices.Count;
        vertices.Add(position + new Vector3(-hw, -hh, hd));
        vertices.Add(position + new Vector3(-hw, hh, hd));
        vertices.Add(position + new Vector3(hw, hh, hd));
        vertices.Add(position + new Vector3(hw, -hh, hd));
        
        for (int i = 0; i < 4; i++)
        {
            colors.Add(color);
            normals.Add(Vector3.back);
        }
        
        triangles.Add(vertexStart);
        triangles.Add(vertexStart + 2);
        triangles.Add(vertexStart + 1);
        triangles.Add(vertexStart);
        triangles.Add(vertexStart + 3);
        triangles.Add(vertexStart + 2);
        
        // Back face - outer side (always visible)
        vertexStart = vertices.Count;
        vertices.Add(position + new Vector3(hw, -hh, -hd));
        vertices.Add(position + new Vector3(-hw, -hh, -hd));
        vertices.Add(position + new Vector3(-hw, hh, -hd));
        vertices.Add(position + new Vector3(hw, hh, -hd));
        
        for (int i = 0; i < 4; i++)
        {
            colors.Add(color);
            normals.Add(Vector3.back);
        }
        
        triangles.Add(vertexStart);
        triangles.Add(vertexStart + 2);
        triangles.Add(vertexStart + 1);
        triangles.Add(vertexStart);
        triangles.Add(vertexStart + 3);
        triangles.Add(vertexStart + 2);
        
        // Back face - inner side
        vertexStart = vertices.Count;
        vertices.Add(position + new Vector3(hw, -hh, -hd));
        vertices.Add(position + new Vector3(hw, hh, -hd));
        vertices.Add(position + new Vector3(-hw, hh, -hd));
        vertices.Add(position + new Vector3(-hw, -hh, -hd));
        
        for (int i = 0; i < 4; i++)
        {
            colors.Add(color);
            normals.Add(Vector3.forward);
        }
        
        triangles.Add(vertexStart);
        triangles.Add(vertexStart + 2);
        triangles.Add(vertexStart + 1);
        triangles.Add(vertexStart);
        triangles.Add(vertexStart + 3);
        triangles.Add(vertexStart + 2);
        
        // Left face
        if (showLeft)
        {
            // Outer side
            vertexStart = vertices.Count;
            
            vertices.Add(position + new Vector3(-hw, -hh, -hd));
            vertices.Add(position + new Vector3(-hw, -hh, hd));
            vertices.Add(position + new Vector3(-hw, hh, hd));
            vertices.Add(position + new Vector3(-hw, hh, -hd));
            
            for (int i = 0; i < 4; i++)
            {
                colors.Add(color);
                normals.Add(Vector3.left);
            }
            
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 2);
            triangles.Add(vertexStart + 1);
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 3);
            triangles.Add(vertexStart + 2);
            
            // Inner side
            vertexStart = vertices.Count;
            
            vertices.Add(position + new Vector3(-hw, -hh, -hd));
            vertices.Add(position + new Vector3(-hw, hh, -hd));
            vertices.Add(position + new Vector3(-hw, hh, hd));
            vertices.Add(position + new Vector3(-hw, -hh, hd));
            
            for (int i = 0; i < 4; i++)
            {
                colors.Add(color);
                normals.Add(Vector3.right);
            }
            
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 2);
            triangles.Add(vertexStart + 1);
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 3);
            triangles.Add(vertexStart + 2);
        }
        
        // Right face
        if (showRight)
        {
            // Outer side
            vertexStart = vertices.Count;
            
            vertices.Add(position + new Vector3(hw, -hh, hd));
            vertices.Add(position + new Vector3(hw, -hh, -hd));
            vertices.Add(position + new Vector3(hw, hh, -hd));
            vertices.Add(position + new Vector3(hw, hh, hd));
            
            for (int i = 0; i < 4; i++)
            {
                colors.Add(color);
                normals.Add(Vector3.right);
            }
            
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 2);
            triangles.Add(vertexStart + 1);
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 3);
            triangles.Add(vertexStart + 2);
            
            // Inner side
            vertexStart = vertices.Count;
            
            vertices.Add(position + new Vector3(hw, -hh, hd));
            vertices.Add(position + new Vector3(hw, hh, hd));
            vertices.Add(position + new Vector3(hw, hh, -hd));
            vertices.Add(position + new Vector3(hw, -hh, -hd));
            
            for (int i = 0; i < 4; i++)
            {
                colors.Add(color);
                normals.Add(Vector3.left);
            }
            
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 2);
            triangles.Add(vertexStart + 1);
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 3);
            triangles.Add(vertexStart + 2);
        }
        
        // Top face
        if (showTop)
        {
            // Outer side
            vertexStart = vertices.Count;
            
            vertices.Add(position + new Vector3(-hw, hh, hd));
            vertices.Add(position + new Vector3(hw, hh, hd));
            vertices.Add(position + new Vector3(hw, hh, -hd));
            vertices.Add(position + new Vector3(-hw, hh, -hd));
            
            for (int i = 0; i < 4; i++)
            {
                colors.Add(color);
                normals.Add(Vector3.up);
            }
            
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 2);
            triangles.Add(vertexStart + 1);
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 3);
            triangles.Add(vertexStart + 2);
            
            // Inner side
            vertexStart = vertices.Count;
            
            vertices.Add(position + new Vector3(-hw, hh, hd));
            vertices.Add(position + new Vector3(-hw, hh, -hd));
            vertices.Add(position + new Vector3(hw, hh, -hd));
            vertices.Add(position + new Vector3(hw, hh, hd));
            
            for (int i = 0; i < 4; i++)
            {
                colors.Add(color);
                normals.Add(Vector3.down);
            }
            
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 2);
            triangles.Add(vertexStart + 1);
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 3);
            triangles.Add(vertexStart + 2);
        }
        
        // Bottom face
        if (showBottom)
        {
            // Outer side
            vertexStart = vertices.Count;
            
            vertices.Add(position + new Vector3(-hw, -hh, -hd));
            vertices.Add(position + new Vector3(hw, -hh, -hd));
            vertices.Add(position + new Vector3(hw, -hh, hd));
            vertices.Add(position + new Vector3(-hw, -hh, hd));
            
            for (int i = 0; i < 4; i++)
            {
                colors.Add(color);
                normals.Add(Vector3.down);
            }
            
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 2);
            triangles.Add(vertexStart + 1);
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 3);
            triangles.Add(vertexStart + 2);
            
            // Inner side
            vertexStart = vertices.Count;
            
            vertices.Add(position + new Vector3(-hw, -hh, -hd));
            vertices.Add(position + new Vector3(-hw, -hh, hd));
            vertices.Add(position + new Vector3(hw, -hh, hd));
            vertices.Add(position + new Vector3(hw, -hh, -hd));
            
            for (int i = 0; i < 4; i++)
            {
                colors.Add(color);
                normals.Add(Vector3.up);
            }
            
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 2);
            triangles.Add(vertexStart + 1);
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 3);
            triangles.Add(vertexStart + 2);
        }
    }
    
    private void CenterObject(GameObject obj)
    {
        // Calculate bounds
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
        }
        
        // Center at origin
        Vector3 offset = -bounds.center;
        obj.transform.position = offset;
    }
    
    // Helper method to load texture from file path
    public Texture2D LoadPNG(string filePath)
    {
        byte[] fileData;
        
        if (System.IO.File.Exists(filePath))
        {
            fileData = System.IO.File.ReadAllBytes(filePath);
            Texture2D tex = new Texture2D(2, 2);
            tex.LoadImage(fileData);
            return tex;
        }
        
        return null;
    }
}
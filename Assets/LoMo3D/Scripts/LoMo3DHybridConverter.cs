using System.Collections.Generic;
using UnityEngine;

public class LoMo3DHybridConverter : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float extrusionDepth = 10f;
    [SerializeField] private float pixelSize = 1f;
    [SerializeField] private Material defaultMaterial;
    
    [Header("Smoothing Settings")]
    [Range(0f, 1f)] public float cornerRadius = 0.3f;
    [SerializeField] private int smoothSegments = 3;
    
    [Header("Material Properties")]
    [Range(0f, 1f)] public float metallic = 0f;
    [Range(0f, 1f)] public float smoothness = 0.5f;
    
    private struct PixelData
    {
        public bool isActive;
        public Color color;
        public bool hasTransparentNeighbor;
        public int neighborCount;
    }
    
    public GameObject ConvertPNGTo3D(Texture2D texture)
    {
        if (texture == null)
        {
            Debug.LogError("Texture is null!");
            return null;
        }
        
        Debug.Log($"[HybridConverter] Starting conversion for texture: {texture.name} ({texture.width}x{texture.height})");
        
        // Create parent object
        GameObject parentObject = new GameObject("LoMo3D_Hybrid");
        
        // Get pixel data
        int width = texture.width;
        int height = texture.height;
        Color[] pixels = texture.GetPixels();
        
        // Analyze pixels and their neighbors
        PixelData[,] pixelGrid = AnalyzePixels(pixels, width, height);
        
        // Create mesh
        Mesh combinedMesh = CreateHybridMesh(pixelGrid, width, height);
        
        // Create mesh renderer
        GameObject meshObject = new GameObject("Mesh");
        meshObject.transform.parent = parentObject.transform;
        
        MeshFilter meshFilter = meshObject.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = meshObject.AddComponent<MeshRenderer>();
        
        meshFilter.mesh = combinedMesh;
        
        // Apply material
        if (defaultMaterial == null)
        {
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
        
        if (mat.shader.name == "Standard")
        {
            mat.EnableKeyword("_VERTEXCOLOR");
        }
        
        meshRenderer.material = mat;
        
        // Center the object
        CenterObject(parentObject);
        
        Debug.Log($"[HybridConverter] Mesh generated: {combinedMesh.vertexCount} vertices, {combinedMesh.triangles.Length / 3} triangles");
        
        return parentObject;
    }
    
    private PixelData[,] AnalyzePixels(Color[] pixels, int width, int height)
    {
        PixelData[,] pixelGrid = new PixelData[width, height];
        
        // First pass: mark active pixels
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int idx = y * width + x;
                Color pixelColor = pixels[idx];
                
                pixelGrid[x, y] = new PixelData
                {
                    isActive = pixelColor.a > 0.5f,
                    color = pixelColor,
                    hasTransparentNeighbor = false,
                    neighborCount = 0
                };
            }
        }
        
        // Second pass: analyze neighbors
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (!pixelGrid[x, y].isActive) continue;
                
                int activeNeighbors = 0;
                bool hasTransparent = false;
                
                // Check 8 neighbors
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        
                        int nx = x + dx;
                        int ny = y + dy;
                        
                        if (nx >= 0 && nx < width && ny >= 0 && ny < height)
                        {
                            if (pixelGrid[nx, ny].isActive)
                                activeNeighbors++;
                            else
                                hasTransparent = true;
                        }
                        else
                        {
                            hasTransparent = true;
                        }
                    }
                }
                
                pixelGrid[x, y].hasTransparentNeighbor = hasTransparent;
                pixelGrid[x, y].neighborCount = activeNeighbors;
            }
        }
        
        return pixelGrid;
    }
    
    private Mesh CreateHybridMesh(PixelData[,] pixelGrid, int width, int height)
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
                    float posX = (x - width / 2f) * pixelSize;
                    float posY = (height / 2f - y) * pixelSize;
                    float posZ = 0;
                    
                    Vector3 position = new Vector3(posX, posY, posZ);
                    Color color = pixelGrid[x, y].color;
                    
                    // Determine pixel type
                    bool isEdge = pixelGrid[x, y].hasTransparentNeighbor;
                    bool isCorner = isEdge && pixelGrid[x, y].neighborCount <= 3;
                    
                    if (isCorner && cornerRadius > 0)
                    {
                        // Create rounded corner
                        CreateRoundedCorner(vertices, triangles, colors, normals,
                            position, pixelSize, extrusionDepth, cornerRadius,
                            GetCornerType(pixelGrid, x, y, width, height), color);
                    }
                    else
                    {
                        // Create standard flat box
                        CreateFlatBox(vertices, triangles, colors, normals,
                            position, pixelSize, extrusionDepth, color);
                    }
                }
            }
        }
        
        // Create mesh
        Mesh mesh = new Mesh();
        mesh.name = "LoMo3D_HybridMesh";
        
        if (vertices.Count > 65535)
        {
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }
        
        mesh.vertices = vertices.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.colors = colors.ToArray();
        mesh.normals = normals.ToArray();
        
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        
        return mesh;
    }
    
    private void CreateFlatBox(List<Vector3> vertices, List<int> triangles,
        List<Color> colors, List<Vector3> normals,
        Vector3 position, float size, float depth, Color color)
    {
        float hs = size / 2f;
        float hd = depth / 2f;
        
        int vertexStart = vertices.Count;
        
        // Front face
        vertices.Add(position + new Vector3(-hs, -hs, hd));
        vertices.Add(position + new Vector3(hs, -hs, hd));
        vertices.Add(position + new Vector3(hs, hs, hd));
        vertices.Add(position + new Vector3(-hs, hs, hd));
        
        for (int i = 0; i < 4; i++)
        {
            colors.Add(color);
            normals.Add(Vector3.forward);
        }
        
        AddQuad(triangles, vertexStart, false);
        
        // Back face
        vertexStart = vertices.Count;
        vertices.Add(position + new Vector3(hs, -hs, -hd));
        vertices.Add(position + new Vector3(-hs, -hs, -hd));
        vertices.Add(position + new Vector3(-hs, hs, -hd));
        vertices.Add(position + new Vector3(hs, hs, -hd));
        
        for (int i = 0; i < 4; i++)
        {
            colors.Add(color);
            normals.Add(Vector3.back);
        }
        
        AddQuad(triangles, vertexStart, false);
        
        // Other faces (left, right, top, bottom)
        CreateSideFaces(vertices, triangles, colors, normals, position, hs, hd, color);
    }
    
    
    private void CreateRoundedCorner(List<Vector3> vertices, List<int> triangles,
        List<Color> colors, List<Vector3> normals,
        Vector3 position, float size, float depth, float radius,
        CornerType cornerType, Color color)
    {
        float hs = size / 2f;
        float hd = depth / 2f;
        float r = radius * size * 0.5f;
        
        // Create main box with rounded corner
        CreateFlatBox(vertices, triangles, colors, normals, position, size - r * 2, depth - r * 2, color);
        
        // Add rounded corner based on type
        Vector3 cornerOffset = Vector3.zero;
        Vector3 cornerDir1 = Vector3.zero;
        Vector3 cornerDir2 = Vector3.zero;
        
        switch (cornerType)
        {
            case CornerType.TopLeft:
                cornerOffset = new Vector3(-hs + r, hs - r, 0);
                cornerDir1 = Vector3.left;
                cornerDir2 = Vector3.up;
                break;
            case CornerType.TopRight:
                cornerOffset = new Vector3(hs - r, hs - r, 0);
                cornerDir1 = Vector3.right;
                cornerDir2 = Vector3.up;
                break;
            case CornerType.BottomLeft:
                cornerOffset = new Vector3(-hs + r, -hs + r, 0);
                cornerDir1 = Vector3.left;
                cornerDir2 = Vector3.down;
                break;
            case CornerType.BottomRight:
                cornerOffset = new Vector3(hs - r, -hs + r, 0);
                cornerDir1 = Vector3.right;
                cornerDir2 = Vector3.down;
                break;
        }
        
        CreateCornerSegments(vertices, triangles, colors, normals,
            position + cornerOffset, r, depth - r * 2,
            cornerDir1, cornerDir2, smoothSegments, color);
    }
    
    private void CreateCornerSegments(List<Vector3> vertices, List<int> triangles,
        List<Color> colors, List<Vector3> normals,
        Vector3 center, float radius, float depth,
        Vector3 dir1, Vector3 dir2, int segments, Color color)
    {
        float angleStep = 90f / segments;
        float hd = depth / 2f;
        
        // Create corner arc
        for (int i = 0; i <= segments; i++)
        {
            float angle = i * angleStep * Mathf.Deg2Rad;
            float x = Mathf.Cos(angle) * radius;
            float y = Mathf.Sin(angle) * radius;
            
            Vector3 offset = dir1 * x + dir2 * y;
            Vector3 normal = offset.normalized;
            
            // Front vertex
            vertices.Add(center + offset + Vector3.forward * hd);
            colors.Add(color);
            normals.Add(normal);
            
            // Back vertex
            vertices.Add(center + offset + Vector3.back * hd);
            colors.Add(color);
            normals.Add(normal);
        }
        
        // Create triangles
        int vertexStart = vertices.Count - (segments + 1) * 2;
        for (int i = 0; i < segments; i++)
        {
            int v0 = vertexStart + i * 2;
            int v1 = vertexStart + i * 2 + 1;
            int v2 = vertexStart + (i + 1) * 2;
            int v3 = vertexStart + (i + 1) * 2 + 1;
            
            // Front face
            triangles.Add(v0);
            triangles.Add(v2);
            triangles.Add(v1);
            triangles.Add(v1);
            triangles.Add(v2);
            triangles.Add(v3);
        }
    }
    
    
    private void CreateSideFaces(List<Vector3> vertices, List<int> triangles,
        List<Color> colors, List<Vector3> normals,
        Vector3 position, float hs, float hd, Color color)
    {
        int vertexStart;
        
        // Left face
        vertexStart = vertices.Count;
        vertices.Add(position + new Vector3(-hs, -hs, -hd));
        vertices.Add(position + new Vector3(-hs, -hs, hd));
        vertices.Add(position + new Vector3(-hs, hs, hd));
        vertices.Add(position + new Vector3(-hs, hs, -hd));
        
        for (int i = 0; i < 4; i++)
        {
            colors.Add(color);
            normals.Add(Vector3.left);
        }
        AddQuad(triangles, vertexStart, false);
        
        // Right face
        vertexStart = vertices.Count;
        vertices.Add(position + new Vector3(hs, -hs, hd));
        vertices.Add(position + new Vector3(hs, -hs, -hd));
        vertices.Add(position + new Vector3(hs, hs, -hd));
        vertices.Add(position + new Vector3(hs, hs, hd));
        
        for (int i = 0; i < 4; i++)
        {
            colors.Add(color);
            normals.Add(Vector3.right);
        }
        AddQuad(triangles, vertexStart, false);
        
        // Top face
        vertexStart = vertices.Count;
        vertices.Add(position + new Vector3(-hs, hs, hd));
        vertices.Add(position + new Vector3(hs, hs, hd));
        vertices.Add(position + new Vector3(hs, hs, -hd));
        vertices.Add(position + new Vector3(-hs, hs, -hd));
        
        for (int i = 0; i < 4; i++)
        {
            colors.Add(color);
            normals.Add(Vector3.up);
        }
        AddQuad(triangles, vertexStart, false);
        
        // Bottom face
        vertexStart = vertices.Count;
        vertices.Add(position + new Vector3(-hs, -hs, -hd));
        vertices.Add(position + new Vector3(hs, -hs, -hd));
        vertices.Add(position + new Vector3(hs, -hs, hd));
        vertices.Add(position + new Vector3(-hs, -hs, hd));
        
        for (int i = 0; i < 4; i++)
        {
            colors.Add(color);
            normals.Add(Vector3.down);
        }
        AddQuad(triangles, vertexStart, false);
    }
    
    private void AddQuad(List<int> triangles, int vertexStart, bool reverse)
    {
        if (reverse)
        {
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 1);
            triangles.Add(vertexStart + 2);
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 2);
            triangles.Add(vertexStart + 3);
        }
        else
        {
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 2);
            triangles.Add(vertexStart + 1);
            triangles.Add(vertexStart);
            triangles.Add(vertexStart + 3);
            triangles.Add(vertexStart + 2);
        }
    }
    
    private enum CornerType
    {
        None, TopLeft, TopRight, BottomLeft, BottomRight
    }
    
    
    private CornerType GetCornerType(PixelData[,] grid, int x, int y, int width, int height)
    {
        bool left = x == 0 || !grid[x - 1, y].isActive;
        bool right = x == width - 1 || !grid[x + 1, y].isActive;
        bool top = y == 0 || !grid[x, y - 1].isActive;
        bool bottom = y == height - 1 || !grid[x, y + 1].isActive;
        
        if (left && top) return CornerType.TopLeft;
        if (right && top) return CornerType.TopRight;
        if (left && bottom) return CornerType.BottomLeft;
        if (right && bottom) return CornerType.BottomRight;
        
        return CornerType.None;
    }
    
    private void CenterObject(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
        }
        
        Vector3 offset = -bounds.center;
        obj.transform.position = offset;
    }
    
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
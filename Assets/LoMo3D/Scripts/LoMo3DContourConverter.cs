using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class LoMo3DContourConverter : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float extrusionDepth = 10f;
    [SerializeField] private float scale = 1f;
    [SerializeField] private Material defaultMaterial;
    
    [Header("Contour Settings")]
    [Range(0.1f, 5f)] public float smoothingAmount = 1f;
    [Range(3, 20)] public int smoothingIterations = 5;
    [Range(0f, 10f)] public float simplifyTolerance = 1f;
    [SerializeField] private bool detectHoles = true;
    
    [Header("Material Properties")]
    [Range(0f, 1f)] public float metallic = 0f;
    [Range(0f, 1f)] public float smoothness = 0.5f;
    
    private class Contour
    {
        public List<Vector2> points = new List<Vector2>();
        public bool isHole = false;
        public Color averageColor = Color.white;
    }
    
    public GameObject ConvertPNGTo3D(Texture2D texture)
    {
        if (texture == null)
        {
            Debug.LogError("Texture is null!");
            return null;
        }
        
        Debug.Log($"[ContourConverter] Starting conversion for texture: {texture.name} ({texture.width}x{texture.height})");
        
        // Create parent object
        GameObject parentObject = new GameObject("LoMo3D_Contour");
        
        // Extract contours from image
        List<Contour> contours = ExtractContours(texture);
        
        if (contours.Count == 0)
        {
            Debug.LogError("[ContourConverter] No contours found!");
            Destroy(parentObject);
            return null;
        }
        
        Debug.Log($"[ContourConverter] Found {contours.Count} contours");
        
        // Smooth and simplify contours
        foreach (var contour in contours)
        {
            contour.points = SimplifyContour(contour.points, simplifyTolerance);
            contour.points = SmoothContour(contour.points, smoothingIterations, smoothingAmount);
        }
        
        // Create 3D mesh from contours
        Mesh mesh = CreateMeshFromContours(contours, texture.width, texture.height);
        
        if (mesh == null || mesh.vertexCount == 0)
        {
            Debug.LogError("[ContourConverter] Failed to create mesh!");
            Destroy(parentObject);
            return null;
        }
        
        // Create mesh renderer
        GameObject meshObject = new GameObject("Mesh");
        meshObject.transform.parent = parentObject.transform;
        
        MeshFilter meshFilter = meshObject.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = meshObject.AddComponent<MeshRenderer>();
        
        meshFilter.mesh = mesh;
        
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
        meshRenderer.material = mat;
        
        // Center the object
        CenterObject(parentObject);
        
        Debug.Log($"[ContourConverter] Mesh generated: {mesh.vertexCount} vertices, {mesh.triangles.Length / 3} triangles");
        
        return parentObject;
    }
    
    private List<Contour> ExtractContours(Texture2D texture)
    {
        int width = texture.width;
        int height = texture.height;
        Color[] pixels = texture.GetPixels();
        
        // Create binary image
        bool[,] binaryImage = new bool[width, height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                binaryImage[x, y] = pixels[y * width + x].a > 0.5f;
            }
        }
        
        // Find contours
        List<Contour> contours = new List<Contour>();
        bool[,] visited = new bool[width, height];
        
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (!visited[x, y] && IsEdgePixel(binaryImage, x, y, width, height))
                {
                    Contour contour = TraceContour(binaryImage, visited, x, y, width, height);
                    if (contour.points.Count > 3)
                    {
                        // Calculate average color
                        contour.averageColor = CalculateAverageColor(pixels, contour, width, height);
                        contours.Add(contour);
                    }
                }
            }
        }
        
        // Detect holes if enabled
        if (detectHoles)
        {
            ClassifyContours(contours);
        }
        
        return contours;
    }
    
    private bool IsEdgePixel(bool[,] image, int x, int y, int width, int height)
    {
        if (!image[x, y]) return false;
        
        // Check if any neighbor is transparent
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                
                int nx = x + dx;
                int ny = y + dy;
                
                if (nx < 0 || nx >= width || ny < 0 || ny >= height || !image[nx, ny])
                {
                    return true;
                }
            }
        }
        
        return false;
    }
    
    private Contour TraceContour(bool[,] image, bool[,] visited, int startX, int startY, int width, int height)
    {
        Contour contour = new Contour();
        
        // Direction vectors for 8-connected tracing
        int[] dx = { 1, 1, 0, -1, -1, -1, 0, 1 };
        int[] dy = { 0, 1, 1, 1, 0, -1, -1, -1 };
        
        int x = startX;
        int y = startY;
        int dir = 0;
        
        do
        {
            contour.points.Add(new Vector2(x, y));
            visited[x, y] = true;
            
            // Find next edge pixel
            bool found = false;
            for (int i = 0; i < 8; i++)
            {
                int newDir = (dir + i) % 8;
                int nx = x + dx[newDir];
                int ny = y + dy[newDir];
                
                if (nx >= 0 && nx < width && ny >= 0 && ny < height)
                {
                    if (IsEdgePixel(image, nx, ny, width, height) && !visited[nx, ny])
                    {
                        x = nx;
                        y = ny;
                        dir = (newDir + 5) % 8; // Prefer continuing in similar direction
                        found = true;
                        break;
                    }
                }
            }
            
            if (!found)
            {
                // Try to close the contour
                for (int i = 0; i < 8; i++)
                {
                    int newDir = (dir + i) % 8;
                    int nx = x + dx[newDir];
                    int ny = y + dy[newDir];
                    
                    if (nx == startX && ny == startY)
                    {
                        found = true;
                        break;
                    }
                }
                
                if (!found) break;
            }
            
        } while (!(x == startX && y == startY) && contour.points.Count < width * height);
        
        return contour;
    }
    
    private List<Vector2> SimplifyContour(List<Vector2> points, float tolerance)
    {
        if (points.Count < 3 || tolerance <= 0) return points;
        
        // Douglas-Peucker algorithm
        List<Vector2> simplified = new List<Vector2>();
        SimplifyDouglasPeucker(points, 0, points.Count - 1, tolerance, simplified);
        
        // Ensure the contour is closed
        if (simplified.Count > 0 && simplified[0] != simplified[simplified.Count - 1])
        {
            simplified.Add(simplified[0]);
        }
        
        return simplified;
    }
    
    private void SimplifyDouglasPeucker(List<Vector2> points, int start, int end, float tolerance, List<Vector2> simplified)
    {
        if (end <= start + 1)
        {
            if (simplified.Count == 0 || simplified[simplified.Count - 1] != points[start])
                simplified.Add(points[start]);
            if (end == start + 1)
                simplified.Add(points[end]);
            return;
        }
        
        // Find point with maximum distance
        float maxDist = 0;
        int maxIndex = start;
        
        for (int i = start + 1; i < end; i++)
        {
            float dist = PointLineDistance(points[i], points[start], points[end]);
            if (dist > maxDist)
            {
                maxDist = dist;
                maxIndex = i;
            }
        }
        
        // If max distance is greater than tolerance, recursively simplify
        if (maxDist > tolerance)
        {
            SimplifyDouglasPeucker(points, start, maxIndex, tolerance, simplified);
            SimplifyDouglasPeucker(points, maxIndex, end, tolerance, simplified);
        }
        else
        {
            if (simplified.Count == 0 || simplified[simplified.Count - 1] != points[start])
                simplified.Add(points[start]);
            simplified.Add(points[end]);
        }
    }
    
    private float PointLineDistance(Vector2 point, Vector2 lineStart, Vector2 lineEnd)
    {
        Vector2 line = lineEnd - lineStart;
        float lineLength = line.magnitude;
        
        if (lineLength == 0) return Vector2.Distance(point, lineStart);
        
        float t = Mathf.Clamp01(Vector2.Dot(point - lineStart, line) / (lineLength * lineLength));
        Vector2 projection = lineStart + t * line;
        
        return Vector2.Distance(point, projection);
    }
    
    private List<Vector2> SmoothContour(List<Vector2> points, int iterations, float amount)
    {
        if (points.Count < 3) return points;
        
        List<Vector2> smoothed = new List<Vector2>(points);
        
        for (int iter = 0; iter < iterations; iter++)
        {
            List<Vector2> newPoints = new List<Vector2>();
            
            for (int i = 0; i < smoothed.Count; i++)
            {
                Vector2 prev = smoothed[(i - 1 + smoothed.Count) % smoothed.Count];
                Vector2 curr = smoothed[i];
                Vector2 next = smoothed[(i + 1) % smoothed.Count];
                
                // Laplacian smoothing
                Vector2 avg = (prev + next) * 0.5f;
                Vector2 smoothedPoint = Vector2.Lerp(curr, avg, amount);
                
                newPoints.Add(smoothedPoint);
            }
            
            smoothed = newPoints;
        }
        
        return smoothed;
    }
    
    private void ClassifyContours(List<Contour> contours)
    {
        // Sort by area (largest first)
        contours.Sort((a, b) => GetContourArea(b.points).CompareTo(GetContourArea(a.points)));
        
        // First contour is always outer boundary
        if (contours.Count > 0)
        {
            contours[0].isHole = false;
        }
        
        // Check if other contours are holes
        for (int i = 1; i < contours.Count; i++)
        {
            // Simple check: if contour is inside another, it's a hole
            contours[i].isHole = IsContourInside(contours[i], contours[0]);
        }
    }
    
    private float GetContourArea(List<Vector2> points)
    {
        float area = 0;
        for (int i = 0; i < points.Count; i++)
        {
            Vector2 p1 = points[i];
            Vector2 p2 = points[(i + 1) % points.Count];
            area += p1.x * p2.y - p2.x * p1.y;
        }
        return Mathf.Abs(area) * 0.5f;
    }
    
    private bool IsContourInside(Contour inner, Contour outer)
    {
        if (inner.points.Count == 0) return false;
        
        // Check if first point of inner contour is inside outer contour
        return IsPointInPolygon(inner.points[0], outer.points);
    }
    
    private bool IsPointInPolygon(Vector2 point, List<Vector2> polygon)
    {
        int n = polygon.Count;
        bool inside = false;
        
        Vector2 p1 = polygon[0];
        for (int i = 1; i <= n; i++)
        {
            Vector2 p2 = polygon[i % n];
            
            if (point.y > Mathf.Min(p1.y, p2.y))
            {
                if (point.y <= Mathf.Max(p1.y, p2.y))
                {
                    if (point.x <= Mathf.Max(p1.x, p2.x))
                    {
                        if (p1.y != p2.y)
                        {
                            float xinters = (point.y - p1.y) * (p2.x - p1.x) / (p2.y - p1.y) + p1.x;
                            if (p1.x == p2.x || point.x <= xinters)
                                inside = !inside;
                        }
                    }
                }
            }
            p1 = p2;
        }
        
        return inside;
    }
    
    private Color CalculateAverageColor(Color[] pixels, Contour contour, int width, int height)
    {
        if (contour.points.Count == 0) return Color.white;
        
        // Get bounding box
        float minX = float.MaxValue, minY = float.MaxValue;
        float maxX = float.MinValue, maxY = float.MinValue;
        
        foreach (var point in contour.points)
        {
            minX = Mathf.Min(minX, point.x);
            minY = Mathf.Min(minY, point.y);
            maxX = Mathf.Max(maxX, point.x);
            maxY = Mathf.Max(maxY, point.y);
        }
        
        // Sample colors inside the contour
        Color totalColor = Color.black;
        int count = 0;
        
        for (int y = (int)minY; y <= (int)maxY; y++)
        {
            for (int x = (int)minX; x <= (int)maxX; x++)
            {
                if (x >= 0 && x < width && y >= 0 && y < height)
                {
                    if (IsPointInPolygon(new Vector2(x, y), contour.points))
                    {
                        int idx = y * width + x;
                        if (pixels[idx].a > 0.5f)
                        {
                            totalColor += pixels[idx];
                            count++;
                        }
                    }
                }
            }
        }
        
        if (count > 0)
        {
            totalColor /= count;
            totalColor.a = 1f;
            return totalColor;
        }
        
        return Color.white;
    }
    
    private Mesh CreateMeshFromContours(List<Contour> contours, int textureWidth, int textureHeight)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        List<Color> colors = new List<Color>();
        
        float halfWidth = textureWidth * 0.5f;
        float halfHeight = textureHeight * 0.5f;
        
        foreach (var contour in contours)
        {
            if (contour.isHole) continue; // Skip holes for now
            
            // Convert 2D points to 3D
            List<Vector3> contour3D = new List<Vector3>();
            foreach (var point in contour.points)
            {
                Vector3 pos = new Vector3(
                    (point.x - halfWidth) * scale,
                    (halfHeight - point.y) * scale,
                    0
                );
                contour3D.Add(pos);
            }
            
            // Create extruded mesh
            CreateExtrudedMesh(contour3D, extrusionDepth, contour.averageColor, 
                vertices, triangles, colors);
        }
        
        // Create mesh
        Mesh mesh = new Mesh();
        mesh.name = "LoMo3D_ContourMesh";
        
        if (vertices.Count > 65535)
        {
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }
        
        mesh.vertices = vertices.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.colors = colors.ToArray();
        
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        
        return mesh;
    }
    
    private void CreateExtrudedMesh(List<Vector3> contour, float depth, Color color,
        List<Vector3> vertices, List<int> triangles, List<Color> colors)
    {
        int startVertex = vertices.Count;
        int pointCount = contour.Count;
        
        // Create front face
        List<int> frontIndices = new List<int>();
        foreach (var point in contour)
        {
            vertices.Add(point + Vector3.forward * depth * 0.5f);
            colors.Add(color);
            frontIndices.Add(vertices.Count - 1);
        }
        
        // Create back face
        List<int> backIndices = new List<int>();
        foreach (var point in contour)
        {
            vertices.Add(point + Vector3.back * depth * 0.5f);
            colors.Add(color);
            backIndices.Add(vertices.Count - 1);
        }
        
        // Triangulate front face
        TriangulatePolygon(frontIndices, triangles, false);
        
        // Triangulate back face
        TriangulatePolygon(backIndices, triangles, true);
        
        // Create side faces
        for (int i = 0; i < pointCount; i++)
        {
            int next = (i + 1) % pointCount;
            
            int f1 = frontIndices[i];
            int f2 = frontIndices[next];
            int b1 = backIndices[i];
            int b2 = backIndices[next];
            
            // Side quad
            triangles.Add(f1);
            triangles.Add(b1);
            triangles.Add(b2);
            
            triangles.Add(f1);
            triangles.Add(b2);
            triangles.Add(f2);
        }
    }
    
    private void TriangulatePolygon(List<int> indices, List<int> triangles, bool reverse)
    {
        // Simple ear clipping triangulation
        List<int> remaining = new List<int>(indices);
        
        while (remaining.Count > 3)
        {
            bool earFound = false;
            
            for (int i = 0; i < remaining.Count; i++)
            {
                int prev = (i - 1 + remaining.Count) % remaining.Count;
                int next = (i + 1) % remaining.Count;
                
                if (IsEar(remaining, prev, i, next))
                {
                    if (reverse)
                    {
                        triangles.Add(remaining[prev]);
                        triangles.Add(remaining[next]);
                        triangles.Add(remaining[i]);
                    }
                    else
                    {
                        triangles.Add(remaining[prev]);
                        triangles.Add(remaining[i]);
                        triangles.Add(remaining[next]);
                    }
                    
                    remaining.RemoveAt(i);
                    earFound = true;
                    break;
                }
            }
            
            if (!earFound)
            {
                // Fallback: just create a triangle fan
                for (int i = 1; i < remaining.Count - 1; i++)
                {
                    if (reverse)
                    {
                        triangles.Add(remaining[0]);
                        triangles.Add(remaining[i + 1]);
                        triangles.Add(remaining[i]);
                    }
                    else
                    {
                        triangles.Add(remaining[0]);
                        triangles.Add(remaining[i]);
                        triangles.Add(remaining[i + 1]);
                    }
                }
                break;
            }
        }
        
        // Add the last triangle
        if (remaining.Count == 3)
        {
            if (reverse)
            {
                triangles.Add(remaining[0]);
                triangles.Add(remaining[2]);
                triangles.Add(remaining[1]);
            }
            else
            {
                triangles.Add(remaining[0]);
                triangles.Add(remaining[1]);
                triangles.Add(remaining[2]);
            }
        }
    }
    
    private bool IsEar(List<int> polygon, int prev, int curr, int next)
    {
        // Simple ear check - could be improved
        return true;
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
using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(LoMo3DConverter))]
public class LoMo3DConverterEditor : Editor
{
    private Texture2D previewTexture;
    private string lastPath = "";
    
    public override void OnInspectorGUI()
    {
        LoMo3DConverter converter = (LoMo3DConverter)target;
        
        DrawDefaultInspector();
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("PNG to 3D Conversion", EditorStyles.boldLabel);
        
        // File selection
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Select PNG File", GUILayout.Height(30)))
        {
            string path = EditorUtility.OpenFilePanel("Select PNG Image", "", "png");
            if (!string.IsNullOrEmpty(path))
            {
                lastPath = path;
                previewTexture = LoadTextureFromPath(path);
            }
        }
        
        if (previewTexture != null && GUILayout.Button("Convert to 3D", GUILayout.Height(30)))
        {
            ConvertTextureTo3D(converter, previewTexture);
        }
        EditorGUILayout.EndHorizontal();
        
        // Texture drag and drop area
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Or Drag & Drop Texture:", EditorStyles.boldLabel);
        
        Rect dropArea = GUILayoutUtility.GetRect(0, 100, GUILayout.ExpandWidth(true));
        GUI.Box(dropArea, "Drop PNG Texture Here");
        
        Event evt = Event.current;
        
        switch (evt.type)
        {
            case EventType.DragUpdated:
            case EventType.DragPerform:
                if (!dropArea.Contains(evt.mousePosition))
                    return;
                
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                
                if (evt.type == EventType.DragPerform)
                {
                    DragAndDrop.AcceptDrag();
                    
                    foreach (UnityEngine.Object draggedObject in DragAndDrop.objectReferences)
                    {
                        if (draggedObject is Texture2D texture)
                        {
                            previewTexture = texture;
                            ConvertTextureTo3D(converter, texture);
                            break;
                        }
                    }
                }
                break;
        }
        
        // Preview
        if (previewTexture != null)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Preview:", EditorStyles.boldLabel);
            
            float maxSize = 200f;
            float width = previewTexture.width;
            float height = previewTexture.height;
            float scale = Mathf.Min(maxSize / width, maxSize / height);
            
            Rect previewRect = GUILayoutUtility.GetRect(width * scale, height * scale);
            EditorGUI.DrawPreviewTexture(previewRect, previewTexture);
            
            EditorGUILayout.LabelField($"Size: {previewTexture.width} x {previewTexture.height}");
        }
        
        // Batch conversion
        EditorGUILayout.Space();
        if (GUILayout.Button("Batch Convert Multiple PNGs", GUILayout.Height(25)))
        {
            BatchConvert(converter);
        }
    }
    
    private Texture2D LoadTextureFromPath(string path)
    {
        byte[] fileData = System.IO.File.ReadAllBytes(path);
        Texture2D tex = new Texture2D(2, 2);
        tex.LoadImage(fileData);
        return tex;
    }
    
    private void ConvertTextureTo3D(LoMo3DConverter converter, Texture2D texture)
    {
        GameObject result = converter.ConvertPNGTo3D(texture);
        
        if (result != null)
        {
            // Select the created object
            Selection.activeGameObject = result;
            
            // Focus on it in the scene view
            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.FrameSelected();
            }
            
            // Register undo
            Undo.RegisterCreatedObjectUndo(result, "Create LoMo3D Model");
            
            EditorUtility.DisplayDialog("Success", 
                $"Successfully created 3D model from {texture.name}", "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Error", 
                "Failed to create 3D model. Check the console for errors.", "OK");
        }
    }
    
    private void BatchConvert(LoMo3DConverter converter)
    {
        string folderPath = EditorUtility.OpenFolderPanel("Select Folder with PNG Files", "", "");
        if (string.IsNullOrEmpty(folderPath)) return;
        
        string[] pngFiles = System.IO.Directory.GetFiles(folderPath, "*.png");
        
        if (pngFiles.Length == 0)
        {
            EditorUtility.DisplayDialog("No Files", "No PNG files found in the selected folder.", "OK");
            return;
        }
        
        GameObject batchParent = new GameObject($"LoMo3D_Batch_{System.DateTime.Now:yyyyMMdd_HHmmss}");
        int converted = 0;
        
        for (int i = 0; i < pngFiles.Length; i++)
        {
            string file = pngFiles[i];
            string fileName = System.IO.Path.GetFileNameWithoutExtension(file);
            
            EditorUtility.DisplayProgressBar("Batch Converting", 
                $"Converting {fileName}... ({i + 1}/{pngFiles.Length})", 
                (float)(i + 1) / pngFiles.Length);
            
            try
            {
                Texture2D tex = LoadTextureFromPath(file);
                GameObject model = converter.ConvertPNGTo3D(tex);
                
                if (model != null)
                {
                    model.name = $"LoMo3D_{fileName}";
                    model.transform.parent = batchParent.transform;
                    model.transform.localPosition = new Vector3(converted * 50, 0, 0);
                    converted++;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to convert {fileName}: {e.Message}");
            }
        }
        
        EditorUtility.ClearProgressBar();
        
        if (converted > 0)
        {
            Selection.activeGameObject = batchParent;
            Undo.RegisterCreatedObjectUndo(batchParent, "Batch Create LoMo3D Models");
            
            EditorUtility.DisplayDialog("Batch Conversion Complete", 
                $"Successfully converted {converted} out of {pngFiles.Length} files.", "OK");
        }
    }
}
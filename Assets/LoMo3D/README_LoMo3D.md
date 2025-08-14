# LoMo3D Unity Implementation

This is a Unity port of the LoMo3D PNG to 3D model converter from Three.js.

## Features

- Convert PNG images to 3D voxel models
- Optimized mesh generation (hides internal faces)
- Vertex color support
- Adjustable extrusion depth
- Material properties (metallic, smoothness)
- Batch conversion support
- Editor integration with drag & drop

## Setup

1. Copy all files to your Unity project:
   - `LoMo3DConverter.cs` - Main converter script
   - `Editor/LoMo3DConverterEditor.cs` - Editor interface
   - `Shaders/LoMo3DVertexColor.shader` - Vertex color shader
   - `LoMo3DExample.cs` - Example usage script

2. Create an empty GameObject and add the `LoMo3DConverter` component

## Usage

### Method 1: Using the Editor Interface

1. Select the GameObject with `LoMo3DConverter` component
2. In the Inspector:
   - Click "Select PNG File" to browse for a PNG
   - Or drag & drop a Texture2D asset into the drop area
3. Adjust settings:
   - Extrusion Depth: Z-axis depth of the 3D model
   - Pixel Size: Size of each voxel
   - Metallic/Smoothness: Material properties
4. Click "Convert to 3D" to generate the model

### Method 2: Via Script

```csharp
// Get reference to converter
LoMo3DConverter converter = GetComponent<LoMo3DConverter>();

// Load PNG from file
Texture2D texture = converter.LoadPNG("path/to/logo.png");

// Or use existing texture asset
Texture2D texture = myTextureAsset;

// Convert to 3D
GameObject model3D = converter.ConvertPNGTo3D(texture);
```

### Method 3: Batch Conversion

1. Click "Batch Convert Multiple PNGs" in the Inspector
2. Select a folder containing PNG files
3. All PNGs will be converted and arranged in the scene

## Algorithm

The conversion process:
1. Reads PNG pixel data
2. For each non-transparent pixel (alpha > 0.5):
   - Creates a voxel at that position
   - Checks neighboring pixels
   - Only creates faces that are exposed (optimization)
3. Merges all voxels into a single mesh
4. Applies vertex colors from original pixels
5. Centers and scales the model

## Tips

- Use PNG images with transparent backgrounds for best results
- Keep image resolution reasonable (< 512x512) for performance
- The vertex color shader provides better visual results
- Adjust metallic/smoothness for different material looks
- Higher extrusion depth creates thicker 3D models

## Differences from Three.js Version

- Uses Unity's mesh system instead of Three.js geometries
- Material system adapted for Unity's Standard/custom shaders  
- No animation presets (can be added separately)
- Integrated with Unity Editor for easier workflow
- Supports batch conversion
- Can export meshes as Unity assets

## Performance

- Optimized face culling reduces triangle count
- Single mesh for entire model (better than individual cubes)
- Supports 32-bit indices for large meshes (> 65k vertices)
- Vertex colors avoid need for texture atlas

## Troubleshooting

- If colors don't appear: Ensure vertex color shader is used
- For large images: Consider reducing resolution first
- Missing shader: Import shader file to project
- Out of memory: Process smaller batches
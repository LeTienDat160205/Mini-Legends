#if UNITY_EDITOR
using UnityEditor;

/// <summary>Ensures the two included icon PNGs are imported as Sprites.</summary>
public class FrozenARAMIconImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.EndsWith("/ARAMIconNormal.png") && !assetPath.EndsWith("/ARAMIconHover.png")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
    }
}
#endif

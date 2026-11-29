#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Auto-import only the four new transparent mode emblems as UI sprites.
internal sealed class FrozenModeIconImport : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/MiniLegendsFrozenMenu/Resources/FrozenMode")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
    }
}
#endif

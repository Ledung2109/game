using UnityEditor;
using UnityEngine;

public class StoryAssetImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/Story/")) return;
        Configure((TextureImporter)assetImporter);
    }
    private static void Configure(TextureImporter importer)
    {
        importer.textureType = TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;
    }
    [InitializeOnLoadMethod]
    private static void RepairExistingImports()
    {
        EditorApplication.delayCall += () =>
        {
            for (int i = 1; i <= 4; i++)
            {
                TextureImporter importer = AssetImporter.GetAtPath("Assets/Resources/Story/Scene" + i + ".png") as TextureImporter;
                if (importer == null || (importer.npotScale == TextureImporterNPOTScale.None && importer.filterMode == FilterMode.Point && !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed)) continue;
                Configure(importer); importer.SaveAndReimport();
            }
        };
    }
}

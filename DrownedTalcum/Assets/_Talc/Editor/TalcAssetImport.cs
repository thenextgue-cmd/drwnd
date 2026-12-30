using UnityEditor;

namespace DrownedTalcum.EditorTools
{
    /// <summary>Настройки импорта наших текстур. Чужие папки не трогает.</summary>
    public class TalcAssetImport : AssetPostprocessor
    {
        private const string Folder = "Assets/_Talc/Textures/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = 1024;
            importer.anisoLevel = 8;
            if (assetPath.EndsWith("_N.png")) importer.textureType = TextureImporterType.NormalMap;
            bool cutout = assetPath.EndsWith("Flash.png") || assetPath.EndsWith("BulletHole.png");
            importer.alphaIsTransparency = cutout;
            if (cutout) importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        }
    }
}

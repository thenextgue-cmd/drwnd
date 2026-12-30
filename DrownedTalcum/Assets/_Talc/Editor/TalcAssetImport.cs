using UnityEditor;
using UnityEngine;

namespace DrownedTalcum.EditorTools
{
    /// <summary>
    /// Настройки импорта наших текстур и моделей. Чужие папки не трогает.
    /// Всё нужное задано явно: meta-файлы из репозитория содержат только guid, и Unity подставляет к ним
    /// настройки старого формата (текстура становится кубмапой, материалы FBX уходят в отдельную папку).
    /// </summary>
    public class TalcAssetImport : AssetPostprocessor
    {
        private const string Home = "Assets/_Talc/";
        private const string Textures = Home + "Textures/";

        /// <summary>Новое число заставляет Unity переимпортировать текстуры и модели.</summary>
        public override uint GetVersion() => 2;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Textures)) return;
            var importer = (TextureImporter)assetImporter;
            bool normal = assetPath.EndsWith("_N.png");
            bool cutout = assetPath.EndsWith("Flash.png") || assetPath.EndsWith("BulletHole.png");
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.sRGBTexture = !normal;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.anisoLevel = 8;
            importer.alphaIsTransparency = cutout;
            importer.wrapMode = cutout ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        }

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Home)) return;
            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.addCollider = false;
        }
    }
}

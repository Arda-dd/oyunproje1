using Game.Gameplay;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Setup
{
    /// <summary>Imports Assets/Art/Items as sprites and fills the ItemSprites library asset.</summary>
    internal static class ItemArt
    {
        public const string Folder = "Assets/Art/Items";
        public const string LibraryPath = Folder + "/ItemSprites.asset";
        private const float PixelsPerUnit = 220f;

        private static readonly (ItemType item, string file)[] Files =
        {
            (ItemType.Tomato, "tomato"),
            (ItemType.ChoppedTomato, "chopped_tomato"),
            (ItemType.Salad, "salad"),
            (ItemType.Potato, "potato"),
            (ItemType.CookingSoup, "cooking_soup"),
            (ItemType.Soup, "soup"),
            (ItemType.BurntSoup, "burnt_soup")
        };

        public static ItemSpriteLibrary EnsureLibrary()
        {
            EditorSetupUtil.EnsureFolder(Folder);
            var library = AssetDatabase.LoadAssetAtPath<ItemSpriteLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<ItemSpriteLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            foreach ((ItemType item, string file) in Files)
            {
                string path = $"{Folder}/{file}.png";
                Sprite sprite = LoadAsSprite(path);
                if (sprite == null) Debug.LogWarning($"[Setup] Item sprite not found: {path}. Using placeholder.");
                library.Set(item, sprite);
            }

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            return library;
        }

        internal static Sprite LoadAsSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;
            if (importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single ||
                !Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = PixelsPerUnit;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Setup
{
    internal sealed class PlaceholderSprites
    {
        public Sprite Square;
        public Sprite Circle;
    }

    /// <summary>Generates white square/circle PNGs (tinted per object) as placeholder art.</summary>
    internal static class PlaceholderArt
    {
        public const string Folder = "Assets/Art/Placeholders";
        private const int Size = 64;

        public static PlaceholderSprites EnsureSprites()
        {
            EditorSetupUtil.EnsureFolder(Folder);
            return new PlaceholderSprites
            {
                Square = EnsureSprite("Square", circle: false),
                Circle = EnsureSprite("Circle", circle: true)
            };
        }

        private static Sprite EnsureSprite(string name, bool circle)
        {
            string path = $"{Folder}/{name}.png";
            if (!File.Exists(path))
            {
                var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
                float radius = Size * 0.5f;
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float alpha = 1f;
                    if (circle)
                    {
                        float dx = x + 0.5f - radius, dy = y + 0.5f - radius;
                        alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy));
                    }
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || !Mathf.Approximately(importer.spritePixelsPerUnit, Size))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = Size; // 1 sprite = 1 world unit
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}

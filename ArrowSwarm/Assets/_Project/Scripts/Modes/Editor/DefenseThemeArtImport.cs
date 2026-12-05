namespace ArrowSwarm.Modes.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Newtonsoft.Json.Linq;
    using UnityEditor;
    using UnityEditor.U2D.Sprites;
    using UnityEngine;

    /// <summary>Imports the layered artwork exported from the reviewed Defense gallery.</summary>
    public static class DefenseThemeArtImport
    {
        private const string SourceManifest = "Docs/DEFENSE_THEME_SOURCES.json";
        private const string SpriteRoot = "Assets/_Project/Art/Sprites/DefenseThemes";

        /// <summary>Imports all gallery sources with stable sprite identities and Android compression.</summary>
        [MenuItem("Arrow Swarm/Defense/Import gallery theme art")]
        public static void ImportAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before importing Defense theme art.");

            var entries = ReadManifest();
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            foreach (var entry in entries)
            {
                string folder = $"{SpriteRoot}/{(string)entry["id"]}";
                Configure($"{folder}/terrain.png", false);
                ImportActors($"{folder}/actors.png", entry, factories);
            }
            Debug.Log($"[ArrowSwarm] Imported terrain and actor art for {entries.Count} Defense themes.");
        }

        internal static JArray ReadManifest()
        {
            var manifest = JObject.Parse(File.ReadAllText(SourceManifest));
            var entries = (JArray)manifest["themes"];
            if (entries == null || entries.Count == 0)
                throw new InvalidDataException("The Defense theme source manifest is empty.");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                string id = (string)entry["id"];
                if (string.IsNullOrWhiteSpace(id) || id.Any(character => character < 'a' || character > 'z') || !ids.Add(id))
                    throw new InvalidDataException($"Invalid or duplicate Defense theme ID '{id}'.");
                foreach (string name in new[] { "terrain.png", "actors.png" })
                {
                    string path = $"{SpriteRoot}/{id}/{name}";
                    if (!File.Exists(path)) throw new FileNotFoundException("Defense theme artwork is missing.", path);
                }
            }
            return entries;
        }

        private static TextureImporter Configure(string path, bool atlas)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                throw new InvalidDataException($"Unity has not imported '{path}'. Refresh Assets first.");

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = atlas ? SpriteImportMode.Multiple : SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.alphaSource = atlas ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = atlas;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = atlas ? 512 : 2048;
            if (!atlas)
            {
                var defaultPlatform = importer.GetDefaultPlatformTextureSettings();
                defaultPlatform.maxTextureSize = importer.maxTextureSize;
                importer.SetPlatformTextureSettings(defaultPlatform);
            }
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = importer.maxTextureSize,
                format = atlas ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_8x8,
                compressionQuality = 70
            });
            if (!atlas) importer.SaveAndReimport();
            return importer;
        }

        private static void ImportActors(string path, JToken entry, SpriteDataProviderFactories factories)
        {
            var importer = Configure(path, true);
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var previous = provider.GetSpriteRects().ToDictionary(item => item.name);
            var walk = (JArray)entry["walk"];
            if (walk == null || walk.Count == 0) throw new InvalidDataException($"No locomotion frames for '{path}'.");

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            var sprites = new List<SpriteRect>(walk.Count + 2)
            {
                Slice("portal", entry["portal"], previous, width, height),
                Slice("idle", entry["idle"], previous, width, height)
            };
            for (int i = 0; i < walk.Count; i++)
                sprites.Add(Slice($"walk_{i:D2}", walk[i], previous, width, height));
            provider.SetSpriteRects(sprites.ToArray());
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
                sprites.Select(sprite => new SpriteNameFileIdPair(sprite.name, sprite.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();

            var actual = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Select(sprite => sprite.name);
            if (!new HashSet<string>(actual, StringComparer.Ordinal).SetEquals(sprites.Select(sprite => sprite.name)))
                throw new InvalidDataException($"Sprite import did not produce the expected slices for '{path}'.");
        }

        private static SpriteRect Slice(string name, JToken source, Dictionary<string, SpriteRect> previous, int width, int height)
        {
            var rect = new Rect((float)source["x"], (float)source["y"], (float)source["width"], (float)source["height"]);
            if (rect.xMin < 0f || rect.yMin < 0f || rect.xMax > width || rect.yMax > height || rect.width <= 0f || rect.height <= 0f)
                throw new InvalidDataException($"Defense theme slice '{name}' is outside the source texture.");

            return new SpriteRect
            {
                name = name,
                rect = rect,
                pivot = new Vector2(.5f, .5f),
                alignment = SpriteAlignment.Center,
                spriteID = previous.TryGetValue(name, out var existing) ? existing.spriteID : GUID.Generate()
            };
        }
    }
}

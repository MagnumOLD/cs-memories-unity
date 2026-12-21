#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using CounterStrikeMemories.Presentation;
using UnityEditor;
using UnityEngine;

namespace CounterStrikeMemories.Editor
{
    public static class CSMClassicHudSpriteImporter
    {
        private const string SourceRoot = "Assets/_Project/Art/HUD/Source";
        private const string AtlasRoot = SourceRoot + "/Atlases";
        private const string HudConfig = SourceRoot + "/Config/text/01_hud.txt";
        private const string GeneratedRoot = "Assets/_Project/Art/HUD/Generated";
        private const string SpriteRoot = GeneratedRoot + "/Sprites/640";
        private const string LibraryPath = "Assets/_Project/Resources/ClassicHUD/CSMClassicHudSpriteLibrary.asset";

        private sealed class Definition
        {
            public string Id;
            public string Atlas;
            public int X;
            public int Y;
            public int Width;
            public int Height;
        }

        [MenuItem("Counter-Strike Memories/Import Classic HUD Sprites")]
        public static void Import()
        {
            if (!File.Exists(HudConfig))
            {
                Debug.LogError("Classic HUD source config is missing: " + HudConfig);
                return;
            }

            string[] lines = File.ReadAllLines(HudConfig);
            var definitions = new List<Definition>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var missingAtlases = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal))
                    continue;

                string[] parts = Regex.Split(line, @"\s+");
                if (parts.Length < 7 || parts[0] == "400")
                    continue;

                if (!int.TryParse(parts[1], out int resolution) || resolution != 640)
                    continue;

                if (!int.TryParse(parts[3], out int x) ||
                    !int.TryParse(parts[4], out int y) ||
                    !int.TryParse(parts[5], out int width) ||
                    !int.TryParse(parts[6], out int height))
                    continue;

                string id = parts[0];
                if (!seen.Add(id))
                    continue;

                definitions.Add(new Definition
                {
                    Id = id,
                    Atlas = parts[2],
                    X = x,
                    Y = y,
                    Width = width,
                    Height = height
                });
            }

            if (definitions.Count == 0)
            {
                Debug.LogError("No 640-scale HUD sprite definitions were found in " + HudConfig);
                return;
            }

            if (AssetDatabase.IsValidFolder(GeneratedRoot))
                AssetDatabase.DeleteAsset(GeneratedRoot);
            if (File.Exists(LibraryPath))
                AssetDatabase.DeleteAsset(LibraryPath);

            EnsureFolder("Assets/_Project/Art/HUD", "Generated");
            EnsureFolder(GeneratedRoot, "Sprites");
            EnsureFolder(GeneratedRoot + "/Sprites", "640");
            EnsureFolder("Assets/_Project", "Resources");
            EnsureFolder("Assets/_Project/Resources", "ClassicHUD");

            var entries = new List<CSMClassicHudSpriteLibrary.Entry>();
            var textureCache = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
            var spriteNames = new HashSet<string>(StringComparer.Ordinal);

            foreach (Definition definition in definitions)
            {
                string atlasPath = ResolveAtlasPath(definition.Atlas);
                if (atlasPath == null)
                {
                    missingAtlases.Add(definition.Atlas);
                    continue;
                }

                Texture2D texture = LoadReadableAtlas(atlasPath, textureCache);
                if (texture == null)
                    continue;

                if (definition.X < 0 || definition.Y < 0 ||
                    definition.Width <= 0 || definition.Height <= 0 ||
                    definition.X + definition.Width > texture.width ||
                    definition.Y + definition.Height > texture.height)
                {
                    Debug.LogWarning("Skipping out-of-bounds HUD sprite '" + definition.Id +
                                     "' in " + atlasPath + ".", texture);
                    continue;
                }

                // GoldSrc hud.txt coordinates are top-left based; Unity Sprite rects are bottom-left based.
                var rect = new Rect(
                    definition.X,
                    texture.height - definition.Y - definition.Height,
                    definition.Width,
                    definition.Height);

                Sprite sprite = Sprite.Create(
                    texture,
                    rect,
                    new Vector2(0.5f, 0.5f),
                    1f,
                    0,
                    SpriteMeshType.FullRect);

                sprite.name = definition.Id;
                string assetPath = SpriteRoot + "/" + definition.Id + ".asset";
                AssetDatabase.CreateAsset(sprite, assetPath);
                spriteNames.Add(definition.Id);
                entries.Add(new CSMClassicHudSpriteLibrary.Entry
                {
                    id = definition.Id,
                    sprite = sprite
                });
            }

            if (entries.Count == 0)
            {
                Debug.LogError("No HUD sprites could be imported. Check atlas paths and HUD definitions.");
                return;
            }

            var library = ScriptableObject.CreateInstance<CSMClassicHudSpriteLibrary>();
            library.ReplaceEntries(entries.ToArray());
            AssetDatabase.CreateAsset(library, LibraryPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            foreach (string missing in missingAtlases)
                Debug.LogWarning("HUD atlas was not included in the selected source set: " + missing);

            Debug.Log("Classic CS 1.6 HUD import complete: " + entries.Count +
                      " sprite definitions imported from 640-scale hud.txt. " +
                      missingAtlases.Count + " atlas references unresolved.");
        }

        private static Texture2D LoadReadableAtlas(
            string path,
            IDictionary<string, Texture2D> cache)
        {
            if (cache.TryGetValue(path, out Texture2D cached))
                return cached;

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning("HUD atlas is not a TextureImporter asset: " + path);
                return null;
            }

            bool changed = false;
            if (!importer.isReadable) { importer.isReadable = true; changed = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }
            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                changed = true;
            }
            if (importer.textureType != TextureImporterType.Default)
            {
                importer.textureType = TextureImporterType.Default;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                Debug.LogWarning("Could not load HUD atlas texture: " + path);
                return null;
            }

            cache.Add(path, texture);
            return texture;
        }

        private static string ResolveAtlasPath(string atlas)
        {
            string file = atlas + ".png";
            if (atlas == "radar640")
                file = "UNUSED-radar640.png";
            else if (atlas == "radaropaque640")
                file = "UNUSED-radaropaque640.png";

            string[] candidates =
            {
                AtlasRoot + "/Main Files/sprites/" + file,
                AtlasRoot + "/famaswithgrip11/sprites/" + file,
                AtlasRoot + "/singleelite/sprites/" + file,
                AtlasRoot + "/g3sg1_fix_icon/sprites/" + file,
                AtlasRoot + "/ultimate_hud_fix_v3/" + file,
                AtlasRoot + "/ultimate_hud_fix_v3/CSS Headshot Icon (with Knife Icon Fix)/" + file
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i]))
                    return candidates[i];
            }

            return null;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
#endif

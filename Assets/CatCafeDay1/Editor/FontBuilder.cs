using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace CatCafe.Day1.EditorTools
{
    /// <summary>
    /// Bakes the characters the game uses from a macOS system font into a static TMP atlas. The font file itself is never copied in.
    /// Placeholder: swap for an openly licensed font (for example Noto Sans SC) before shipping a build.
    /// </summary>
    public static class FontBuilder
    {
        public const string FontPath = "Assets/CatCafeDay1/Fonts/CafeChinese SDF.asset";
        static readonly string[] Candidates =
        {
            "/System/Library/Fonts/PingFang.ttc",
            "/System/Library/Fonts/Hiragino Sans GB.ttc",
            "/System/Library/Fonts/STHeiti Medium.ttc",
            "/System/Library/Fonts/Supplemental/Arial Unicode.ttf",
        };

        [MenuItem("Cat Cafe/Day 1/Rebuild Chinese Font", priority = 221)]
        public static TMP_FontAsset Build()
        {
            string characters = CollectCharacters();
            foreach (string path in Candidates.Where(File.Exists))
            {
                var font = TMP_FontAsset.CreateFontAsset(path, 0, 44, 5, GlyphRenderMode.SDFAA, 1024, 1024);
                if (font == null) continue;
                if (!font.TryAddCharacters(characters, out string missing))
                    Debug.LogWarning($"[CatCafe] {Path.GetFileName(path)} is missing: {missing}");
                return Save(font, path, characters.Length);
            }
            Debug.LogError("[CatCafe] No Chinese system font could be loaded.");
            return null;
        }

        static TMP_FontAsset Save(TMP_FontAsset font, string source, int count)
        {
            font.name = "CafeChinese SDF";
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            var so = new SerializedObject(font);
            var pathProperty = so.FindProperty("m_SourceFontFilePath");
            if (pathProperty != null) pathProperty.stringValue = "";
            so.ApplyModifiedPropertiesWithoutUndo();

            // Keep the GUID so scenes and prefabs stay linked after a rebuild.
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (existing != null)
            {
                foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(FontPath))
                    if (sub != existing) Object.DestroyImmediate(sub, true);
                EditorUtility.CopySerialized(font, existing);
                font = existing;
            }
            else AssetDatabase.CreateAsset(font, FontPath);

            for (int i = 0; i < font.atlasTextures.Length; i++)
            {
                if (font.atlasTextures[i] == null) continue;
                font.atlasTextures[i].name = $"CafeChinese Atlas {i}";
                AssetDatabase.AddObjectToAsset(font.atlasTextures[i], font);
            }
            font.material.name = "CafeChinese Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(FontPath);
            Debug.Log($"[CatCafe] Font: {count} characters from {Path.GetFileName(source)}, {font.atlasTextures.Length} atlas page(s).");
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        }

        static string CollectCharacters()
        {
            var set = new HashSet<char>();
            for (char c = ' '; c <= '~'; c++) set.Add(c);
            foreach (char c in "　，。！？：；、（）“”…—·×★☆%¥") set.Add(c);
            foreach (string file in Directory.GetFiles("Assets/CatCafeDay1", "*.cs", SearchOption.AllDirectories)
                         .Append("Assets/CatCafeDay1/Fonts/ExtraCharacters.txt").Where(File.Exists))
                foreach (char c in File.ReadAllText(file))
                    if (c > '~' && !char.IsControl(c) && !char.IsSurrogate(c) && c != '﻿') set.Add(c);
            return new string(set.OrderBy(c => c).ToArray());
        }
    }
}

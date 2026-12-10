using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class PixelArtImportSettings : AssetPostprocessor
{
    public const int TargetMaxTextureSize = 4096;

    // Game asset folders covered automatically on import and by the menu command.
    public static readonly string[] IncludedFolders =
    {
        "Assets/Animation",
        "Assets/Sprites",
        "Assets/Art",
        "Assets/UI",
        "Assets/Textures",
        "Assets/Resources",
        "Assets/Prefabs",
        "Assets/Materials",
        "Assets/Data",
        "Assets/Scenes",
    };

    // System, third-party, and non-pixel-art paths to exclude.
    public static readonly string[] ExcludedPathPrefixes =
    {
        "Packages/",
        "Assets/TextMesh Pro/",
        "Assets/Plugins/",
        "Assets/Editor Default Resources/",
        "Assets/Welcome/",
    };

    static readonly string[] PlatformNames =
    {
        "Standalone",
        "WebGL",
        "Android",
        "iPhone",
    };

    void OnPreprocessTexture()
    {
        if (!ShouldProcess(assetPath, out _))
            return;

        if (assetImporter is TextureImporter importer)
            ApplyRequiredSettings(importer);
    }

    [MenuItem("Tools/Pixel Art/Apply Import Settings To All Textures")]
    public static void ApplyToAllTextures()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" });
        int changed = 0;
        int unchanged = 0;
        var skipped = new List<string>();

        try
        {
            AssetDatabase.StartAssetEditing();
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                {
                    skipped.Add($"{path} (not a PNG)");
                    continue;
                }

                if (!ShouldProcess(path, out string reason))
                {
                    skipped.Add($"{path} ({reason})");
                    continue;
                }

                if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                {
                    skipped.Add($"{path} (no TextureImporter)");
                    continue;
                }

                if (ApplyRequiredSettings(importer))
                {
                    importer.SaveAndReimport();
                    changed++;
                }
                else
                {
                    unchanged++;
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[PixelArtImportSettings] Done. Changed: {changed}, Already valid: {unchanged}, Skipped: {skipped.Count}" +
                  (skipped.Count > 0 ? "\nSkipped:\n - " + string.Join("\n - ", skipped) : ""));
    }

    public static bool ShouldProcess(string assetPath, out string skipReason)
    {
        if (string.IsNullOrEmpty(assetPath))
        {
            skipReason = "empty path";
            return false;
        }

        string normalized = assetPath.Replace('\\', '/');
        if (!normalized.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        {
            skipReason = "not a PNG";
            return false;
        }

        foreach (string prefix in ExcludedPathPrefixes)
        {
            if (normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                skipReason = $"excluded folder ({prefix.TrimEnd('/')})";
                return false;
            }
        }

        string fileName = Path.GetFileNameWithoutExtension(normalized);
        if (fileName.IndexOf("Atlas", StringComparison.OrdinalIgnoreCase) >= 0 ||
            fileName.IndexOf("SDF", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            skipReason = "font atlas";
            return false;
        }

        foreach (string folder in IncludedFolders)
        {
            string folderPrefix = folder.EndsWith("/") ? folder : folder + "/";
            if (normalized.StartsWith(folderPrefix, StringComparison.OrdinalIgnoreCase))
            {
                skipReason = null;
                return true;
            }
        }

        skipReason = "outside IncludedFolders";
        return false;
    }

    static bool ApplyRequiredSettings(TextureImporter importer)
    {
        bool dirty = false;

        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            dirty = true;
        }

        if (importer.filterMode != FilterMode.Point)
        {
            importer.filterMode = FilterMode.Point;
            dirty = true;
        }

        if (importer.textureCompression != TextureImporterCompression.Uncompressed)
        {
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            dirty = true;
        }

        if (importer.mipmapEnabled)
        {
            importer.mipmapEnabled = false;
            dirty = true;
        }

        if (importer.maxTextureSize < TargetMaxTextureSize)
        {
            importer.maxTextureSize = TargetMaxTextureSize;
            dirty = true;
        }

        foreach (string platform in PlatformNames)
        {
            TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings(platform);
            if (!settings.overridden)
                continue;

            bool platformDirty = false;
            if (settings.maxTextureSize < TargetMaxTextureSize)
            {
                settings.maxTextureSize = TargetMaxTextureSize;
                platformDirty = true;
            }

            if (settings.textureCompression != TextureImporterCompression.Uncompressed)
            {
                settings.textureCompression = TextureImporterCompression.Uncompressed;
                platformDirty = true;
            }

            if (platformDirty)
            {
                importer.SetPlatformTextureSettings(settings);
                dirty = true;
            }
        }

        return dirty;
    }
}

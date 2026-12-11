using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class StudioBuild
{
    private const string GeneratedFolder = "Assets/Generated";
    private const string ScenePath = GeneratedFolder + "/Studio.unity";

    [MenuItem("Studio/Build Web Player")]
    public static void BuildWebPlayer()
    {
        string repository = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
        string website = Path.Combine(repository, "studio");
        string project = Path.GetDirectoryName(Application.dataPath);
        string player = Path.Combine(project, "Temp", "StudioWeb", "player");
        CreateScene(repository);

        PlayerSettings.companyName = "Zhehao Dong";
        PlayerSettings.productName = "After Hours Studio";
        PlayerSettings.bundleVersion = "2.0";
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = player,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        });

        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException($"Studio Web build ended with {report.summary.result}.");

        WritePlayerConfig(website, Path.Combine(player, "Build"));
    }

    private static void CreateScene(string repository)
    {
        string source = Path.Combine(repository, "assets", "img", "background", "cyberpunk-studio-concept.jpg");
        string destination = GeneratedFolder + "/Backdrop.jpg";
        string generated = Path.Combine(Application.dataPath, "Generated");
        Directory.CreateDirectory(generated);
        File.Copy(source, Path.Combine(generated, "Backdrop.jpg"), true);
        AssetDatabase.Refresh();

        var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Studio Camera").AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 0.5f;
        camera.transform.position = new Vector3(0f, 0f, -10f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        var studioCamera = camera.gameObject.AddComponent<StudioCamera>();

        var backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
        backdrop.name = "Studio backdrop";
        backdrop.transform.localScale = new Vector3(StudioCamera.ImageAspect, 1f, 1f);
        UnityEngine.Object.DestroyImmediate(backdrop.GetComponent<Collider>());

        const string materialPath = GeneratedFolder + "/Backdrop.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Unlit/Texture"));
            AssetDatabase.CreateAsset(material, materialPath);
        }

        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(destination);
        backdrop.GetComponent<MeshRenderer>().sharedMaterial = material;
        EditorUtility.SetDirty(material);
        CreatePortfolio(studioCamera);
        AssetDatabase.SaveAssets();

        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new BuildFailedException("Could not save the Studio scene.");
    }

    private static void CreatePortfolio(StudioCamera camera)
    {
        const string sources = "Assets/Portfolio";
        const string settingsPath = GeneratedFolder + "/PortfolioPanel.asset";
        var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(settingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(settings, settingsPath);
        }

        settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(sources + "/StudioTheme.tss");
        EditorUtility.SetDirty(settings);
        var images = AssetDatabase.FindAssets("t:Texture2D", new[] { sources + "/Images" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(path =>
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.maxTextureSize != 512 || importer.mipmapEnabled)
                {
                    importer.maxTextureSize = 512;
                    importer.mipmapEnabled = false;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }).ToArray();

        var screen = new GameObject("Studio Portfolio");
        screen.AddComponent<UIDocument>().panelSettings = settings;
        screen.AddComponent<StudioPortfolio>().Configure(camera,
            AssetDatabase.LoadAssetAtPath<TextAsset>(sources + "/Portfolio.json"),
            AssetDatabase.LoadAssetAtPath<StyleSheet>(sources + "/Studio.uss"), images);
    }

    private static void WritePlayerConfig(string website, string build)
    {
        string webBuild = Path.Combine(website, "player", "Build");
        Directory.CreateDirectory(webBuild);

        string Locate(string suffix)
        {
            string file = Directory.EnumerateFiles(build).Single(path =>
                path.EndsWith(suffix, StringComparison.Ordinal) || path.EndsWith(suffix + ".unityweb", StringComparison.Ordinal));
            string name = Path.GetFileName(file);
            File.Copy(file, Path.Combine(webBuild, name), true);
            using var digest = SHA256.Create();
            using var stream = File.OpenRead(file);
            string revision = BitConverter.ToString(digest.ComputeHash(stream)).Replace("-", "").Substring(0, 12);
            return "studio/player/Build/" + Uri.EscapeDataString(name) + "?v=" + revision;
        }

        File.WriteAllLines(Path.Combine(website, "unity-build.js"), new[]
        {
            "// Generated by StudioBuild.BuildWebPlayer.",
            "window.unityStudioBuild = {",
            $"  loaderUrl: \"{Locate(".loader.js")}\",",
            "  config: {",
            $"    dataUrl: \"{Locate(".data")}\",",
            $"    frameworkUrl: \"{Locate(".framework.js")}\",",
            $"    codeUrl: \"{Locate(".wasm")}\",",
            "    streamingAssetsUrl: \"studio/player/StreamingAssets\",",
            "    companyName: \"Zhehao Dong\",",
            "    productName: \"After Hours Studio\",",
            $"    productVersion: \"{PlayerSettings.bundleVersion}\"",
            "  }",
            "};"
        });
    }
}

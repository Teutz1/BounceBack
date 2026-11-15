using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BounceRooms.Editor
{
    public static class BRSetup
    {
        const string Root = "Assets/BounceRooms";
        const string SceneFile = Root + "/Scenes/BounceRooms.unity";

        [MenuItem("Tools/BounceRooms/1. Create starter scene")]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Resources/BounceRooms/Materials");
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            Shader lit = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            Shader unlit = Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Color");
            Shader picture = Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Texture");
            if (lit == null || unlit == null || picture == null)
            {
                EditorUtility.DisplayDialog("BounceRooms", "Use a 3D Built-In or Universal 3D project. HDRP is not supported by this starter.", "OK");
                return;
            }
            SaveMaterial("BaseLit", lit);
            SaveMaterial("BaseUnlit", unlit);
            SaveMaterial("BasePicture", picture);
            ConfigureImports();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("BounceRooms - runtime scene generator").AddComponent<BRGame>();
            EditorSceneManager.SaveScene(scene, SceneFile);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SceneFile, true) };
            PlayerSettings.companyName = "Hackathon Team";
            PlayerSettings.productName = "Stai, stai!";
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("BounceRooms ready. Press Play. Geometry is created at runtime. Web: Tools > BounceRooms > 2. Build Web.");
            Selection.activeGameObject = GameObject.Find("BounceRooms - runtime scene generator");
        }

        static void SaveMaterial(string label, Shader shader)
        {
            string path = Root + "/Resources/BounceRooms/Materials/" + label + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) { existing.shader = shader; EditorUtility.SetDirty(existing); }
            else AssetDatabase.CreateAsset(new Material(shader), path);
        }

        static void ConfigureImports()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;
                importer.forceToMono = true;
                var settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.6f;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root }))
            {
                var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                if (importer == null) continue;
                importer.maxTextureSize = 512; importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }
        }

        [MenuItem("Tools/BounceRooms/2. Build Web")]
        public static void BuildWeb()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("BounceRooms", "Stop Play mode before building.", "OK"); return;
            }
            if (!File.Exists(SceneFile))
            {
                EditorUtility.DisplayDialog("BounceRooms", "Run step 1 first.", "OK"); return;
            }
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                EditorUtility.DisplayDialog("Web module missing", "Unity Hub > Installs > your Unity version > Add modules > WebGL Build Support. Install it, then reopen the project.", "OK"); return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string folder = EditorUtility.SaveFolderPanel("Choose an empty Web output folder", "", "BounceRooms_Web");
            if (string.IsNullOrEmpty(folder)) return;
            // Uncompressed is intentionally used for the first reliable upload.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { SceneFile }, target = BuildTarget.WebGL,
                locationPathName = folder, options = BuildOptions.None
            });
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("Web build ready: " + folder + ". ZIP THE CONTENTS, with index.html at ZIP root. Do not upload the source ZIP to itch.io.");
                EditorUtility.RevealInFinder(Path.Combine(folder, "index.html"));
            }
            else Debug.LogError("Build failed. Open Console and resolve the first red error before retrying.");
        }
    }
}

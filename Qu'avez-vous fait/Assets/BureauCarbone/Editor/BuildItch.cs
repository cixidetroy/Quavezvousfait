using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BureauCarbone.EditorTools
{
    // Menu « Bureau carbone > Construire pour itch.io » : une version web (WebGL) prête à envoyer sur itch.io.
    // Il faut le module « Web Build Support » (Unity Hub > Installs > Add modules).
    public static class BuildItch
    {
        const string OutDir = "Builds/WebGL";
        const string ZipPath = "Builds/bureau-carbone-web.zip";

        [MenuItem("Bureau carbone/Construire pour itch.io")]
        public static void Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                EditorUtility.DisplayDialog("Bureau carbone",
                    "Le module « Web Build Support » n'est pas installé.\n\nUnity Hub > Installs > roue dentée de cette version > Add modules > Web Build Support.", "OK");
                return;
            }

            // Réglages pour itch.io : fenêtre 1600 x 900 (la scène du jeu), compression lisible par tous les serveurs.
            PlayerSettings.productName = "Le bureau carbone";
            PlayerSettings.defaultWebScreenWidth = 1600;
            PlayerSettings.defaultWebScreenHeight = 900;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;

            if (Directory.Exists(OutDir)) Directory.Delete(OutDir, true);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = OutDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("[Bureau carbone] La construction a échoué : " + report.summary.result);
                return;
            }

            // itch.io attend un .zip avec index.html à la racine.
            if (File.Exists(ZipPath)) File.Delete(ZipPath);
            ZipFile.CreateFromDirectory(OutDir, ZipPath);
            var full = Path.GetFullPath(ZipPath);
            Debug.Log("[Bureau carbone] Version web prête : " + full);
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(full);
        }
    }
}

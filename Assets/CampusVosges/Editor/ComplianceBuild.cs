using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ComplianceBuild
{
    // Validate and compile the delivered scene without rebuilding its geometry.
    public static void VerifyAndBuild()
    {
        Validate();
        CampusSceneBuilder.BuildWindowsDemo();
    }

    public static void Build()
    {
        CampusSceneBuilder.Build();
        Validate();
        CleanUnusedGeneratedAssets();
        CampusSceneBuilder.BuildWindowsDemo();
    }

    [MenuItem("Campus Vosges/Vérifier la scène livrée")]
    public static void Validate()
    {
        string referenceScene = EditorBuildSettings.scenes[0].path;
        if (EditorSceneManager.GetActiveScene().path != referenceScene) EditorSceneManager.OpenScene(referenceScene);
        var scene = EditorSceneManager.GetActiveScene();
        int missing = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            foreach (var mesh in root.GetComponentsInChildren<MeshFilter>(true))
                if (mesh.sharedMesh == null) throw new InvalidOperationException("Maillage manquant : " + mesh.name);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                    if (material == null) throw new InvalidOperationException("Matériau manquant : " + renderer.name);
        }
        Require(missing == 0, "Aucun script manquant");
        Require(UnityEngine.Object.FindObjectsByType<LeftFlipperController>(FindObjectsSortMode.None).Length == 1, "Un batteur gauche");
        Require(UnityEngine.Object.FindObjectsByType<RightFlipperController>(FindObjectsSortMode.None).Length == 1, "Un batteur droit");
        Require(UnityEngine.Object.FindFirstObjectByType<ThemeLevelController>().Count == 4, "Quatre décors de niveau");
        Require(UnityEngine.Object.FindObjectsByType<BumperKick>(FindObjectsSortMode.None).Length == 3, "Trois bumpers");
        Require(UnityEngine.Object.FindObjectsByType<TargetScore>(FindObjectsSortMode.None).Length == 6, "Six cibles");
        Require(PlayerSettings.defaultScreenWidth == 1920 && PlayerSettings.defaultScreenHeight == 1080, "1920 x 1080");
        using (var controls = new PinballControls())
        {
            Require(controls.GamePlayPF.LeftFlipper.bindings.Count >= 4, "Mapping généré : HID, clavier et manette");
            Require(controls.GamePlayPF.LaunchBall.bindings.Count >= 4, "Start/Lanceur mappé");
        }
        Debug.Log("COMPLIANCE_SCENE_PASS");
    }
    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("NON CONFORME : " + message);
        Debug.Log("CONFORME : " + message);
    }

    static void CleanUnusedGeneratedAssets()
    {
        const string root = "Assets/CampusVosges/";
        string scene = EditorBuildSettings.scenes[0].path;
        var used = new HashSet<string>(AssetDatabase.GetDependencies(scene, true));
        // These are generated historical versions, backed up before the audit.
        // Keep the canonical scene and every asset transitively referenced by it.
        foreach (string path in AssetDatabase.GetAllAssetPaths())
        {
            bool generated = path.StartsWith(root + "Generated/") || path.StartsWith(root + "Scenes/") || path.StartsWith(root + "Prefabs/");
            if (generated && !AssetDatabase.IsValidFolder(path) && !used.Contains(path)) AssetDatabase.DeleteAsset(path);
        }
        string oldMotor = root + "Scripts/FlipperMotor.cs";
        if (!used.Contains(oldMotor)) AssetDatabase.DeleteAsset(oldMotor);
        AssetDatabase.SaveAssets();
    }
}

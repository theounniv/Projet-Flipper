using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Editor-only construction tool. The saved scene contains editable objects,
// and does not need this script in order to display in Play mode.
public static class CampusSceneBuilder
{
    const string Root = "Assets/CampusVosges";
    static Material snow, navy, ice, pine, amber, metal, bark, contour, realisticTree;
    static PhysicsMaterial bounce;
    static Transform scenery, playfield;
    static Mesh cone;

    [MenuItem("Campus Vosges/Reconstruire la scène de référence")]
    public static void CreateFromMenu()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
    }

    public static void Build()
    {
        Directory.CreateDirectory(Root + "/Generated");
        Directory.CreateDirectory(Root + "/Scenes");
        AssetDatabase.Refresh();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        snow = SnowTextureMat();
        navy = Mat("Nuit", "173246", .12f, .35f);
        ice = Mat("Glacier", "9DD9E8", .2f, .5f, .15f);
        pine = Mat("Sapin", "214E43", 0, .08f);
        amber = Mat("Ambre", "F2A34A", .25f, .5f, .08f);
        metal = Mat("Bille acier", "DAE8EF", .72f, .88f);
        bark = Mat("Bois", "57493D", 0, .05f);
        contour = Mat("Courbes du plateau", "294B5B", 0, .2f);
        realisticTree = TreeTextureMat();
        bounce = PhysicsMat();
        cone = MakeCone();
        scenery = Group("01 - Décor hivernal");
        playfield = Group("02 - Plateau et repères visuels");
        var architecture = Group("03 - IUT et neige sur les toits");

        Box("Socle du diorama", scenery, new Vector3(0, -.6f, 3), new Vector3(16, .65f, 32), navy);
        Box("Sol enneigé", scenery, new Vector3(0, -.24f, 3), new Vector3(15.8f, .2f, 31.8f), snow);
        Box("Plateau", playfield, new Vector3(0, 0, -.4f), new Vector3(10, .3f, 17.8f), navy);
        // An open drain and a separate launcher channel keep the concept legible.
        Line("Rail gauche", playfield, new[] { V(-5, -9), V(-5, 7), V(-4.8f, 7.6f), V(-4.3f, 8), V(4.2f, 8), V(4.8f, 7.6f), V(5, 7), V(5, -9) }, ice, .16f, .4f);
        Line("Couloir de lancement", playfield, new[] { V(4.25f, -9), V(4.25f, 6.8f), V(4.05f, 7.3f), V(3.6f, 7.65f) }, ice, .12f, .35f);
        Line("Retour gauche", playfield, new[] { V(-4.7f, -3.6f), V(-4.4f, -5.7f), V(-3.4f, -7), V(-1.2f, -8.65f) }, ice, .12f, .32f);
        Line("Retour droit", playfield, new[] { V(3.9f, -3.6f), V(3.6f, -5.7f), V(2.8f, -7), V(.65f, -8.65f) }, ice, .12f, .32f);
        Box("Sortie de bille — repère", playfield, new Vector3(-.25f, .17f, -8.55f), new Vector3(1.35f, .04f, 1.05f), bark);
        for (int i = 0; i < 9; i++)
        {
            var pts = new Vector3[70];
            for (int j = 0; j < pts.Length; j++)
            {
                float z = -7.8f + j * 15.2f / (pts.Length - 1);
                pts[j] = new Vector3(-4.1f + i * .92f + .3f * Mathf.Sin(z * .6f + i * .7f), .18f, z);
            }
            Line("Courbe topographique " + (i + 1), playfield, pts, contour, .018f, 0);
        }
        Bumper(-.35f, 4.75f); Bumper(-2.05f, 2.9f); Bumper(1.4f, 2.9f);
        Flipper("Batteur gauche");
        Flipper("Batteur droit");
        for (int s = -1; s <= 1; s += 2)
        {
            var p = new Vector3(s * 3.1f - .25f, .36f, -4.8f);
            var sling = Box("Déflecteur — visuel", playfield, p, new Vector3(.55f, .35f, 1.5f), amber);
            sling.transform.rotation = Quaternion.Euler(0, s * 24, 0);
            AddObstacleCollider(sling);
            for (int i = 0; i < 3; i++)
            {
                var target = Box("Cible — visuel", playfield, new Vector3(s * 3.1f - .25f, .48f, 4.8f + i * .7f), new Vector3(.2f, .58f, .35f), amber);
                AddObstacleCollider(target); target.AddComponent<TargetScore>();
            }
        }
        var ball = Ball("Bille", playfield, new Vector3(4.52f, .52f, -7.7f), Vector3.one * .58f, metal);
        var ballCollider = ball.AddComponent<SphereCollider>(); ballCollider.sharedMaterial = bounce;
        ball.AddComponent<Rigidbody>(); ball.AddComponent<AutoBallController>();
        Box("Lanceur — repère statique", playfield, new Vector3(4.6f, .35f, -8), new Vector3(.42f, .32f, 1.15f), amber);
        BuildPhysics();

        var random = new System.Random(41);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 1; i < 14; i++)
            {
                float z = -10 + i * 2.0f;
                float x = side * (5.65f + (float)random.NextDouble() * 1.3f);
                float r = .7f + (float)random.NextDouble() * .8f;
                Ball("Congère", scenery, new Vector3(x, -.05f, z), new Vector3(r * 2, .65f, r * 2.4f), snow);
                if (i % 3 != 1) Tree(x, z, .7f + (float)random.NextDouble() * .65f);
            }
        }
        for (int i = 0; i < 8; i++)
        {
            float x = -7 + i * 2;
            Ball("Relief vosgien", scenery, new Vector3(x, .05f, 17.5f), new Vector3(4, 1.7f + (i % 3) * .4f, 3), snow);
            Tree(x, 17.7f, .8f + (i % 2) * .3f);
        }
        AddCampus(architecture);
        var levels = Group("08 — Niveaux de décor");
        var levelOne = new GameObject("Niveau 1 — Campus des Vosges").transform; levelOne.SetParent(levels, false);
        scenery.SetParent(levelOne, false); architecture.SetParent(levelOne, false);
        CreateThemeLevels(levels, levelOne, architecture);
        var backdropAnimator = levels.gameObject.AddComponent<BackdropImpactAnimator>(); backdropAnimator.Configure(levels);
        SetupLighting();
        var camera = SetupCamera();
        AddHud(camera);
        PlayerSettings.companyName = "Projet étudiant";
        PlayerSettings.productName = "Campus des Vosges en hiver";
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = false;
        PlayerSettings.runInBackground = true;
        Time.fixedDeltaTime = 1f / 120f;
        Physics.defaultSolverIterations = 12;
        Physics.defaultSolverVelocityIterations = 6;
        QualitySettings.antiAliasing = 4;
        QualitySettings.shadowDistance = 90;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.High;
        AssetDatabase.SaveAssets();
        string scenePath = Root + "/Scenes/CampusVosges.unity";
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), scenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        if (SceneView.lastActiveSceneView != null)
            SceneView.lastActiveSceneView.LookAt(new Vector3(0, 0, 3), camera.transform.rotation, 25);
        Debug.Log("CAMPUS_SCENE_READY: " + scenePath);
    }

    [MenuItem("Campus Vosges/Supprimer définitivement la bannière inférieure")]
    public static void RemoveBottomBranding()
    {
        string scenePath = EditorBuildSettings.scenes[0].path;
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        GameObject banner = GameObject.Find("04 — Bandeau partenaires et équipe");
        if (banner != null)
        {
            Object.DestroyImmediate(banner);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), scenePath);
            Debug.Log("CAMPUS_BOTTOM_BRANDING_REMOVED: 1 banner group");
            return;
        }

        // Compatibility fallback for an older hierarchy where the group did
        // not exist yet. It preserves every part of the playfield.
        string[] obsoleteNames =
        {
            "Logo officiel IUT Saint-Dié",
            "Logo officiel Saint-Dié-des-Vosges",
            "Marquage GUESMI Delya - DURNEY Julien\nBOREL Théo - KABA Abdoulaye"
        };
        int removed = 0;
        foreach (string obsoleteName in obsoleteNames)
        {
            GameObject obsoleteObject = GameObject.Find(obsoleteName);
            if (obsoleteObject == null) continue;
            Object.DestroyImmediate(obsoleteObject);
            removed++;
        }
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), scenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("BOTTOM_BRANDING_REMOVED: " + removed);
    }

    public static void BuildWindowsDemo()
    {
        string scenePath = EditorBuildSettings.scenes[0].path;
        string output = Path.GetFullPath("../output/build/CampusVosges/CampusVosges.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { scenePath },
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Échec de compilation du jeu : " + report.summary.result);
        Debug.Log("CAMPUS_PLAYER_READY: " + output);
    }

    static Vector3 V(float x, float z) => new Vector3(x, 0, z);
    static Transform Group(string name) => new GameObject(name).transform;
    static Material Mat(string name, string hex, float metallic, float gloss, float emission = 0)
    {
        string path = Root + "/Generated/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        mat = new Material(Shader.Find("Standard")) { name = name };
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        mat.color = c; mat.SetFloat("_Metallic", metallic); mat.SetFloat("_Glossiness", gloss);
        if (emission > 0) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", c * emission); }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
    static PhysicsMaterial PhysicsMat()
    {
        string path = Root + "/Generated/Rebond.physicMaterial";
        var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
        if (material != null) return material;
        material = new PhysicsMaterial("Rebond")
        {
            bounciness = .82f,
            dynamicFriction = .08f,
            staticFriction = .08f,
            bounceCombine = PhysicsMaterialCombine.Maximum,
            frictionCombine = PhysicsMaterialCombine.Minimum
        };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
    static Material TreeTextureMat()
    {
        const string texturePath = "Assets/Resources/SapinEnneigeRealiste.png";
        const string materialPath = Root + "/Generated/Sapin enneigé réaliste.mat";
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (texture == null) throw new InvalidOperationException("Texture de sapin enneigé introuvable : " + texturePath);
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            var shader = Shader.Find("Unlit/Transparent");
            if (shader == null) throw new InvalidOperationException("Shader Unlit/Transparent introuvable.");
            material = new Material(shader) { name = "Sapin enneigé réaliste", renderQueue = 3000 };
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.mainTexture = texture;
        material.color = Color.white;
        if (material.HasProperty("_Cull")) material.SetInt("_Cull", 0);
        EditorUtility.SetDirty(material);
        return material;
    }
    static Material SnowTextureMat()
    {
        const string texturePath = "Assets/Resources/NeigeNaturelle.png";
        const string materialPath = Root + "/Generated/Neige.mat";
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (texture == null) throw new InvalidOperationException("Texture de neige introuvable : " + texturePath);
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Standard")) { name = "Neige" };
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.mainTexture = texture;
        material.color = Color.white;
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Glossiness", .38f);
        EditorUtility.SetDirty(material);
        return material;
    }
    static GameObject Primitive(string name, Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type); go.name = name;
        go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }
    static GameObject Box(string n, Transform p, Vector3 v, Vector3 s, Material m) => Primitive(n, p, PrimitiveType.Cube, v, s, m);
    static GameObject Ball(string n, Transform p, Vector3 v, Vector3 s, Material m) => Primitive(n, p, PrimitiveType.Sphere, v, s, m);
    static GameObject Cylinder(string n, Transform p, Vector3 v, Vector3 s, Material m) => Primitive(n, p, PrimitiveType.Cylinder, v, s, m);
    static void Line(string name, Transform parent, Vector3[] points, Material mat, float width, float y)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        var line = go.AddComponent<LineRenderer>(); line.useWorldSpace = false; line.sharedMaterial = mat;
        line.positionCount = points.Length; line.startWidth = line.endWidth = width;
        line.numCornerVertices = 5; line.numCapVertices = 5; line.alignment = LineAlignment.TransformZ;
        line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false;
        line.generateLightingData = true;
        // Face line ribbons upwards; points are transformed into this local plane.
        go.transform.rotation = Quaternion.Euler(90, 0, 0);
        for (int i = 0; i < points.Length; i++) line.SetPosition(i, go.transform.InverseTransformPoint(points[i] + Vector3.up * y));
    }
    static void Bumper(float x, float z)
    {
        var bumper = Cylinder("Bumper — socle", playfield, new Vector3(x, .3f, z), new Vector3(1.35f, .15f, 1.35f), metal);
        var collider = bumper.AddComponent<SphereCollider>(); collider.sharedMaterial = bounce;
        var kick = bumper.AddComponent<BumperKick>();
        Cylinder("Bumper — anneau glacier", playfield, new Vector3(x, .5f, z), new Vector3(1.25f, .07f, 1.25f), ice);
        var cap = Cylinder("Bumper — dessus ambre", playfield, new Vector3(x, .64f, z), new Vector3(.91f, .09f, .91f), amber);
        kick.Configure(cap.transform);
    }
    static void Flipper(string name)
    {
        bool left = name.Contains("gauche");
        var go = new GameObject(name); go.transform.SetParent(playfield, false);
        go.transform.position = new Vector3(left ? -2.9f : 2.3f, .5f, -6.65f);
        float rest = left ? 22 : -22, active = left ? -32 : 32;
        go.transform.rotation = Quaternion.Euler(0, rest, 0);
        var visual = Primitive("Batteur", go.transform, PrimitiveType.Capsule, new Vector3(left ? 1 : -1, 0, 0), new Vector3(.4f, 1.18f, .4f), amber);
        visual.transform.localRotation = Quaternion.Euler(0, 0, 90);
        var collider = visual.AddComponent<CapsuleCollider>(); collider.sharedMaterial = bounce;
        Cylinder("Axe du batteur", playfield, go.transform.position, new Vector3(.56f, .14f, .56f), metal);
        go.AddComponent<Rigidbody>();
        FlipperController controller = left ? go.AddComponent<LeftFlipperController>() : go.AddComponent<RightFlipperController>();
        controller.Configure(rest, active);
    }

    static void BuildPhysics()
    {
        var root = Group("03 — Collisions du plateau");
        // Exterior rails and top return.
        Wall(root, new Vector2(-4.9f, -8.4f), new Vector2(-4.9f, 7.1f));
        ArcRail(root, new Vector2(-4.0f, 7.1f), .9f, 180, 90);
        Wall(root, new Vector2(-4f, 8f), new Vector2(3.55f, 8f));
        ArcRail(root, new Vector2(3.55f, 6.65f), 1.35f, 90, 0);
        Wall(root, new Vector2(4.9f, 6.65f), new Vector2(4.9f, -8.5f));
        // Launcher divider, open at the top so the ball enters the field.
        Wall(root, new Vector2(4.12f, -8.45f), new Vector2(4.12f, 6.65f), .13f);
        // Lower guides leave a central drain gap.
        Wall(root, new Vector2(-4.88f, -8.25f), new Vector2(-3.55f, -8.95f));
        Wall(root, new Vector2(-3.55f, -8.95f), new Vector2(-.78f, -8.95f));
        Wall(root, new Vector2(.78f, -8.95f), new Vector2(3.55f, -8.95f));
        Wall(root, new Vector2(3.55f, -8.95f), new Vector2(4.12f, -8.45f));
        // Sloped return guides around the flippers.
        Wall(root, new Vector2(-4.45f, -4.2f), new Vector2(-3.75f, -6.45f), .16f);
        Wall(root, new Vector2(-3.75f, -6.45f), new Vector2(-1.05f, -8.35f), .16f);
        Wall(root, new Vector2(3.65f, -4.2f), new Vector2(3.25f, -6.45f), .16f);
        Wall(root, new Vector2(3.25f, -6.45f), new Vector2(.55f, -8.35f), .16f);

        var drain = new GameObject("Zone de sortie de bille"); drain.transform.SetParent(root, false);
        drain.transform.localPosition = new Vector3(0, .5f, -9.3f);
        var trigger = drain.AddComponent<BoxCollider>(); trigger.isTrigger = true; trigger.size = new Vector3(1.65f, 1.2f, .7f);
        drain.AddComponent<DrainZone>();
    }

    static void AddObstacleCollider(GameObject obstacle)
    {
        var collider = obstacle.AddComponent<BoxCollider>();
        collider.sharedMaterial = bounce;
    }

    static void Wall(Transform parent, Vector2 a, Vector2 b, float width = .18f)
    {
        Vector2 delta = b - a;
        var go = new GameObject("Collision rail"); go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3((a.x + b.x) * .5f, .55f, (a.y + b.y) * .5f);
        go.transform.localRotation = Quaternion.Euler(0, Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg, 0);
        var collider = go.AddComponent<BoxCollider>(); collider.size = new Vector3(width, 1.1f, delta.magnitude); collider.sharedMaterial = bounce;
    }
    static void ArcRail(Transform root, Vector2 center, float radius, float start, float end)
    {
        var points = new Vector3[19];
        for (int i = 0; i < points.Length; i++)
        {
            float angle = Mathf.Lerp(start, end, i / 18f) * Mathf.Deg2Rad;
            Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            points[i] = V(point.x, point.y);
            if (i > 0) Wall(root, new Vector2(points[i - 1].x, points[i - 1].z), point);
        }
        Line("Rail courbe physique", playfield, points, ice, .18f, .4f);
    }

    static void CreateThemeLevels(Transform levels, Transform campus, Transform architecture)
    {
        var all = new List<GameObject> { campus.gameObject };
        for (int i = 1; i < 4; i++)
        {
            var level = new GameObject("Niveau " + (i + 1)).transform; level.SetParent(levels, false);
            var environment = Object.Instantiate(scenery.gameObject, level).transform;
            var decor = new GameObject("Monument du niveau").transform; decor.SetParent(level, false);
            if (i == 1)
            {
                for (int j = 0; j < 5; j++)
                {
                    ConeObject("Sommet vosgien", decor, new Vector3(-5 + j * 2.4f, 0, 12.4f), new Vector3(2.7f, 1.5f + (j % 2), 3.1f), pine);
                    ConeObject("Sommet enneigé", decor, new Vector3(-5 + j * 2.4f, 2.3f + (j % 2) * 1.5f, 12.4f), new Vector3(.7f, .4f, .8f), snow);
                }
            }
            if (i == 2)
            {
                Box("Manufacture vosgienne", decor, new Vector3(0, .8f, 12), new Vector3(8, 1.6f, 4), bark);
                for (int j = 0; j < 5; j++)
                {
                    var roof = Box("Toiture en sheds", decor, new Vector3(-3.2f + j * 1.6f, 1.9f, 12), new Vector3(1.65f, .16f, 4.1f), ice);
                    roof.transform.localRotation = Quaternion.Euler(0, 0, 18);
                    Box("Baie d'atelier", decor, new Vector3(-3.2f + j * 1.6f, .95f, 9.97f), new Vector3(1, .8f, .05f), amber);
                }
                Cylinder("Cheminée de manufacture", decor, new Vector3(4.4f, 2.4f, 13), new Vector3(.8f, 2.4f, .8f), bark);
                Cylinder("Couronne cheminée", decor, new Vector3(4.4f, 4.8f, 13), new Vector3(1, .12f, 1), metal);
            }
            if (i == 3)
            {
                Cylinder("Socle Tour de la Liberté", decor, new Vector3(0, .2f, 12), new Vector3(5.3f, .2f, 5.3f), metal);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var mast = Box("Mât de la Tour", decor, new Vector3(sign * .65f, 2.4f, 12), new Vector3(.22f, 4.8f, .22f), ice);
                    mast.transform.localRotation = Quaternion.Euler(0, 0, sign * 13);
                    var wing = Box("Aile de la Liberté", decor, new Vector3(sign * 1.3f, 3.7f, 12), new Vector3(3.7f, .18f, 2.3f), snow);
                    wing.transform.localRotation = Quaternion.Euler(15, sign * 22, sign * 24);
                    Line("Hauban de la Tour", decor, new[] { new Vector3(sign * 2.8f, 0, 11), new Vector3(sign * 1.2f, 4.8f, 12), new Vector3(sign * 2.8f, 0, 13) }, metal, .08f, 0);
                }
                Cylinder("Belvédère", decor, new Vector3(0, 2.9f, 12), new Vector3(2.8f, .2f, 2.8f), amber);
            }
            all.Add(level.gameObject);
        }
        levels.gameObject.AddComponent<ThemeLevelController>().Configure(all.ToArray());
    }

    static Mesh MakeCone()
    {
        string path = Root + "/Generated/SapinCone.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (existing != null) return existing;
        var verts = new List<Vector3>(); var triangles = new List<int>();
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI * 2 / 12, b = (i + 1) * Mathf.PI * 2 / 12;
            int start = verts.Count;
            verts.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
            verts.Add(Vector3.up * 2);
            verts.Add(new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)));
            triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
        }
        var mesh = new Mesh { name = "Sapin stylisé" }; mesh.SetVertices(verts); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals();
        AssetDatabase.CreateAsset(mesh, path); return mesh;
    }
    static void Tree(float x, float z, float scale)
    {
        var root = new GameObject("Sapin enneigé").transform; root.SetParent(scenery, false); root.position = new Vector3(x, .1f, z); root.localScale = Vector3.one * scale;
        Cylinder("Tronc", root, new Vector3(0, .5f, 0), new Vector3(.19f, .5f, .19f), bark);
        var crown = Primitive("Feuillage réaliste enneigé", root, PrimitiveType.Quad, new Vector3(0, .04f, 0), new Vector3(2.35f, 2.35f, 1), realisticTree);
        crown.transform.localRotation = Quaternion.Euler(-90, 0, 0);
    }
    static void ConeObject(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = position; go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = cone; go.AddComponent<MeshRenderer>().sharedMaterial = material;
    }
    static void AddCampus(Transform parent)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Models/IUT2.obj");
        if (model == null) throw new InvalidOperationException("Le modèle IUT2.obj est introuvable.");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model); instance.name = "IUT — modèle fourni"; instance.transform.SetParent(parent, false);
        Bounds bounds = BoundsOf(instance);
        instance.transform.localScale = Vector3.one * (6.4f / bounds.size.x);
        bounds = BoundsOf(instance);
        instance.transform.position += new Vector3(-bounds.center.x, -bounds.min.y, 8.65f - bounds.min.z);
        bounds = BoundsOf(instance);
        // Keep existing material assignments and the recognizable architectural mesh.
        var vertices = new List<Vector3>(); var triangles = new List<int>();
        foreach (var filter in instance.GetComponentsInChildren<MeshFilter>())
        {
            var mesh = filter.sharedMesh; var input = mesh.vertices; var indices = mesh.triangles;
            for (int i = 0; i < indices.Length; i += 3)
            {
                Vector3 a = filter.transform.TransformPoint(input[indices[i]]), b = filter.transform.TransformPoint(input[indices[i + 1]]), c = filter.transform.TransformPoint(input[indices[i + 2]]);
                var normal = Vector3.Cross(b - a, c - a).normalized;
                if (normal.y < .65f || (a.y + b.y + c.y) / 3 < bounds.min.y + bounds.size.y * .58f) continue;
                int start = vertices.Count;
                vertices.Add(a + Vector3.up * .035f); vertices.Add(b + Vector3.up * .035f); vertices.Add(c + Vector3.up * .035f);
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
            }
        }
        var roofMesh = new Mesh { name = "Neige sur les surfaces hautes", indexFormat = IndexFormat.UInt32 };
        roofMesh.SetVertices(vertices); roofMesh.SetTriangles(triangles, 0); roofMesh.RecalculateNormals();
        string path = Root + "/Generated/NeigeIUT.asset";
        var existingRoof = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existingRoof == null) AssetDatabase.CreateAsset(roofMesh, path);
        else { EditorUtility.CopySerialized(roofMesh, existingRoof); Object.DestroyImmediate(roofMesh); roofMesh = existingRoof; }
        var roof = new GameObject("Couche de neige sur l’IUT"); roof.transform.SetParent(parent, false);
        roof.AddComponent<MeshFilter>().sharedMesh = roofMesh; roof.AddComponent<MeshRenderer>().sharedMaterial = snow;
        for (int i = 0; i < 6; i++) Box("Dalle du parvis", parent, new Vector3(-1.3f + i * .52f, .04f, 8.45f), new Vector3(.46f, .08f, .6f), ice);
        // A roof sign makes the campus theme immediately readable from the
        // overhead game camera, even when snow covers most roof materials.
        bounds = BoundsOf(instance);
        float signY = bounds.max.y + .11f;
        var sign = Box("Enseigne IUT visible du dessus", parent, new Vector3(bounds.center.x, signY, bounds.center.z), new Vector3(2.5f, .13f, 1.05f), navy);
        TopLabel(parent, "IUT", new Vector3(bounds.center.x, signY + .09f, bounds.center.z), .22f, ice.color);
    }
    static Bounds BoundsOf(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>(); var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds); return bounds;
    }
    static void SetupLighting()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.42f, .49f, .57f);
        RenderSettings.ambientEquatorColor = new Color(.27f, .33f, .39f);
        RenderSettings.ambientGroundColor = new Color(.16f, .20f, .24f);
        RenderSettings.skybox = null;
        var light = new GameObject("04 - Soleil d’hiver").AddComponent<Light>(); light.type = LightType.Directional;
        light.color = new Color(1, .94f, .86f); light.intensity = .85f; light.shadows = LightShadows.Soft; light.shadowStrength = .55f;
        light.transform.rotation = Quaternion.Euler(48, -32, 0);
    }
    static Camera SetupCamera()
    {
        var camera = new GameObject("05 - Caméra principale").AddComponent<Camera>(); camera.tag = "MainCamera";
        // The small extension below the playfield contains branding only; all
        // decorative snow below the blue table has been removed.
        camera.transform.position = new Vector3(0, 40, 3.6f); camera.transform.rotation = Quaternion.Euler(90, 0, 90);
        camera.orthographic = true; camera.orthographicSize = 11.3f; camera.rect = new Rect(0, 0, 1480f / 1920, 1); camera.nearClipPlane = .1f; camera.farClipPlane = 100;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.84f, .9f, .93f);
        camera.allowHDR = false; camera.allowMSAA = true; camera.gameObject.AddComponent<AudioListener>(); return camera;
    }
    static void AddHud(Camera camera)
    {
        var game = new GameObject("07 - Partie et boutons du flipper").AddComponent<PinballGameController>();
        game.gameObject.AddComponent<CabinetInput>();
        game.gameObject.AddComponent<PinballHud>();
        game.gameObject.AddComponent<QuitGame>();
    }

    static void TopLabel(Transform parent, string text, Vector3 position, float size, Color color)
    {
        var go = new GameObject("Marquage " + text); go.transform.SetParent(parent, false);
        go.transform.position = position; go.transform.rotation = Quaternion.Euler(90, 0, 0);
        var label = go.AddComponent<TextMesh>(); label.text = text; label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 64; label.characterSize = size; label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center; label.color = color;
        go.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
    }
}

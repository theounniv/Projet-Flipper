using UnityEngine;

// The player stands at the LEFT edge of the 1920x1080 cabinet screen.
// Draw a 1080x1920 player-facing canvas, rotated clockwise onto that screen.
// The HUD always fills the physical display: it must never add letterbox borders.
public sealed class PinballHud : MonoBehaviour
{
    // The game area reaches the score panel directly at native pixel 1480.
    // Keeping the same boundary for the camera and HUD removes the empty strip.
    public const float PlayfieldHeight = 1480f;
    public static Rect DisplayRect { get; private set; }
    public static Rect GameViewport { get; private set; }
    Camera gameCamera;
    AutoBallController ball;
    bool treesFramed;
    Material realisticTreeMaterial;
    readonly Color navy = new Color(.045f, .10f, .15f);
    readonly Color ice = new Color(.61f, .85f, .91f);
    readonly Color amber = new Color(.96f, .66f, .30f);
    readonly Color frost = new Color(.90f, .97f, .98f);
    readonly Color lake = new Color(.08f, .31f, .42f);
    readonly Color slate = new Color(.14f, .25f, .31f);
    GUIStyle text;
    void Awake()
    {
        gameCamera = Camera.main;
        if (gameCamera != null) gameCamera.orthographicSize = 11.3f;
        ball = FindFirstObjectByType<AutoBallController>();
        HideBottomBranding();
        ApplyRealisticTreeTexture();
        ApplyNaturalSnowTexture();
        Snowfall3D.Install(gameCamera);
#if !UNITY_EDITOR
        // The cabinet is displayed on one dedicated screen. FullScreenWindow is
        // borderless on Windows and preserves the 1920 x 1080 player layout.
        Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
        Screen.fullScreen = true;
#endif
    }

    // This is the dedicated group below the playfield. Removing its root keeps
    // every part of the former banner out of view: background, logos and names.
    // The Vosges decor on the playfield remains untouched.
    void HideBottomBranding()
    {
        GameObject banner = GameObject.Find("04 — Bandeau partenaires et équipe");
        if (banner != null)
        {
            banner.SetActive(false);
            return;
        }

        // Compatibility fallback for a scene saved before the dedicated group.
        string[] obsoleteNames =
        {
            "Logo officiel IUT Saint-Dié",
            "Logo officiel Saint-Dié-des-Vosges",
            "Marquage GUESMI Delya - DURNEY Julien\nBOREL Théo - KABA Abdoulaye"
        };
        foreach (string obsoleteName in obsoleteNames)
        {
            GameObject obsoleteObject = GameObject.Find(obsoleteName);
            if (obsoleteObject != null) obsoleteObject.SetActive(false);
        }
    }

    void LateUpdate()
    {
        // Use the entire physical display. The game area ends exactly where the
        // score panel starts, so no empty vertical strip remains between them.
        DisplayRect = new Rect(0, 0, Screen.width, Screen.height);
        GameViewport = new Rect(0, 0, PlayfieldHeight / 1920f, 1);
        if (gameCamera != null) gameCamera.rect = GameViewport;
        if (!treesFramed && gameCamera != null)
        {
            FitTreesInsideCameraFrame();
            treesFramed = true;
        }
    }

    // Keep the Vosges trees, but ensure their full rendered bounds remain in
    // the camera frame instead of being cut at the top, bottom, or sides.
    void FitTreesInsideCameraFrame()
    {
        const float margin = .035f;
        foreach (Transform tree in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tree.name != "Sapin enneigé" || !tree.gameObject.activeInHierarchy) continue;
            var renderers = tree.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) continue;
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);

            Vector3[] corners =
            {
                new Vector3(bounds.min.x, bounds.min.y, bounds.min.z), new Vector3(bounds.min.x, bounds.min.y, bounds.max.z),
                new Vector3(bounds.min.x, bounds.max.y, bounds.min.z), new Vector3(bounds.min.x, bounds.max.y, bounds.max.z),
                new Vector3(bounds.max.x, bounds.min.y, bounds.min.z), new Vector3(bounds.max.x, bounds.min.y, bounds.max.z),
                new Vector3(bounds.max.x, bounds.max.y, bounds.min.z), new Vector3(bounds.max.x, bounds.max.y, bounds.max.z)
            };
            float minX = 1, maxX = 0, minY = 1, maxY = 0;
            foreach (Vector3 corner in corners)
            {
                Vector3 point = gameCamera.WorldToViewportPoint(corner);
                minX = Mathf.Min(minX, point.x); maxX = Mathf.Max(maxX, point.x);
                minY = Mathf.Min(minY, point.y); maxY = Mathf.Max(maxY, point.y);
            }
            float allowedWidth = 1 - margin * 2, allowedHeight = 1 - margin * 2;
            float width = maxX - minX, height = maxY - minY;
            if (width > allowedWidth || height > allowedHeight)
            {
                float scale = Mathf.Min(allowedWidth / width, allowedHeight / height);
                tree.localScale *= scale;
                continue;
            }
            float offsetX = minX < margin ? margin - minX : maxX > 1 - margin ? 1 - margin - maxX : 0;
            float offsetY = minY < margin ? margin - minY : maxY > 1 - margin ? 1 - margin - maxY : 0;
            float worldHeight = gameCamera.orthographicSize * 2;
            float worldWidth = worldHeight * gameCamera.aspect;
            tree.position += gameCamera.transform.right * (offsetX * worldWidth) + gameCamera.transform.up * (offsetY * worldHeight);
        }
    }

    // Replaces the old geometric cones with a textured snow-covered crown.
    // The texture is stored as a project resource so this works in the editor
    // and in the Windows build without any external installation.
    void ApplyRealisticTreeTexture()
    {
        Texture2D texture = Resources.Load<Texture2D>("SapinEnneigeRealiste");
        if (texture == null) return;
        Shader shader = Shader.Find("Unlit/Transparent");
        if (shader == null) return;
        realisticTreeMaterial = new Material(shader) { mainTexture = texture, color = Color.white, renderQueue = 3000 };
        if (realisticTreeMaterial.HasProperty("_Cull")) realisticTreeMaterial.SetInt("_Cull", 0);

        foreach (Transform tree in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tree.name != "Sapin enneigé" || !tree.gameObject.activeInHierarchy) continue;
            foreach (Renderer renderer in tree.GetComponentsInChildren<Renderer>()) renderer.enabled = false;
            var crown = GameObject.CreatePrimitive(PrimitiveType.Quad);
            crown.name = "Feuillage réaliste enneigé";
            crown.transform.SetParent(tree, false);
            crown.transform.localPosition = new Vector3(0, .04f, 0);
            crown.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            crown.transform.localScale = new Vector3(2.35f, 2.35f, 1);
            Destroy(crown.GetComponent<Collider>());
            crown.GetComponent<Renderer>().sharedMaterial = realisticTreeMaterial;
        }
    }

    // The generated snow texture gives the ground and roofs a detailed icy
    // surface while retaining the existing level colours and gameplay objects.
    void ApplyNaturalSnowTexture()
    {
        Texture2D texture = Resources.Load<Texture2D>("NeigeNaturelle");
        if (texture == null) return;
        foreach (Renderer renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Material material = renderer.sharedMaterial;
            if (material == null || material.name.Replace(" (Instance)", "") != "Neige") continue;
            material.mainTexture = texture;
            material.color = Color.white;
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", .38f);
        }
    }
    void Fill(Rect r, Color color) { GUI.color = color; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white; }
    void Label(float x, float y, float w, float h, string value, int size, Color color, bool bold = false)
    {
        text.fontSize = size; text.normal.textColor = color; text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        GUI.Label(new Rect(x, y, w, h), value, text);
    }
    void OnGUI()
    {
        var game = PinballGameController.Instance;
        if (game == null) return;
        if (text == null) text = new GUIStyle(GUI.skin.label) { wordWrap = true, padding = new RectOffset(0, 0, 0, 0) };
        float scaleX = Screen.width / 1920f;
        float scaleY = Screen.height / 1080f;
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix = previous * Matrix4x4.Scale(new Vector3(scaleX, scaleY, 1));

        // The player faces the left edge of the physical cabinet. Rotate the
        // right score panel with the same orientation as the playfield, while
        // keeping it fully inside its own 440-pixel column.
        Matrix4x4 landscapeMatrix = GUI.matrix;
        GUI.matrix = landscapeMatrix * Matrix4x4.TRS(new Vector3(1920, 0, 0), Quaternion.Euler(0, 0, 90), Vector3.one);
        Fill(new Rect(0, 0, 1080, 440), frost);
        Fill(new Rect(0, 0, 1080, 76), lake);
        Label(30, 20, 685, 42, "SCORES", 31, Color.white, true);
        Label(30, 104, 330, 27, "SCORE ACTUEL", 22, lake, true);
        Label(24, 139, 380, 82, game.Score.ToString("000000"), 70, amber, true);
        Fill(new Rect(420, 105, 140, 115), Color.white);
        Fill(new Rect(580, 105, 140, 115), Color.white);
        Label(435, 120, 105, 24, "BILLES", 18, slate, true);
        Label(435, 151, 105, 51, game.Balls.ToString(), 41, lake, true);
        Label(595, 120, 110, 24, "NIVEAU", 18, slate, true);
        Label(595, 155, 110, 45, game.Level + " / 4", 31, lake, true);
        Label(30, 250, 680, 34, game.ThemeName, 25, lake, true);
        Fill(new Rect(30, 300, 680, 8), new Color(.72f, .84f, .87f));
        Fill(new Rect(30, 300, 680 * game.LevelProgress, 8), amber);
        Label(30, 332, 680, 28, game.Level == 4 ? "Dernier niveau atteint" : "Prochain décor à " + (game.Level * 500) + " points", 20, slate);
        Label(765, 104, 280, 28, "MEILLEURS SCORES", 21, lake, true);
        var scores = game.HighScores;
        for (int i = 0; i < scores.Length; i++)
        {
            Label(775, 151 + i * 47, 40, 34, (i + 1).ToString(), 22, lake, true);
            Label(838, 147 + i * 47, 190, 38, scores[i].ToString("000000"), 29, i == 0 ? amber : slate, true);
        }
        Label(765, 390, 280, 25, "Bumper : 100 points", 18, slate);
        Label(765, 415, 280, 20, "Cible : 50 points", 18, slate);
        GUI.matrix = landscapeMatrix;
        string status = game.State == PinballGameController.GameState.Ready ? "PRÊT À JOUER" : game.State == PinballGameController.GameState.GameOver ? "PARTIE TERMINÉE" : ball.WaitingForLaunch ? "BILLE SUIVANTE" : "";
        if (status.Length > 0)
        {
            Fill(new Rect(275, 760, 930, 205), new Color(.035f, .09f, .14f, .94f));
            Label(322, 795, 835, 55, status, 43, Color.white, true);
            string prompt = game.State == PinballGameController.GameState.GameOver ? "Score : " + game.Score + ", START pour rejouer" : "Appuyez sur START ou ESPACE pour lancer";
            Label(322, 865, 835, 38, prompt, 26, ice);
            Label(322, 915, 835, 28, "A ou flèche gauche : gauche     D ou flèche droite : droite", 19, Color.white);
        }
        GUI.matrix = previous;
    }
}

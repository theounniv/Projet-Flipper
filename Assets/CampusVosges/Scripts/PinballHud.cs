using UnityEngine;

// The player stands at the LEFT edge of the 1920x1080 cabinet screen.
// Keep the playfield and player-facing HUD inside the cabinet's marked frame.
public sealed class PinballHud : MonoBehaviour
{
    public const float PlayfieldHeight = 1480f;
    // Normalized from the red frame in the reference Game view (GUI coordinates).
    public static readonly Rect SafeFrame = new Rect(.045f, .14f, .95f, .72f);
    public static Rect DisplayRect { get; private set; }
    public static Rect GameViewport { get; private set; }
    public static Rect ScorePanelRect { get; private set; }
    Camera gameCamera;
    Camera backgroundCamera;
    AutoBallController ball;
    Bounds contentBounds;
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
        ball = FindFirstObjectByType<AutoBallController>();
        HideBottomBranding();
        ApplyRealisticTreeTexture();
        ApplyNaturalSnowTexture();
        MeasureContent();
        if (gameCamera != null)
        {
            // Clear the margins too, including after a Game view resize.
            backgroundCamera = new GameObject("Fond du cadre de jeu").AddComponent<Camera>();
            backgroundCamera.depth = gameCamera.depth - 1;
            backgroundCamera.cullingMask = 0;
            backgroundCamera.clearFlags = CameraClearFlags.SolidColor;
            backgroundCamera.backgroundColor = gameCamera.backgroundColor;
        }
        UpdateLayout();
        Snowfall3D.Install(gameCamera);
#if !UNITY_EDITOR
        // The cabinet is displayed on one dedicated screen. FullScreenWindow is
        // borderless on Windows and preserves the 1920 x 1080 player layout.
        if (!System.Array.Exists(System.Environment.GetCommandLineArgs(), arg => arg == "--verify"))
        {
            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
            Screen.fullScreen = true;
        }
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

    void LateUpdate() => UpdateLayout();

    void UpdateLayout()
    {
        Rect available = new Rect(Screen.width * SafeFrame.x, Screen.height * SafeFrame.y,
            Screen.width * SafeFrame.width, Screen.height * SafeFrame.height);
        if (gameCamera == null) return;
        Vector3 right = gameCamera.transform.right, up = gameCamera.transform.up;
        Vector3 extent = contentBounds.extents;
        float halfWidth = Mathf.Abs(right.x) * extent.x + Mathf.Abs(right.y) * extent.y + Mathf.Abs(right.z) * extent.z;
        float halfHeight = Mathf.Abs(up.x) * extent.x + Mathf.Abs(up.y) * extent.y + Mathf.Abs(up.z) * extent.z;
        float aspect = halfWidth / Mathf.Max(.01f, halfHeight);
        // Fit one compact rectangle: no extra strip below the field or HUD.
        float panelAspect = 440f / 1080f;
        float height = Mathf.Min(available.height, available.width / (aspect + panelAspect));
        float width = height * (aspect + panelAspect);
        DisplayRect = new Rect(available.center.x - width * .5f, available.center.y - height * .5f, width, height);
        ScorePanelRect = new Rect(DisplayRect.x + height * aspect, DisplayRect.y, height * panelAspect, height);
        GameViewport = new Rect(DisplayRect.x / Screen.width, 1 - DisplayRect.yMax / Screen.height,
            height * aspect / Screen.width, height / Screen.height);
        gameCamera.rect = GameViewport;
        gameCamera.aspect = aspect;
        gameCamera.orthographicSize = halfHeight;
        Vector3 offset = contentBounds.center - gameCamera.transform.position;
        gameCamera.transform.position += right * Vector3.Dot(offset, right) + up * Vector3.Dot(offset, up);
    }

    void MeasureContent()
    {
        // Use the rectangular base as the crop, not the protruding scenery.
        // All four levels share this base and retain the same camera frame.
        contentBounds = new Bounds(new Vector3(0, -.6f, 3), new Vector3(16, .65f, 32));
        GameObject foundation = GameObject.Find("Socle du diorama");
        if (foundation != null && foundation.TryGetComponent(out Renderer foundationRenderer))
            contentBounds = foundationRenderer.bounds;
        // The snow base continues behind the drain. Crop at the table edge,
        // keeping the launcher and both flippers while removing that empty end.
        GameObject table = GameObject.Find("Plateau");
        if (table != null && table.TryGetComponent(out Renderer tableRenderer))
        {
            Vector3 min = contentBounds.min;
            min.z = tableRenderer.bounds.min.z;
            contentBounds.SetMinMax(min, contentBounds.max);
        }
    }

    void OnDestroy()
    {
        if (backgroundCamera != null) Destroy(backgroundCamera.gameObject);
        if (realisticTreeMaterial != null) Destroy(realisticTreeMaterial);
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
            if (tree.name != "Sapin enneigé") continue;
            foreach (Renderer renderer in tree.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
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
        Matrix4x4 previous = GUI.matrix;
        float panelScale = ScorePanelRect.height / 1080f;

        // The player faces the left edge of the physical cabinet. Rotate the
        // right score panel with the same orientation as the playfield, while
        // keeping it fully inside its own 440-pixel column.
        // Transform in screen coordinates BEFORE opening the local clip group.
        // Rotating inside an offset group also rotates its origin in IMGUI.
        GUI.matrix = previous * Matrix4x4.TRS(new Vector3(ScorePanelRect.xMax, ScorePanelRect.y, 0),
            Quaternion.Euler(0, 0, 90), new Vector3(panelScale, panelScale, 1));
        GUI.BeginGroup(new Rect(0, 0, 1080, 440));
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
        GUI.EndGroup();
        float fieldWidth = ScorePanelRect.x - DisplayRect.x;
        float fieldScale = Mathf.Min(fieldWidth / PlayfieldHeight, DisplayRect.height / 1080f);
        GUI.matrix = previous * Matrix4x4.TRS(new Vector3(DisplayRect.x + (fieldWidth - PlayfieldHeight * fieldScale) * .5f,
            DisplayRect.y + (DisplayRect.height - 1080 * fieldScale) * .5f, 0), Quaternion.identity, new Vector3(fieldScale, fieldScale, 1));
        GUI.BeginGroup(new Rect(0, 0, PlayfieldHeight, 1080));
        string status = game.State == PinballGameController.GameState.Ready ? "PRÊT À JOUER" : game.State == PinballGameController.GameState.GameOver ? "PARTIE TERMINÉE" : ball.WaitingForLaunch ? "BILLE SUIVANTE" : "";
        if (status.Length > 0)
        {
            Fill(new Rect(275, 760, 930, 205), new Color(.035f, .09f, .14f, .94f));
            Label(322, 795, 835, 55, status, 43, Color.white, true);
            string prompt = game.State == PinballGameController.GameState.GameOver ? "Score : " + game.Score + ", START pour rejouer" : "Appuyez sur START ou ESPACE pour lancer";
            Label(322, 865, 835, 38, prompt, 26, ice);
            Label(322, 915, 835, 28, "A ou flèche gauche : gauche     D ou flèche droite : droite", 19, Color.white);
        }
        GUI.EndGroup();
        GUI.matrix = previous;
    }
}

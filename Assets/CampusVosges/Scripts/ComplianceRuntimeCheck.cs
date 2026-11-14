#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;

// Opt-in executable acceptance test: --verify. Never runs in a normal game.
public sealed class ComplianceRuntimeCheck : MonoBehaviour
{
    struct CabinetState : IInputStateTypeInfo
    {
        public uint buttons;
        public Vector2 stick;
        public UnityEngine.InputSystem.Utilities.FourCC format => new UnityEngine.InputSystem.Utilities.FourCC('J', 'O', 'Y');
    }
    [Serializable] sealed class Report { public string date; public string resolution; public List<string> passed = new List<string>(); public List<string> failed = new List<string>(); }
    readonly Report report = new Report();
    string folder;
    Keyboard keyboard;
    PinballGameController game;
    AutoBallController ball;
    Rigidbody body;
    bool complete;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Initialize()
    {
        if (Environment.GetCommandLineArgs().Contains("--verify")) new GameObject("Vérification automatisée").AddComponent<ComplianceRuntimeCheck>();
    }
    void Awake()
    {
        folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../verification"));
        Directory.CreateDirectory(folder);
        Application.logMessageReceived += OnLog;
    }
    void OnLog(string message, string trace, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) report.failed.Add(message);
    }
    void Check(bool condition, string label)
    {
        (condition ? report.passed : report.failed).Add(label);
        Debug.Log((condition ? "PASS " : "FAIL ") + label);
    }
    IEnumerator Press(Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null; yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null; yield return null;
    }
    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        CheckDisplayPixels(name);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
        yield return null;
    }
    void CheckDisplayPixels(string context)
    {
        // Read the final composited frame, including IMGUI: camera bounds alone
        // would not detect a score panel or a Start message escaping the frame.
        var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        image.Apply();
        Color32[] pixels = image.GetPixels32();
        Color32 background = pixels[0];
        Rect display = PinballHud.DisplayRect;
        Rect allowed = new Rect(display.x - 2, Screen.height - display.yMax - 2, display.width + 4, display.height + 4);
        int escaped = 0, content = 0;
        for (int y = 0; y < Screen.height; y++)
        {
            for (int x = 0; x < Screen.width; x++)
            {
                Color32 pixel = pixels[y * Screen.width + x];
                bool differs = Mathf.Abs(pixel.r - background.r) > 2 || Mathf.Abs(pixel.g - background.g) > 2
                    || Mathf.Abs(pixel.b - background.b) > 2;
                if (!differs) continue;
                if (allowed.Contains(new Vector2(x, y))) content++; else escaped++;
            }
        }
        Destroy(image);
        Check(content > Screen.width * Screen.height / 20, context + " : contenu effectivement rendu");
        Check(escaped == 0, context + " : aucun pixel du jeu ni du HUD hors du cadre rouge"
            + (escaped == 0 ? "" : " (" + escaped + " pixels hors cadre)"));
        // Probe the composited HUD, not just its declared rectangle: rotating
        // an offset GUI group used to move the scores away from the panel.
        Rect panel = PinballHud.ScorePanelRect;
        Color header = new Color(.08f, .31f, .42f);
        bool aligned = true;
        foreach (float y in new[] { .08f, .5f, .92f })
        {
            int xPixel = Mathf.Clamp(Mathf.RoundToInt(panel.xMax - panel.width * .03f), 0, Screen.width - 1);
            int yPixel = Mathf.Clamp(Mathf.RoundToInt(Screen.height - (panel.y + panel.height * y)), 0, Screen.height - 1);
            Color pixel = pixels[yPixel * Screen.width + xPixel];
            aligned &= Mathf.Abs(pixel.r - header.r) < .03f && Mathf.Abs(pixel.g - header.g) < .03f
                && Mathf.Abs(pixel.b - header.b) < .03f;
        }
        Check(aligned, context + " : bandeau des scores aligné sur toute la hauteur du cadre");
    }
    void CheckDisplay(string context)
    {
        Rect display = PinballHud.DisplayRect;
        Rect expected = new Rect(Screen.width * .045f, Screen.height * .14f, Screen.width * .95f, Screen.height * .72f);
        Check(Contains(expected, display) && Mathf.Abs(display.center.x - expected.center.x) < 1
            && Mathf.Abs(display.center.y - expected.center.y) < 1
            && (Mathf.Abs(display.width - expected.width) < 1 || Mathf.Abs(display.height - expected.height) < 1),
            context + " : affichage contenu dans les limites rouges");
        Camera camera = Camera.main;
        Rect pixels = camera.pixelRect;
        Rect cameraGuiRect = new Rect(pixels.x, Screen.height - pixels.yMax, pixels.width, pixels.height);
        Check(Contains(display, cameraGuiRect) && Mathf.Abs(cameraGuiRect.xMin - display.xMin) < 1
            && Mathf.Abs(cameraGuiRect.yMin - display.yMin) < 1 && Mathf.Abs(cameraGuiRect.height - display.height) < 1
            && Mathf.Abs(cameraGuiRect.xMax - PinballHud.ScorePanelRect.xMin) < 1,
            context + " : caméra inscrite dans la zone réservée au jeu");
        Rect panel = PinballHud.ScorePanelRect;
        Check(Mathf.Abs(panel.yMin - display.yMin) < 1 && Mathf.Abs(panel.yMax - display.yMax) < 1
            && Mathf.Abs(panel.xMax - display.xMax) < 1 && Mathf.Abs(panel.width / panel.height - 440f / 1080f) < .001f,
            context + " : scores accolés au jeu sans bande vide en bas");
        Check(Mathf.Abs(camera.rect.x - PinballHud.GameViewport.x) < .001f
            && Mathf.Abs(camera.rect.y - PinballHud.GameViewport.y) < .001f
            && Mathf.Abs(camera.rect.width - PinballHud.GameViewport.width) < .001f
            && Mathf.Abs(camera.rect.height - PinballHud.GameViewport.height) < .001f,
            context + " : cadrage et viewport utilisent les mêmes limites");
        Check(Mathf.Abs(camera.aspect - pixels.width / pixels.height) < .001f,
            context + " : proportions du plateau conservées");

        // All eight corners matter: checking only the centre would miss clipped
        // rails, launcher and flipper tips at a narrow screen aspect ratio.
        GameObject playfield = GameObject.Find("02 - Plateau et repères visuels");
        Check(playfield != null, context + " : plateau trouvé pour contrôler son cadrage");
        if (playfield == null) return;
        var clipped = new List<string>();
        foreach (Renderer renderer in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
            // The snow base and scenery are deliberately cropped at the frame.
            // Every part of the playable table must remain fully visible.
            if (!renderer.transform.IsChildOf(playfield.transform)) continue;
            Bounds bounds = renderer.bounds;
            Vector3[] corners;
            if (renderer is LineRenderer line)
            {
                // LineRenderer culling bounds can extend beyond its visible
                // caps. Check the actual ribbon before reporting a cut rail.
                var mesh = new Mesh();
                line.BakeMesh(mesh, camera, false);
                corners = mesh.vertices.Select(vertex => line.transform.TransformPoint(vertex)).ToArray();
                Destroy(mesh);
            }
            else
            {
                corners = new Vector3[8];
                for (int i = 0; i < corners.Length; i++)
                    corners[i] = new Vector3((i & 1) == 0 ? bounds.min.x : bounds.max.x,
                        (i & 2) == 0 ? bounds.min.y : bounds.max.y, (i & 4) == 0 ? bounds.min.z : bounds.max.z);
            }
            bool fits = true;
            foreach (Vector3 corner in corners)
            {
                Vector3 projected = camera.WorldToViewportPoint(corner);
                fits &= projected.z > 0 && projected.x >= -.001f && projected.x <= 1.001f
                    && projected.y >= -.001f && projected.y <= 1.001f;
            }
            if (!fits) clipped.Add(renderer.name);
        }
        Check(clipped.Count == 0, context + " : plateau, rails, batteurs et lanceur entièrement visibles"
            + (clipped.Count == 0 ? "" : " (hors cadre : " + string.Join(", ", clipped) + ")"));
        Renderer table = GameObject.Find("Plateau").GetComponent<Renderer>();
        Vector3 end = camera.WorldToViewportPoint(new Vector3(table.bounds.center.x, table.bounds.center.y, table.bounds.min.z));
        Check(Mathf.Abs(end.x) < .001f, context + " : espace après la fin du plateau coupé");
    }
    static bool Contains(Rect outer, Rect inner)
    {
        const float tolerance = 1f;
        return inner.xMin >= outer.xMin - tolerance && inner.xMax <= outer.xMax + tolerance
            && inner.yMin >= outer.yMin - tolerance && inner.yMax <= outer.yMax + tolerance;
    }
    IEnumerator CheckReturn(string label, Vector3 position, Vector3 velocity, string expectedContact)
    {
        // Use the actual scene colliders and production FixedUpdate. Each case
        // begins in unobstructed space and must make the requested contact.
        ball.PrepareBall(0);
        if (!game.CanPlay) game.StartOrLaunch(); else ball.LaunchBall();
        body.position = position;
        body.linearVelocity = velocity;
        body.angularVelocity = Vector3.zero;
        body.WakeUp();
        var probe = ball.GetComponent<ComplianceContactProbe>();
        if (probe == null) probe = ball.gameObject.AddComponent<ComplianceContactProbe>();
        probe.Contacts.Clear();
        float started = Time.time;
        bool descending = false, reachedFlippers = false;
        Vector3 lastPosition = position, lastVelocity = velocity;
        while (Time.time - started < 5f && ball.InPlay)
        {
            yield return new WaitForFixedUpdate();
            lastPosition = body.position; lastVelocity = body.linearVelocity;
            CheckFinite(lastPosition);
            descending |= lastVelocity.z < -1f && lastPosition.z < position.z - .4f;
            if (lastPosition.z <= -5.8f)
            {
                reachedFlippers = lastPosition.x >= -3.4f && lastPosition.x <= 2.8f;
                break;
            }
        }
        Debug.Log("RETURN " + label + " duration=" + (Time.time - started).ToString("F2")
            + " position=" + lastPosition + " velocity=" + lastVelocity
            + " contacts=" + string.Join(", ", probe.Contacts));
        Check(probe.Contacts.Any(name => name.StartsWith(expectedContact, StringComparison.Ordinal)),
            label + " : contact physique réel avec " + expectedContact);
        Check(descending && reachedFlippers && ball.InPlay,
            label + " : retour vers les batteurs en moins de cinq secondes, sans sortie latérale");
        ball.PrepareBall(0);
    }
    IEnumerator Start()
    {
        yield return null; yield return null;
        game = PinballGameController.Instance;
        ball = FindFirstObjectByType<AutoBallController>(); body = ball.GetComponent<Rigidbody>();
        var theme = FindFirstObjectByType<ThemeLevelController>();
        keyboard = InputSystem.AddDevice<Keyboard>();
        report.date = DateTime.UtcNow.ToString("O"); report.resolution = Screen.width + "x" + Screen.height;
        CheckDisplay("Accueil");
        Check(game.State == PinballGameController.GameState.Ready && !ball.InPlay, "Attente de Start, aucune démonstration automatique");
        var left = FindFirstObjectByType<LeftFlipperController>(); var right = FindFirstObjectByType<RightFlipperController>();
        Check(Camera.main.WorldToViewportPoint(left.transform.position).x < .4f && Camera.main.WorldToViewportPoint(right.transform.position).x < .4f, "Les deux batteurs sont à gauche de l'écran");
        if (Environment.GetCommandLineArgs().Contains("--reload-check"))
        {
            Check(game.HighScores[0] >= 1500, "Classement rechargé après fermeture du programme");
            yield return Shot("07-cadrage-" + Screen.width + "x" + Screen.height);
            Finish("reload-results.json"); yield break;
        }
        game.AddScore(100); Check(game.Score == 0, "Pas de score avant la partie");
        yield return Shot("01-accueil-1920x1080");
        yield return Press(Key.Space);
        Check(game.CanPlay && ball.InPlay && game.Balls == 3, "Start clavier lance une partie de trois billes");
        float timeout = Time.time + 4;
        while (Time.time < timeout && body.position.x > 3.5f) yield return new WaitForFixedUpdate();
        Check(ball.InPlay && body.position.x < 3.5f && body.position.z > 0, "Lancement réel : sortie du couloir et entrée sur le plateau");

        // A real contact with a bumper must award points and rebound.
        int before = game.Score;
        body.position = new Vector3(-.35f, .52f, 3.2f); body.linearVelocity = Vector3.forward * 7;
        yield return new WaitForSeconds(.25f);
        Check(game.Score > before, "Collision physique avec bumper : score attribué");
        Check(body.linearVelocity.z < 0, "Collision physique avec bumper : rebond");
        before = game.Score;
        body.position = new Vector3(-2.25f, .52f, 5.5f); body.linearVelocity = Vector3.left * 6;
        yield return new WaitForSeconds(.22f);
        Check(game.Score >= before + 50, "Collision physique avec cible : 50 points attribués");

        // A stationary ball receives a recovery impulse instead of staying stuck.
        body.position = new Vector3(0, .52f, 1.4f); body.linearVelocity = Vector3.zero;
        yield return new WaitForSeconds(1.7f);
        Check(body.linearVelocity.sqrMagnitude > 1f, "Bille immobile libérée automatiquement");

        // Hold both keyboard flippers, then release them.
        ball.PrepareBall(0);
        Quaternion l0 = left.transform.rotation, r0 = right.transform.rotation;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A, Key.D));
        yield return new WaitForSeconds(.15f);
        Check(Quaternion.Angle(l0, left.transform.rotation) > 35 && Quaternion.Angle(r0, right.transform.rotation) > 35, "Les deux batteurs répondent simultanément au clavier");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return new WaitForSeconds(.15f);
        Check(Quaternion.Angle(l0, left.transform.rotation) < 1 && Quaternion.Angle(r0, right.transform.rotation) < 1, "Relâchement : retour des batteurs au repos");

        // Synthetic HID with the exact teacher-supplied layout and control paths.
        // This tests binding resolution, not the USB electronics of the physical cabinet.
        InputSystem.RegisterLayout("{\"name\":\"HID::xin-mo.com Xinmotek Controller\",\"extend\":\"Joystick\",\"format\":\"JOY\",\"controls\":[{\"name\":\"trigger\",\"layout\":\"Button\",\"offset\":0,\"bit\":0},{\"name\":\"button2\",\"layout\":\"Button\",\"offset\":0,\"bit\":1},{\"name\":\"button4\",\"layout\":\"Button\",\"offset\":0,\"bit\":3},{\"name\":\"button5\",\"layout\":\"Button\",\"offset\":0,\"bit\":4}]}");
        var hid = InputSystem.AddDevice("HID::xin-mo.com Xinmotek Controller");
        InputSystem.QueueStateEvent(hid, new CabinetState { buttons = 1 | 16 });
        yield return new WaitForSeconds(.15f);
        Check(CabinetInput.LeftFlipperPressed && CabinetInput.RightFlipperPressed && Quaternion.Angle(l0, left.transform.rotation) > 35, "Xinmotek simulé : trigger et button5 pilotent les batteurs");
        InputSystem.QueueStateEvent(hid, new CabinetState { buttons = 8 });
        yield return null; yield return null;
        Check(ball.InPlay, "Xinmotek simulé : button4 lance la bille");
        InputSystem.QueueStateEvent(hid, new CabinetState());
        yield return null;
        ball.PrepareBall(0);

        // Place the launched ball against the moving tip: it must be propelled up-table.
        yield return Press(Key.Space);
        body.position = new Vector3(-1.45f, .52f, -6.65f); body.linearVelocity = Vector3.back;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A));
        yield return new WaitForSeconds(.1f);
        Check(body.linearVelocity.z > 2, "Le batteur propulse réellement la bille vers le haut du plateau");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        ball.PrepareBall(0);

        for (int i = 0; i < 4; i++)
        {
            if (i > 0) game.AddScore(i * 500 - game.Score);
            Check(game.Level == i + 1 && theme.CurrentLevel == i, "Seuil de score : niveau " + (i + 1));
            Check(theme.transform.Cast<Transform>().Count(t => t.gameObject.activeSelf) == 1, "Un seul décor actif au niveau " + (i + 1));
            ball.PrepareBall(0); ball.LaunchBall();
            yield return null;
            CheckDisplay("Niveau " + (i + 1));
            yield return Shot("0" + (i + 2) + "-niveau-" + (i + 1));
            ball.PrepareBall(0);
        }
        yield return Press(Key.Space);
        body.position = new Vector3(0, .52f, -9.3f); body.linearVelocity = Vector3.back * 3;
        yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
        Check(game.Balls == 2 && !ball.InPlay, "Sortie physique : une bille consommée");
        ball.Drain(); Check(game.Balls == 2, "Double détection de sortie ignorée");
        for (int i = 0; i < 2; i++) { yield return new WaitForSeconds(.7f); yield return Press(Key.Space); ball.Drain(); }
        Check(game.State == PinballGameController.GameState.GameOver && game.Balls == 0, "Fin de partie après exactement trois billes");
        Check(game.HighScores.Contains(game.Score), "Classement des cinq scores sauvegardé");
        int final = game.Score; game.AddScore(100);
        Check(game.Score == final, "Pas de score après la fin de partie");
        yield return Shot("06-fin-de-partie");
        yield return new WaitForSeconds(4);
        Check(!ball.InPlay && game.State == PinballGameController.GameState.GameOver, "Pas de redémarrage automatique après la fin");
        yield return Press(Key.Enter);
        Check(game.Score == 0 && game.Balls == 3 && game.Level == 1 && theme.CurrentLevel == 0 && ball.InPlay, "Rejouer remet score, billes et décor à zéro");

        // Both walls, both faces of each segmented target bank, and both lower
        // deflectors must return a freely moving ball into the flipper corridor.
        yield return CheckReturn("Rail gauche", new Vector3(-4.35f, .52f, 0), Vector3.left * 6, "Collision rail");
        yield return CheckReturn("Rail droit / séparation du lanceur", new Vector3(3.55f, .52f, 0), Vector3.right * 6, "Collision rail");
        yield return CheckReturn("Cibles gauches, côté intérieur", new Vector3(-2.75f, .52f, 5.5f), Vector3.left * 6, "Cible");
        yield return CheckReturn("Cibles gauches, côté extérieur", new Vector3(-3.95f, .52f, 5.5f), Vector3.right * 6, "Cible");
        yield return CheckReturn("Cibles droites, côté intérieur", new Vector3(2.25f, .52f, 5.5f), Vector3.right * 6, "Cible");
        yield return CheckReturn("Cibles droites, côté extérieur", new Vector3(3.45f, .52f, 5.5f), Vector3.left * 6, "Cible");
        yield return CheckReturn("Déflecteur gauche", new Vector3(-2.45f, .52f, -4.8f), Vector3.left * 6, "Déflecteur");
        yield return CheckReturn("Déflecteur droit", new Vector3(1.95f, .52f, -4.8f), Vector3.right * 6, "Déflecteur");

        // Real-time unattended soak: flippers are driven through the same input actions.
        float end = Time.time + 15;
        int frames = 0; float maximumFrame = 0;
        while (Time.time < end)
        {
            if (!ball.InPlay) { yield return new WaitForSeconds(.7f); yield return Press(Key.Space); }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState((frames / 12) % 2 == 0 ? Key.A : Key.D));
            maximumFrame = Mathf.Max(maximumFrame, Time.unscaledDeltaTime); frames++;
            CheckFinite(body.position);
            yield return null;
        }
        Debug.Log("SOAK frames=" + frames + " maxFrame=" + maximumFrame);
        Check(frames > 150, "Partie physique prolongée sans blocage ni valeur invalide");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.RemoveDevice(hid); InputSystem.RemoveDevice(keyboard);
        Check(report.failed.Count == 0, "Aucune erreur Unity pendant les scénarios");
        // Exercise the production QuitGame handler through the physical Quit mapping.
        hid = InputSystem.AddDevice("HID::xin-mo.com Xinmotek Controller");
        InputSystem.QueueStateEvent(hid, new CabinetState { buttons = 2 });
        report.passed.Add("Demande Quit envoyée via button2 ; confirmer le code de sortie du processus");
        complete = true;
        File.WriteAllText(Path.Combine(folder, "runtime-results.json"), JsonUtility.ToJson(report, true));
        yield return new WaitForSeconds(2);
        report.failed.Add("QuitGame n'a pas quitté le processus");
        Finish("runtime-results.json");
    }
    void CheckFinite(Vector3 p)
    {
        if (float.IsNaN(p.x) || float.IsNaN(p.z) || float.IsInfinity(p.x) || float.IsInfinity(p.z)) throw new Exception("Position physique invalide");
    }
    void Finish(string name)
    {
        complete = true;
        File.WriteAllText(Path.Combine(folder, name), JsonUtility.ToJson(report, true));
        Application.Quit(report.failed.Count == 0 ? 0 : 1);
    }
    void Update() { if (!complete && Time.realtimeSinceStartup > 180) { report.failed.Add("Délai de test dépassé"); Finish("runtime-results.json"); } }
    void OnDestroy() { Application.logMessageReceived -= OnLog; }
}

// Installed only by --verify; observing contacts leaves normal physics intact.
public sealed class ComplianceContactProbe : MonoBehaviour
{
    public readonly HashSet<string> Contacts = new HashSet<string>();
    void OnCollisionEnter(Collision collision) => Contacts.Add(collision.collider.name);
}
#endif

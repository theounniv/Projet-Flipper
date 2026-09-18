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
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
        yield return null;
    }
    IEnumerator Start()
    {
        yield return null; yield return null;
        game = PinballGameController.Instance;
        ball = FindFirstObjectByType<AutoBallController>(); body = ball.GetComponent<Rigidbody>();
        var theme = FindFirstObjectByType<ThemeLevelController>();
        keyboard = InputSystem.AddDevice<Keyboard>();
        report.date = DateTime.UtcNow.ToString("O"); report.resolution = Screen.width + "x" + Screen.height;
        Check(PinballHud.DisplayRect.width == Screen.width && PinballHud.DisplayRect.height == Screen.height, "Affichage sans bordure : le jeu occupe tout l'écran");
        Check(Camera.main.rect.x == 0 && Camera.main.rect.y == 0 && Camera.main.rect.height == 1, "Viewport du plateau aligné sur l'écran complet");
        Check(Mathf.Abs(Camera.main.rect.width - 1480f / 1920f) < .001f, "Plateau agrandi jusqu'au panneau des scores, sans bande vide");
        Check(Mathf.Abs(Camera.main.orthographicSize - 11.3f) < .01f, "Flipper entier visible avec un cadrage adapté");
        Check(game.State == PinballGameController.GameState.Ready && !ball.InPlay, "Attente de Start, aucune démonstration automatique");
        Check(Mathf.Abs(Camera.main.aspect - PinballHud.PlayfieldHeight / 1080) < .02f, "Viewport paysage et panneau séparé");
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
    void Update() { if (!complete && Time.realtimeSinceStartup > 95) { report.failed.Add("Délai de test dépassé"); Finish("runtime-results.json"); } }
    void OnDestroy() { Application.logMessageReceived -= OnLog; }
}
#endif

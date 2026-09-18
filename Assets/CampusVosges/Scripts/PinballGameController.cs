using System;
using System.Linq;
using UnityEngine;

public sealed class PinballGameController : MonoBehaviour
{
    public enum GameState { Ready, Playing, GameOver }
    public static PinballGameController Instance { get; private set; }
    [SerializeField] int startingBalls = 3;
    [SerializeField] int pointsPerLevel = 500;
    int[] highScores = new int[5];
    AutoBallController ball;
    ThemeLevelController themes;
    string recordKey;
    public GameState State { get; private set; } = GameState.Ready;
    public int Score { get; private set; }
    public int Balls { get; private set; }
    public int Level { get; private set; } = 1;
    public int[] HighScores => (int[])highScores.Clone();
    public float DifficultyMultiplier => 1f + (Level - 1) * .12f;
    public float LevelProgress => Level >= 4 ? 1 : (Score % pointsPerLevel) / (float)pointsPerLevel;
    public string ThemeName => themes != null ? themes.CurrentName : "Campus des Vosges";
    public bool CanPlay => State == GameState.Playing;

    void Awake()
    {
        Instance = this;
        Time.fixedDeltaTime = 1f / 120f;
        Physics.defaultSolverIterations = 12;
        Physics.defaultSolverVelocityIterations = 6;
        Application.targetFrameRate = 60;
        recordKey = Environment.GetCommandLineArgs().Contains("--verify") ? "CampusVosges.Verification.Top" : "CampusVosges.Top";
        for (int i = 0; i < highScores.Length; i++) highScores[i] = PlayerPrefs.GetInt(recordKey + i, 0);
        if (!Environment.GetCommandLineArgs().Contains("--verify")) highScores[0] = Mathf.Max(highScores[0], PlayerPrefs.GetInt("CampusVosges.HighScore", 0));
        Array.Sort(highScores); Array.Reverse(highScores);
        Balls = startingBalls;
    }
    void Start()
    {
        ball = FindFirstObjectByType<AutoBallController>();
        themes = FindFirstObjectByType<ThemeLevelController>();
    }
    void OnDestroy() { if (Instance == this) Instance = null; }
    public void StartOrLaunch()
    {
        if (!CanPlay)
        {
            Score = 0; Balls = startingBalls; Level = 1;
            State = GameState.Playing;
            themes?.SetLevel(0);
            ball?.PrepareBall(0);
        }
        ball?.LaunchBall();
    }
    public void AddScore(int amount)
    {
        if (!CanPlay || amount <= 0) return;
        Score += amount;
        int next = Mathf.Clamp(1 + Score / pointsPerLevel, 1, 4);
        if (next != Level)
        {
            Level = next;
            themes?.SetLevel(Level - 1);
            BackdropImpactAnimator.Instance?.TriggerImpact(1);
        }
    }
    public bool BallDrained()
    {
        if (!CanPlay) return true;
        Balls = Mathf.Max(0, Balls - 1);
        if (Balls == 0)
        {
            State = GameState.GameOver;
            highScores = highScores.Concat(new[] { Score }).OrderByDescending(s => s).Take(5).ToArray();
            for (int i = 0; i < highScores.Length; i++) PlayerPrefs.SetInt(recordKey + i, highScores[i]);
            PlayerPrefs.Save();
        }
        return !CanPlay;
    }
}

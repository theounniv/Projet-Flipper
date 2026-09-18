using UnityEngine;

public sealed class ThemeLevelController : MonoBehaviour
{
    [SerializeField] GameObject[] themeLevels;
    [SerializeField] int currentLevel;
    public int Count => themeLevels == null ? 0 : themeLevels.Length;
    public int CurrentLevel => currentLevel;
    public string CurrentName => new[] { "Campus des Vosges", "Sommets vosgiens", "Industries des Vosges", "Tour de la Liberté" }[Mathf.Clamp(currentLevel, 0, 3)];

    public void Configure(GameObject[] levels)
    {
        themeLevels = levels;
        SetLevel(0);
    }

    public void SetLevel(int index)
    {
        if (themeLevels == null || themeLevels.Length == 0) return;
        currentLevel = Mathf.Clamp(index, 0, themeLevels.Length - 1);
        for (int i = 0; i < themeLevels.Length; i++)
            if (themeLevels[i] != null) themeLevels[i].SetActive(i == currentLevel);
    }

    public void NextLevel()
    {
        if (themeLevels == null || themeLevels.Length == 0) return;
        SetLevel((currentLevel + 1) % themeLevels.Length);
    }
}

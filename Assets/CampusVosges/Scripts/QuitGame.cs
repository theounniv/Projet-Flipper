using UnityEngine;

public sealed class QuitGame : MonoBehaviour
{
    void Update()
    {
        if (CabinetInput.QuitPressed) Quit();
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

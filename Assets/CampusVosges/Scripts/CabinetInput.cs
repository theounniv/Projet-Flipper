using UnityEngine;

// Own one generated action collection, including the teacher's Xinmotek mapping.
[DefaultExecutionOrder(-100)]
public sealed class CabinetInput : MonoBehaviour
{
    public static PinballControls Actions { get; private set; }
    public static bool LeftFlipperPressed => Actions != null && Actions.GamePlayPF.LeftFlipper.IsPressed();
    public static bool RightFlipperPressed => Actions != null && Actions.GamePlayPF.RightFlipper.IsPressed();
    public static bool StartPressed => Actions != null && Actions.GamePlayPF.LaunchBall.WasPressedThisFrame();
    public static bool QuitPressed => Actions != null && Actions.GamePlayPF.Quit.WasPressedThisFrame();
    void Awake() { Actions = new PinballControls(); }
    void OnEnable() { Actions.Enable(); }
    void OnDisable() { Actions?.Disable(); }
    void OnDestroy() { Actions?.Dispose(); Actions = null; }
}

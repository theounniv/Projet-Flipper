using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public abstract class FlipperController : MonoBehaviour
{
    [SerializeField] float restYaw;
    [SerializeField] float activeYaw;
    [SerializeField] float degreesPerSecond = 680f;

    Rigidbody body;
    bool externalPressed;

    protected abstract bool KeyboardPressed { get; }

    public void Configure(float rest, float active)
    {
        restYaw = rest;
        activeYaw = active;
    }

    // Optional direct input for another cabinet integration.
    public void SetExternalPressed(bool pressed) => externalPressed = pressed;

    protected virtual void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
    }

    void FixedUpdate()
    {
        bool playing = PinballGameController.Instance != null && PinballGameController.Instance.CanPlay;
        float target = playing && (KeyboardPressed || externalPressed) ? activeYaw : restYaw;
        float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, target,
            degreesPerSecond * Time.fixedDeltaTime);
        body.MoveRotation(Quaternion.Euler(0, yaw, 0));
    }

    // Only one instance dispatches Start/Launch, so each press is handled once.
    protected virtual void Update()
    {
        if (this is LeftFlipperController && CabinetInput.StartPressed)
            PinballGameController.Instance?.StartOrLaunch();
    }
}

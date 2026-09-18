using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public sealed class AutoBallController : MonoBehaviour
{
    [SerializeField] Vector3 launchPosition = new Vector3(4.52f, .52f, -7.7f);
    [SerializeField] float launchSpeed = 18f;
    [SerializeField] float maximumSpeed = 22f;
    Rigidbody body;
    float releaseAt;
    float slowSince;
    int stallRecoveries;
    public bool InPlay { get; private set; }
    public bool WaitingForLaunch => !InPlay;
    float Difficulty => PinballGameController.Instance != null ? PinballGameController.Instance.DifficultyMultiplier : 1;
    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.useGravity = false; body.mass = .9f;
        body.linearDamping = .035f; body.angularDamping = .05f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
    }
    void Start() => PrepareBall(0);
    void FixedUpdate()
    {
        if (!InPlay) { body.linearVelocity = Vector3.zero; return; }
        // Gravity projected onto the inclined table returns the ball to the flippers.
        body.AddForce(Vector3.back * 2.4f, ForceMode.Acceleration);
        float limit = maximumSpeed * Difficulty;
        if (body.linearVelocity.magnitude > limit) body.linearVelocity = body.linearVelocity.normalized * limit;
        if (body.linearVelocity.sqrMagnitude < .35f)
        {
            if (slowSince == 0) slowSince = Time.time;
            if (Time.time - slowSince > 1.5f)
            {
                RecoverFromStall();
                slowSince = Time.time;
            }
        }
        else { slowSince = 0; stallRecoveries = 0; }
        if (body.position.z < -9.8f || body.position.z > 9f || Mathf.Abs(body.position.x) > 5.6f) Drain();
    }

    void RecoverFromStall()
    {
        // A pinball must never remain trapped between two colliders. The first
        // attempts keep the current position and give it a gentle escape impulse.
        stallRecoveries++;
        if (stallRecoveries < 3)
        {
            float side = stallRecoveries % 2 == 0 ? -1f : 1f;
            body.WakeUp();
            body.AddForce(new Vector3(side * 2.2f, 0, 7.5f), ForceMode.VelocityChange);
            return;
        }

        // If two impulses were not enough, the ball is genuinely wedged. Move it
        // to an unobstructed part of the playfield and continue the same ball.
        body.position = new Vector3(0, .52f, 1.4f);
        transform.position = body.position;
        body.linearVelocity = new Vector3(stallRecoveries % 2 == 0 ? -1.5f : 1.5f, 0, 6f);
        body.angularVelocity = Vector3.zero;
        body.WakeUp();
        stallRecoveries = 0;
    }
    void OnCollisionEnter(Collision collision)
    {
        if (InPlay && collision.relativeVelocity.magnitude >= 6)
            BackdropImpactAnimator.Instance?.TriggerImpact(.6f);
    }
    public void Drain()
    {
        // Trigger and out-of-bounds checks can run in the same physics step.
        if (!InPlay) return;
        InPlay = false;
        PinballGameController.Instance?.BallDrained();
        PrepareBall(.65f);
    }
    public void PrepareBall(float delay)
    {
        InPlay = false;
        body.position = launchPosition; transform.position = launchPosition;
        body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero;
        releaseAt = Time.time + delay; slowSince = 0; stallRecoveries = 0;
    }
    public void LaunchBall()
    {
        if (InPlay || Time.time < releaseAt || PinballGameController.Instance == null || !PinballGameController.Instance.CanPlay) return;
        InPlay = true;
        body.linearVelocity = Vector3.forward * launchSpeed * Difficulty;
    }
}

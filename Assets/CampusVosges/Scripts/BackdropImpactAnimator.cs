using UnityEngine;

// Adds feedback to the scenery only. The playfield and every physics collider
// remain fixed, so this effect cannot change the ball trajectory.
public sealed class BackdropImpactAnimator : MonoBehaviour
{
    public static BackdropImpactAnimator Instance { get; private set; }

    [SerializeField] Transform animatedDecor;
    [SerializeField] float maximumOffset = .09f;
    [SerializeField] float maximumAngle = .35f;
    [SerializeField] float damping = 8f;

    Vector3 basePosition;
    Quaternion baseRotation;
    float strength;

    public void Configure(Transform decor) => animatedDecor = decor;

    void Awake()
    {
        Instance = this;
        if (animatedDecor == null) animatedDecor = transform;
        basePosition = animatedDecor.localPosition;
        baseRotation = animatedDecor.localRotation;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void TriggerImpact(float impact)
    {
        strength = Mathf.Max(strength, Mathf.Clamp01(impact));
    }

    void LateUpdate()
    {
        if (animatedDecor == null) return;
        strength = Mathf.MoveTowards(strength, 0, damping * Time.deltaTime);
        float wave = Mathf.Sin(Time.time * 48f) * strength;
        animatedDecor.localPosition = basePosition + new Vector3(wave * maximumOffset, 0, -wave * maximumOffset * .35f);
        animatedDecor.localRotation = baseRotation * Quaternion.Euler(0, wave * maximumAngle, 0);
    }
}

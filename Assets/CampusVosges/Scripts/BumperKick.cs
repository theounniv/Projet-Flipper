using System.Collections;
using UnityEngine;

public sealed class BumperKick : MonoBehaviour
{
    [SerializeField] float impulse = 6.5f;
    [SerializeField] int points = 100;
    [SerializeField] Transform visual;
    Vector3 normalScale;
    Coroutine pulse;

    public void Configure(Transform pulseVisual) => visual = pulseVisual;
    void Awake() { if (visual != null) normalScale = visual.localScale; }

    void OnCollisionEnter(Collision collision)
    {
        var body = collision.rigidbody;
        if (body == null || body.GetComponent<AutoBallController>() == null) return;
        Vector3 direction = body.position - transform.position;
        direction.y = 0;
        if (direction.sqrMagnitude < .01f) direction = Vector3.forward;
        float difficulty = PinballGameController.Instance != null
            ? PinballGameController.Instance.DifficultyMultiplier
            : 1f;
        body.AddForce(direction.normalized * impulse * difficulty, ForceMode.VelocityChange);
        PinballGameController.Instance?.AddScore(points);
        BackdropImpactAnimator.Instance?.TriggerImpact(1f);
        if (visual != null)
        {
            if (pulse != null) StopCoroutine(pulse);
            pulse = StartCoroutine(Pulse());
        }
    }

    IEnumerator Pulse()
    {
        visual.localScale = normalScale * 1.18f;
        yield return new WaitForSeconds(.09f);
        visual.localScale = normalScale;
    }
}

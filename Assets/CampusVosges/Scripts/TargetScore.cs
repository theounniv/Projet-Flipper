using UnityEngine;

public sealed class TargetScore : MonoBehaviour
{
    float nextHit;
    void OnCollisionEnter(Collision collision)
    {
        if (Time.time < nextHit || collision.rigidbody == null || collision.rigidbody.GetComponent<AutoBallController>() == null) return;
        nextHit = Time.time + .2f;
        PinballGameController.Instance?.AddScore(50);
        BackdropImpactAnimator.Instance?.TriggerImpact(.4f);
    }
}

using UnityEngine;

public sealed class DrainZone : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        var ball = other.GetComponent<AutoBallController>();
        if (ball != null) ball.Drain();
    }
}

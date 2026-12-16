using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - loose props (boxes, bins) thud when they hit something hard
/// enough. Louder for harder hits; ignores tiny bumps while settling.
/// Setup: on any Rigidbody prop.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PropImpactSound : MonoBehaviour
{
    public float minSpeed = 1.2f;
    float lastTime;

    void OnCollisionEnter(Collision hit)
    {
        float speed = hit.relativeVelocity.magnitude;
        if (speed < minSpeed || Time.time - lastTime < 0.15f || AudioManager.Instance == null) return;
        lastTime = Time.time;
        AudioManager.Instance.PlayRandomAt(AudioManager.Instance.propHit, hit.GetContact(0).point, Mathf.Clamp01(speed / 6f));
    }
}

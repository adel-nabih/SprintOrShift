using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - main menu background: the camera glides down an endless
/// corridor. It loops back by one repeat of the corridor pattern, so the jump is invisible.
/// </summary>
public class MenuCameraDrift : MonoBehaviour
{
    public float speed = 1.6f;
    [Tooltip("Length of one repeat of the corridor pattern, in metres.")]
    public float loopLength = 16f;
    public float swayAmount = 0.12f;

    Vector3 origin;
    float travelled;

    void Start() => origin = transform.position;

    void Update()
    {
        travelled = (travelled + speed * Time.deltaTime) % loopLength;
        float sway = Mathf.Sin(Time.time * 0.7f) * swayAmount;
        transform.position = origin + transform.forward * travelled + transform.right * sway;
    }
}

using UnityEngine;

/// <summary>Turns a prop around one of its own axes, such as a ceiling fan's rotor.</summary>
public class PropSpin : MonoBehaviour
{
    public Vector3 axis = Vector3.up;
    [Tooltip("Turns per minute. A ceiling fan on a slow setting is about 90.")]
    public float rpm = 90f;

    void Update() => transform.Rotate(axis, rpm * 6f * Time.deltaTime, Space.Self);
}

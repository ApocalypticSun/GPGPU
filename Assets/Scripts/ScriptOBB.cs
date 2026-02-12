using UnityEngine;

public class ScriptOBB : MonoBehaviour
{
    public Vector3 CenterWorld => transform.position;

    public Vector3 AxisX => transform.right;
    public Vector3 AxisY => transform.up;
    public Vector3 AxisZ => transform.forward;

    public Vector3 HalfExtentsWorld
    {
        get
        {
            Vector3 s = transform.lossyScale;
            return new Vector3(
                Mathf.Abs(0.5f * s.x),
                Mathf.Abs(0.5f * s.y),
                Mathf.Abs(0.5f * s.z)
            );
        }
    }
}

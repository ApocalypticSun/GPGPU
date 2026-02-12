using UnityEngine;

public class ScriptBounding : MonoBehaviour
{

    public Vector3 CenterWorld => transform.position;

    public float RadiusWorld
    {
        get
        {
            Vector3 s = transform.lossyScale;
            float maxS = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            return 0.5f * maxS;
        }
    }
}

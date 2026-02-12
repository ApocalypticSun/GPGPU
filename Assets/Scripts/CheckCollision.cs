using UnityEngine;

[ExecuteAlways]
public class CheckCollision : MonoBehaviour
{
    public bool drawGizmos = true;

    void OnDrawGizmos()
    {
        if (!drawGizmos) return;

        var obbs = FindObjectsOfType<ScriptOBB>();
        var spheres = FindObjectsOfType<ScriptBounding>();

        // OBB vs OBB
        for (int i = 0; i < obbs.Length; i++)
        for (int j = i + 1; j < obbs.Length; j++)
        {
            if (!OBBvsOBB(obbs[i], obbs[j])) continue;
            Gizmos.color = Color.red;
            DrawOBBWire(obbs[i]);
            DrawOBBWire(obbs[j]);
        }

        // Sphere vs Sphere
        for (int i = 0; i < spheres.Length; i++)
        for (int j = i + 1; j < spheres.Length; j++)
        {
            if (!SphereVsSphere(spheres[i], spheres[j])) continue;
            Gizmos.color = Color.cyan;
            DrawSphereWire(spheres[i]);
            DrawSphereWire(spheres[j]);
        }

        // Sphere vs OBB
        for (int i = 0; i < spheres.Length; i++)
        for (int j = 0; j < obbs.Length; j++)
        {
            if (!SphereVsOBB(spheres[i], obbs[j])) continue;

            Gizmos.color = Color.red;
            DrawOBBWire(obbs[j]);

            Gizmos.color = Color.cyan;
            DrawSphereWire(spheres[i]);
        }
    }

    void DrawOBBWire(ScriptOBB obb)
    {
        Vector3 c = obb.CenterWorld;
        Vector3 e = obb.HalfExtentsWorld;

        Gizmos.matrix = Matrix4x4.TRS(c, obb.transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, e * 2f);
        Gizmos.matrix = Matrix4x4.identity;
    }

    void DrawSphereWire(ScriptBounding s)
    {
        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.DrawWireSphere(s.CenterWorld, s.RadiusWorld);
    }

    bool SphereVsSphere(ScriptBounding A, ScriptBounding B)
    {
        Vector3 d = B.CenterWorld - A.CenterWorld;
        float r = A.RadiusWorld + B.RadiusWorld;
        return d.sqrMagnitude <= r * r;
    }

    bool SphereVsOBB(ScriptBounding sphere, ScriptOBB obb)
    {
        Vector3 p = ClosestPointOnOBB(sphere.CenterWorld, obb);
        Vector3 d = sphere.CenterWorld - p;
        float r = sphere.RadiusWorld;
        return d.sqrMagnitude <= r * r;
    }

    Vector3 ClosestPointOnOBB(Vector3 point, ScriptOBB obb)
    {
        Vector3 c = obb.CenterWorld;
        Vector3 d = point - c;

        Vector3 ax = obb.AxisX;
        Vector3 ay = obb.AxisY;
        Vector3 az = obb.AxisZ;

        Vector3 e = obb.HalfExtentsWorld;

        float dx = Mathf.Clamp(Vector3.Dot(d, ax), -e.x, e.x);
        float dy = Mathf.Clamp(Vector3.Dot(d, ay), -e.y, e.y);
        float dz = Mathf.Clamp(Vector3.Dot(d, az), -e.z, e.z);

        return c + ax * dx + ay * dy + az * dz;
    }

    // SAT OBB-OBB (15 axes) 
    bool OBBvsOBB(ScriptOBB A, ScriptOBB B)
    {
        const float EPS = 1e-6f;

        Vector3[] a = { A.AxisX, A.AxisY, A.AxisZ };
        Vector3[] b = { B.AxisX, B.AxisY, B.AxisZ };

        Vector3 ea = A.HalfExtentsWorld;
        Vector3 eb = B.HalfExtentsWorld;

        Vector3 tWorld = B.CenterWorld - A.CenterWorld;
        Vector3 tA = new Vector3(
            Vector3.Dot(tWorld, a[0]),
            Vector3.Dot(tWorld, a[1]),
            Vector3.Dot(tWorld, a[2])
        );

        float[,] R = new float[3, 3];
        float[,] AbsR = new float[3, 3];

        for (int i = 0; i < 3; i++)
        for (int j = 0; j < 3; j++)
        {
            R[i, j] = Vector3.Dot(a[i], b[j]);
            AbsR[i, j] = Mathf.Abs(R[i, j]) + EPS;
        }

        // A axes
        for (int i = 0; i < 3; i++)
        {
            float ra = ea[i];
            float rb = eb.x * AbsR[i, 0] + eb.y * AbsR[i, 1] + eb.z * AbsR[i, 2];
            if (Mathf.Abs(tA[i]) > ra + rb) return false;
        }

        // B axes
        for (int j = 0; j < 3; j++)
        {
            float ra = ea.x * AbsR[0, j] + ea.y * AbsR[1, j] + ea.z * AbsR[2, j];
            float rb = eb[j];
            float dist = Mathf.Abs(Vector3.Dot(tWorld, b[j]));
            if (dist > ra + rb) return false;
        }

        // Cross axes
        for (int i = 0; i < 3; i++)
        for (int j = 0; j < 3; j++)
        {
            Vector3 axis = Vector3.Cross(a[i], b[j]);
            if (axis.sqrMagnitude < EPS) continue;
            axis.Normalize();

            float dist = Mathf.Abs(Vector3.Dot(tWorld, axis));

            float ra =
                ea.x * Mathf.Abs(Vector3.Dot(a[0], axis)) +
                ea.y * Mathf.Abs(Vector3.Dot(a[1], axis)) +
                ea.z * Mathf.Abs(Vector3.Dot(a[2], axis));

            float rb =
                eb.x * Mathf.Abs(Vector3.Dot(b[0], axis)) +
                eb.y * Mathf.Abs(Vector3.Dot(b[1], axis)) +
                eb.z * Mathf.Abs(Vector3.Dot(b[2], axis));

            if (dist > ra + rb) return false;
        }

        return true;
    }
}

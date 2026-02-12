using System.Collections.Generic;
using UnityEngine;

public sealed class PhysicsWorld : MonoBehaviour
{
    public Vector3 gravity = new Vector3(0, -9.81f, 0);

    [Header("Material/Body defaults (aplicate tuturor corpurilor)")]
    public float mass = 1f;
    [Range(0f, 1f)] public float restitution = 0.6f;
    [Range(0f, 1f)] public float friction = 0.2f;
    public float linearDamping = 0.02f;

    [Header("Penetration correction")]
    public float slop = 0.0005f;
    [Range(0f, 1f)] public float percent = 0.85f;

    static PhysicsWorld inst;

    public static float MassDefault { get; private set; } = 1f;
    public static float InvMassDefault { get; private set; } = 1f;
    public static float RestitutionDefault { get; private set; } = 0.6f;
    public static float FrictionDefault { get; private set; } = 0.2f;
    public static float LinearDampingDefault { get; private set; } = 0.02f;

    public static float Slop { get; private set; } = 0.0005f;
    public static float Percent { get; private set; } = 0.85f;

    static readonly List<PhysicsBody> bodies = new List<PhysicsBody>(4096);

    void OnEnable()
    {
        inst = this;
        SyncDefaultsFromInstance();
    }

    void OnValidate()
    {
        if (inst == this) SyncDefaultsFromInstance();
    }

    void SyncDefaultsFromInstance()
    {
        MassDefault = Mathf.Max(1e-6f, mass);
        InvMassDefault = 1f / MassDefault;

        RestitutionDefault = Mathf.Clamp01(restitution);
        FrictionDefault = Mathf.Clamp01(friction);
        LinearDampingDefault = Mathf.Max(0f, linearDamping);

        Slop = Mathf.Max(0f, slop);
        Percent = Mathf.Clamp01(percent);
    }

    public static void Register(PhysicsBody b)
    {
        if (!b) return;
        if (!bodies.Contains(b)) bodies.Add(b);
    }

    public static void Unregister(PhysicsBody b) => bodies.Remove(b);
    public static IReadOnlyList<PhysicsBody> Bodies => bodies;

    void FixedUpdate()
    {
        if (inst != this) return;

        float dt = Time.fixedDeltaTime;

        // Integrate
        for (int i = 0; i < bodies.Count; i++)
        {
            var b = bodies[i];
            if (!b || b.InvMass == 0f) continue;

            b.velocity += gravity * dt;
            b.velocity *= (1f - LinearDampingDefault * dt);
            b.transform.position += b.velocity * dt;
        }

        // Collisions O(n^2)
        for (int i = 0; i < bodies.Count; i++)
        for (int j = i + 1; j < bodies.Count; j++)
        {
            var A = bodies[i];
            var B = bodies[j];

            if (!A || !B) continue;
            if (A.InvMass == 0f && B.InvMass == 0f) continue;

            Resolve(A, B);
        }
    }

    static void Resolve(PhysicsBody A, PhysicsBody B)
    {
        if (!Collide(A, B, out Vector3 n, out float pen)) return;
        if (n.sqrMagnitude < 1e-12f) n = Vector3.up;

        float invA = A.InvMass, invB = B.InvMass;

        Vector3 vRel = B.velocity - A.velocity;
        float vN = Vector3.Dot(vRel, n);

        if (vN < 0f)
        {
            float e = RestitutionDefault;
            float j = -(1f + e) * vN / (invA + invB);
            Vector3 J = j * n;

            if (invA > 0f) A.velocity -= J * invA;
            if (invB > 0f) B.velocity += J * invB;

            float mu = FrictionDefault;

            Vector3 vt = vRel - vN * n;
            float vt2 = vt.sqrMagnitude;

            if (vt2 > 1e-10f)
            {
                Vector3 t = vt * (1f / Mathf.Sqrt(vt2));
                float jt = -Vector3.Dot(vRel, t) / (invA + invB);
                float maxJt = mu * j;
                jt = Mathf.Clamp(jt, -maxJt, maxJt);

                Vector3 Jt = jt * t;
                if (invA > 0f) A.velocity -= Jt * invA;
                if (invB > 0f) B.velocity += Jt * invB;
            }
        }

        float p = Mathf.Max(pen - Slop, 0f);
        if (p <= 0f) return;

        Vector3 corr = (p / (invA + invB)) * Percent * n;
        if (invA > 0f) A.transform.position -= corr * invA;
        if (invB > 0f) B.transform.position += corr * invB;
    }

    static bool Collide(PhysicsBody A, PhysicsBody B, out Vector3 n, out float pen)
    {
        n = Vector3.up; pen = 0f;

        bool asph = A.shape == PhysicsBody.Shape.Sphere;
        bool bsph = B.shape == PhysicsBody.Shape.Sphere;

        if (asph && bsph) return SphereSphere(A, B, out n, out pen);
        if (!asph && !bsph) return OBBvsOBB(A.obb, B.obb, out n, out pen);
        if (asph && !bsph) return SphereVsOBB(A.sphere, B.obb, out n, out pen);

        bool hit = SphereVsOBB(B.sphere, A.obb, out n, out pen);
        n = -n;
        return hit;
    }

    static bool SphereSphere(PhysicsBody A, PhysicsBody B, out Vector3 n, out float pen)
    {
        n = Vector3.up; pen = 0f;
        if (!A.sphere || !B.sphere) return false;

        Vector3 d = B.sphere.CenterWorld - A.sphere.CenterWorld;
        float r = A.sphere.RadiusWorld + B.sphere.RadiusWorld;

        float dsq = d.sqrMagnitude;
        if (dsq > r * r) return false;

        float dist = Mathf.Sqrt(Mathf.Max(dsq, 1e-12f));
        pen = r - dist;
        n = (dist > 1e-6f) ? d * (1f / dist) : Vector3.up;
        return true;
    }

    static bool SphereVsOBB(ScriptBounding s, ScriptOBB o, out Vector3 n, out float pen)
    {
        n = Vector3.up; pen = 0f;
        if (!s || !o) return false;

        Vector3 c = o.CenterWorld;
        Vector3 d = s.CenterWorld - c;

        Vector3 ax = o.AxisX, ay = o.AxisY, az = o.AxisZ;
        Vector3 e = o.HalfExtentsWorld;

        float dx = Mathf.Clamp(Vector3.Dot(d, ax), -e.x, e.x);
        float dy = Mathf.Clamp(Vector3.Dot(d, ay), -e.y, e.y);
        float dz = Mathf.Clamp(Vector3.Dot(d, az), -e.z, e.z);

        Vector3 closest = c + ax * dx + ay * dy + az * dz;

        Vector3 v = s.CenterWorld - closest;
        float r = s.RadiusWorld;

        float vsq = v.sqrMagnitude;
        if (vsq > r * r) return false;

        float dist = Mathf.Sqrt(Mathf.Max(vsq, 1e-12f));
        pen = r - dist;
        n = (dist > 1e-6f) ? (-v) * (1f / dist) : Vector3.up;
        return true;
    }

    static bool OBBvsOBB(ScriptOBB A, ScriptOBB B, out Vector3 bestN, out float bestPen)
    {
        bestN = Vector3.up;
        bestPen = 0f;
        if (!A || !B) return false;

        const float EPS = 1e-6f;

        Vector3 A0 = A.AxisX, A1 = A.AxisY, A2 = A.AxisZ;
        Vector3 B0 = B.AxisX, B1 = B.AxisY, B2 = B.AxisZ;

        Vector3 a = A.HalfExtentsWorld;
        Vector3 b = B.HalfExtentsWorld;

        Vector3 tW = B.CenterWorld - A.CenterWorld;
        float t0 = Vector3.Dot(tW, A0);
        float t1 = Vector3.Dot(tW, A1);
        float t2 = Vector3.Dot(tW, A2);

        float r00 = Vector3.Dot(A0, B0), r01 = Vector3.Dot(A0, B1), r02 = Vector3.Dot(A0, B2);
        float r10 = Vector3.Dot(A1, B0), r11 = Vector3.Dot(A1, B1), r12 = Vector3.Dot(A1, B2);
        float r20 = Vector3.Dot(A2, B0), r21 = Vector3.Dot(A2, B1), r22 = Vector3.Dot(A2, B2);

        float ar00 = Mathf.Abs(r00) + EPS, ar01 = Mathf.Abs(r01) + EPS, ar02 = Mathf.Abs(r02) + EPS;
        float ar10 = Mathf.Abs(r10) + EPS, ar11 = Mathf.Abs(r11) + EPS, ar12 = Mathf.Abs(r12) + EPS;
        float ar20 = Mathf.Abs(r20) + EPS, ar21 = Mathf.Abs(r21) + EPS, ar22 = Mathf.Abs(r22) + EPS;

        float minPen = float.PositiveInfinity;
        Vector3 minAxis = Vector3.up;

        bool UpdateMin(float pen, float t, Vector3 axis)
        {
            if (pen < 0f) return false;
            if (pen < minPen)
            {
                minPen = pen;
                minAxis = (t >= 0f) ? axis : -axis;
            }
            return true;
        }

        float ra, rb, pen, dist;

        ra = a.x; rb = b.x * ar00 + b.y * ar01 + b.z * ar02; pen = (ra + rb) - Mathf.Abs(t0); if (!UpdateMin(pen, t0, A0)) return false;
        ra = a.y; rb = b.x * ar10 + b.y * ar11 + b.z * ar12; pen = (ra + rb) - Mathf.Abs(t1); if (!UpdateMin(pen, t1, A1)) return false;
        ra = a.z; rb = b.x * ar20 + b.y * ar21 + b.z * ar22; pen = (ra + rb) - Mathf.Abs(t2); if (!UpdateMin(pen, t2, A2)) return false;

        float tB0 = t0 * r00 + t1 * r10 + t2 * r20;
        float tB1 = t0 * r01 + t1 * r11 + t2 * r21;
        float tB2 = t0 * r02 + t1 * r12 + t2 * r22;

        ra = a.x * ar00 + a.y * ar10 + a.z * ar20; rb = b.x; pen = (ra + rb) - Mathf.Abs(tB0); if (!UpdateMin(pen, tB0, B0)) return false;
        ra = a.x * ar01 + a.y * ar11 + a.z * ar21; rb = b.y; pen = (ra + rb) - Mathf.Abs(tB1); if (!UpdateMin(pen, tB1, B1)) return false;
        ra = a.x * ar02 + a.y * ar12 + a.z * ar22; rb = b.z; pen = (ra + rb) - Mathf.Abs(tB2); if (!UpdateMin(pen, tB2, B2)) return false;

        ra = a.y * ar20 + a.z * ar10; rb = b.y * ar02 + b.z * ar01; dist = Mathf.Abs(t2 * r10 - t1 * r20); if (dist > ra + rb) return false;
        ra = a.y * ar21 + a.z * ar11; rb = b.x * ar02 + b.z * ar00; dist = Mathf.Abs(t2 * r11 - t1 * r21); if (dist > ra + rb) return false;
        ra = a.y * ar22 + a.z * ar12; rb = b.x * ar01 + b.y * ar00; dist = Mathf.Abs(t2 * r12 - t1 * r22); if (dist > ra + rb) return false;

        ra = a.x * ar20 + a.z * ar00; rb = b.y * ar12 + b.z * ar11; dist = Mathf.Abs(t0 * r20 - t2 * r00); if (dist > ra + rb) return false;
        ra = a.x * ar21 + a.z * ar01; rb = b.x * ar12 + b.z * ar10; dist = Mathf.Abs(t0 * r21 - t2 * r01); if (dist > ra + rb) return false;
        ra = a.x * ar22 + a.z * ar02; rb = b.x * ar11 + b.y * ar10; dist = Mathf.Abs(t0 * r22 - t2 * r02); if (dist > ra + rb) return false;

        ra = a.x * ar10 + a.y * ar00; rb = b.y * ar22 + b.z * ar21; dist = Mathf.Abs(t1 * r00 - t0 * r10); if (dist > ra + rb) return false;
        ra = a.x * ar11 + a.y * ar01; rb = b.x * ar22 + b.z * ar20; dist = Mathf.Abs(t1 * r01 - t0 * r11); if (dist > ra + rb) return false;
        ra = a.x * ar12 + a.y * ar02; rb = b.x * ar21 + b.y * ar20; dist = Mathf.Abs(t1 * r02 - t0 * r12); if (dist > ra + rb) return false;

        bestN = minAxis;
        bestPen = minPen;
        return true;
    }
}

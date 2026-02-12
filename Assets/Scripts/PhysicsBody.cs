using UnityEngine;

public class PhysicsBody : MonoBehaviour
{
    public enum Shape { OBB, Sphere }
    public Shape shape = Shape.OBB;
    public bool isStatic = false;

    [HideInInspector] public Vector3 velocity;
    [HideInInspector] public ScriptOBB obb;
    [HideInInspector] public ScriptBounding sphere;

    public float InvMass => isStatic ? 0f : PhysicsWorld.InvMassDefault;
    public float Restitution => PhysicsWorld.RestitutionDefault;
    public float Friction => PhysicsWorld.FrictionDefault;
    public float LinearDamping => PhysicsWorld.LinearDampingDefault;

    void OnEnable()
    {
        obb = GetComponent<ScriptOBB>();
        sphere = GetComponent<ScriptBounding>();
        PhysicsWorld.Register(this);
    }

    void OnDisable() => PhysicsWorld.Unregister(this);
}

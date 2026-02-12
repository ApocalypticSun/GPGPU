using System.Collections.Generic;
using UnityEngine;

public sealed class Spawner : MonoBehaviour
{
    [System.Serializable]
    public struct Preset
    {
        public int spheres;
        public int cubes;
        public int cylinders;
    }

    [Header("Prefabs")]
    public GameObject cubePrefab;
    public GameObject cylinderPrefab;
    public GameObject spherePrefab;

    [Header("Spawn layout")]
    public Transform origin;
    public float laneSpacing = 6f;
    public Vector2 spawnAreaXZ = new Vector2(3f, 3f);
    public float spawnHeight = 6f;

    [Header("Start")]
    public bool spawnOnStart = true;
    public Preset startPreset;

    [Header("Presets (1–4)")]
    public Preset preset1, preset2, preset3, preset4;

    [Header("HUD")]
    public bool showHUD = true;
    public Rect hudRect = new Rect(10, 10, 520, 120);

    readonly List<GameObject> spawned = new List<GameObject>(4096);

    GUIStyle hudStyle;
    float fps;
    int aliveCached;

    void Start()
    {
        if (spawnOnStart) Spawn(startPreset);
    }

    void Update()
    {
        fps = 1f / Mathf.Max(1e-6f, Time.smoothDeltaTime);

        if (Input.GetKeyDown(KeyCode.Alpha1)) Spawn(preset1);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) Spawn(preset2);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) Spawn(preset3);
        else if (Input.GetKeyDown(KeyCode.Alpha4)) Spawn(preset4);
        else if (Input.GetKeyDown(KeyCode.C)) Clear();
    }

    void OnGUI()
{
    if (!showHUD) return;

    if (hudStyle == null)
    {
        hudStyle = new GUIStyle(GUI.skin.label);
        hudStyle.fontSize = 22;
    }

    GUILayout.BeginArea(hudRect, GUI.skin.box);
    GUILayout.Label($"Spawned: {aliveCached}", hudStyle);
    GUILayout.Label($"FPS: {fps:0.0}", hudStyle);
    GUILayout.Label("Keys: 1–4 spawn | C for clear", hudStyle);
    GUILayout.EndArea();
}


    public void Spawn(Preset p)
    {
        Clear();

        Vector3 o = origin ? origin.position : Vector3.zero;

        SpawnLane(cubePrefab, p.cubes, o + Vector3.left * laneSpacing);
        SpawnLane(cylinderPrefab, p.cylinders, o);
        SpawnLane(spherePrefab, p.spheres, o + Vector3.right * laneSpacing);

        aliveCached = spawned.Count;
    }

    void SpawnLane(GameObject prefab, int count, Vector3 center)
    {
        if (!prefab || count <= 0) return;

        for (int i = 0; i < count; i++)
        {
            Vector3 pos = center + new Vector3(
                Random.Range(-spawnAreaXZ.x, spawnAreaXZ.x),
                spawnHeight + Random.Range(0f, 2f),
                Random.Range(-spawnAreaXZ.y, spawnAreaXZ.y)
            );

            spawned.Add(Instantiate(prefab, pos, Random.rotation));
        }
    }

    void Clear()
    {
        for (int i = spawned.Count - 1; i >= 0; i--)
            if (spawned[i]) Destroy(spawned[i]);

        spawned.Clear();
        aliveCached = 0;
    }
}

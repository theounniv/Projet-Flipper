using System.Collections.Generic;
using UnityEngine;

// A lightweight 3D snowfall built from animated quads. It deliberately avoids
// Unity's optional Particle System package and has no colliders or physics.
public sealed class Snowfall3D : MonoBehaviour
{
    readonly List<Transform> flakes = new List<Transform>();
    readonly List<float> speeds = new List<float>();

    public static void Install(Camera gameCamera)
    {
        if (gameCamera == null || FindAnyObjectByType<Snowfall3D>() != null) return;
        var host = new GameObject("Neige 3D - chute légère");
        host.AddComponent<Snowfall3D>();
    }

    void Awake()
    {
        Shader shader = Shader.Find("Unlit/Transparent");
        if (shader == null) return;
        var material = new Material(shader) { name = "Flocons de neige", color = new Color(.92f, .98f, 1f, .78f), renderQueue = 3100 };
        if (material.HasProperty("_Cull")) material.SetInt("_Cull", 0);
        var random = new System.Random(81);
        for (int i = 0; i < 92; i++)
        {
            var flake = GameObject.CreatePrimitive(PrimitiveType.Quad);
            flake.name = "Flocon décoratif";
            flake.transform.SetParent(transform, false);
            ResetFlake(flake.transform, random, true);
            float size = .035f + (float)random.NextDouble() * .075f;
            flake.transform.localScale = new Vector3(size, size, 1);
            flake.transform.localRotation = Quaternion.Euler(-90, 0, (float)random.NextDouble() * 360f);
            Destroy(flake.GetComponent<Collider>());
            flake.GetComponent<Renderer>().sharedMaterial = material;
            flakes.Add(flake.transform);
            speeds.Add(.70f + (float)random.NextDouble() * .70f);
        }
    }

    void Update()
    {
        for (int i = 0; i < flakes.Count; i++)
        {
            Transform flake = flakes[i];
            Vector3 position = flake.localPosition;
            position.y -= speeds[i] * Time.deltaTime;
            position.x += Mathf.Sin(Time.time * .7f + i) * .0018f;
            if (position.y < .22f)
            {
                position.y = 6.2f + Mathf.Repeat(i * .31f, 3.7f);
                position.x = Mathf.Repeat(i * 1.73f, 11.1f) - 5.55f;
                position.z = Mathf.Repeat(i * 2.41f, 18.2f) - 9.1f;
            }
            flake.localPosition = position;
        }
    }

    static void ResetFlake(Transform flake, System.Random random, bool initial)
    {
        float height = initial ? .25f + (float)random.NextDouble() * 9.4f : 8f;
        flake.localPosition = new Vector3(
            -5.55f + (float)random.NextDouble() * 11.1f,
            height,
            -9.1f + (float)random.NextDouble() * 18.2f);
    }
}

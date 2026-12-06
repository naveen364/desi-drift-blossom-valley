using System.Collections.Generic;
using UnityEngine;
using DesiDrift.Nitro;

namespace DesiDrift.Racing
{
    public class TrackBuilder : MonoBehaviour
    {
        [Header("Source")]
        [SerializeField] private SplineTrack spline;
        [SerializeField] private TrackInfo trackInfo;

        [Header("Prefabs - assign swap-ready prefabs, primitives are used as fallback")]
        [SerializeField] private GameObject guardrailPrefab;
        [SerializeField] private GameObject nitroPadPrefab;
        [SerializeField] private GameObject rampPrefab;
        [SerializeField] private GameObject checkpointPrefab;
        [SerializeField] private GameObject shortcutGatePrefab;
        [SerializeField] private Material roadMaterial;
        [SerializeField] private Material guardrailMaterial;

        [Header("Build settings")]
        [SerializeField] private float guardrailHeight = 1.1f;
        [SerializeField] private float guardrailSpacing = 6f;
        [SerializeField] private float roadSegmentLength = 10f;

        public GameObject BuiltRoot { get; private set; }
        public List<GameObject> NitroPads { get; } = new List<GameObject>();
        public List<GameObject> Ramps { get; } = new List<GameObject>();
        public List<GameObject> Guardrails { get; } = new List<GameObject>();
        public List<GameObject> Checkpoints { get; } = new List<GameObject>();

        private void Awake() { if (spline == null) spline = GetComponent<SplineTrack>(); }

        public void Build(TrackInfo info, SplineTrack sourceSpline)
        {
            trackInfo = info;
            spline = sourceSpline;
            Clear();
            if (spline == null || spline.TotalLength <= 0f) { Debug.LogWarning("[TrackBuilder] No spline or zero length, cannot build."); return; }
            BuiltRoot = new GameObject("Track_" + info.trackId);
            BuiltRoot.transform.SetParent(transform, false);
            BuildRoad();
            BuildGuardrails();
            BuildNitroPads(info.nitroPadCount);
            BuildRamps(info.rampCount);
            BuildCheckpoints();
            BuildShortcuts(info.shortcutCount);
            Debug.Log($"[TrackBuilder] Built {info.displayName}: {NitroPads.Count} pads, {Ramps.Count} ramps, {Guardrails.Count} guardrail posts, {Checkpoints.Count} checkpoints.");
        }

        public void Clear()
        {
            if (BuiltRoot != null) Destroy(BuiltRoot);
            NitroPads.Clear(); Ramps.Clear(); Guardrails.Clear(); Checkpoints.Clear();
        }

        private GameObject MakeBox(string name, Vector3 pos, Vector3 scale, Color color, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var rend = go.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material = guardrailMaterial != null && name.Contains("Guard") ? guardrailMaterial : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                rend.material.color = color;
            }
            return go;
        }

        private void BuildRoad()
        {
            int segments = Mathf.Max(1, Mathf.RoundToInt(spline.TotalLength / roadSegmentLength));
            var road = new GameObject("Road");
            road.transform.SetParent(BuiltRoot.transform, false);
            var meshFilter = road.AddComponent<MeshFilter>();
            var meshRenderer = road.AddComponent<MeshRenderer>();
            meshRenderer.material = roadMaterial != null ? roadMaterial : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (meshRenderer.material != null) meshRenderer.material.color = new Color(0.18f, 0.18f, 0.22f);
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();
            float half = spline.TrackWidth * 0.5f;
            for (int i = 0; i <= segments; i++)
            {
                float d = (i / (float)segments) * spline.TotalLength;
                var centre = spline.GetPointAtDistance(d);
                var tangent = spline.GetTangentAtDistance(d);
                var right = Vector3.Cross(Vector3.up, tangent).normalized;
                verts.Add(centre - right * half);
                verts.Add(centre + right * half);
                uvs.Add(new Vector2(0f, d / 10f));
                uvs.Add(new Vector2(1f, d / 10f));
                if (i > 0)
                {
                    int baseIdx = (i - 1) * 2;
                    tris.Add(baseIdx); tris.Add(baseIdx + 1); tris.Add(baseIdx + 2);
                    tris.Add(baseIdx + 1); tris.Add(baseIdx + 3); tris.Add(baseIdx + 2);
                }
            }
            var mesh = new Mesh { name = "RoadMesh" };
            mesh.vertices = verts.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.uv = uvs.ToArray();
            mesh.RecalculateNormals();
            meshFilter.sharedMesh = mesh;
            var collider = road.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
        }

        private void BuildGuardrails()
        {
            float half = spline.TrackWidth * 0.5f + 0.6f;
            int count = Mathf.Max(1, Mathf.RoundToInt(spline.TotalLength / guardrailSpacing));
            for (int i = 0; i < count; i++)
            {
                float d = (i / (float)count) * spline.TotalLength;
                var centre = spline.GetPointAtDistance(d);
                var tangent = spline.GetTangentAtDistance(d);
                var right = Vector3.Cross(Vector3.up, tangent).normalized;
                foreach (float side in new[] { -1f, 1f })
                {
                    var pos = centre + right * half * side;
                    var post = guardrailPrefab != null ? Instantiate(guardrailPrefab, pos, Quaternion.LookRotation(tangent), BuiltRoot.transform) : MakeBox($"Guardrail_{i}_{(side < 0 ? "L" : "R")}", pos + Vector3.up * guardrailHeight * 0.5f, new Vector3(0.25f, guardrailHeight, guardrailSpacing * 0.9f), new Color(0.95f, 0.6f, 0.1f), BuiltRoot.transform);
                    post.name = $"Guardrail_{i}_{(side < 0 ? "L" : "R")}";
                    Guardrails.Add(post);
                }
            }
        }

        private void BuildNitroPads(int count)
        {
            for (int i = 0; i < count; i++)
            {
                float d = spline.TotalLength * (i + 0.5f) / count;
                var centre = spline.GetPointAtDistance(d);
                var tangent = spline.GetTangentAtDistance(d);
                var pad = nitroPadPrefab != null ? Instantiate(nitroPadPrefab, centre + Vector3.up * 0.05f, Quaternion.LookRotation(tangent), BuiltRoot.transform) : MakeBox($"NitroPad_{i}", centre + Vector3.up * 0.05f, new Vector3(4f, 0.1f, 3f), new Color(0.1f, 0.7f, 1f), BuiltRoot.transform);
                pad.name = $"NitroPad_{i}";
                var trigger = pad.GetComponent<Collider>();
                if (trigger == null) trigger = pad.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                var padScript = pad.GetComponent<NitroPad>();
                if (padScript == null) padScript = pad.AddComponent<NitroPad>();
                padScript.nitroAmount = 35f;
                NitroPads.Add(pad);
            }
        }

        private void BuildRamps(int count)
        {
            for (int i = 0; i < count; i++)
            {
                float d = spline.TotalLength * (i + 1f) / (count + 1f);
                var centre = spline.GetPointAtDistance(d);
                var tangent = spline.GetTangentAtDistance(d);
                var ramp = rampPrefab != null ? Instantiate(rampPrefab, centre, Quaternion.LookRotation(tangent), BuiltRoot.transform) : MakeBox($"Ramp_{i}", centre + Vector3.up * 0.5f, new Vector3(5f, 1f, 7f), new Color(0.95f, 0.45f, 0.1f), BuiltRoot.transform);
                ramp.name = $"Ramp_{i}";
                ramp.transform.rotation = Quaternion.LookRotation(tangent) * Quaternion.Euler(-18f, 0f, 0f);
                Ramps.Add(ramp);
            }
        }

        private void BuildCheckpoints()
        {
            foreach (var cp in spline.Checkpoints)
            {
                var go = checkpointPrefab != null ? Instantiate(checkpointPrefab, cp.position, Quaternion.LookRotation(cp.forward), BuiltRoot.transform) : new GameObject($"Checkpoint_{cp.index}");
                go.name = $"Checkpoint_{cp.index}";
                if (checkpointPrefab == null) go.transform.SetParent(BuiltRoot.transform, false);
                go.transform.position = cp.position;
                var trigger = go.GetComponent<Collider>();
                if (trigger == null) { var sphere = go.AddComponent<SphereCollider>(); sphere.radius = cp.radius; sphere.isTrigger = true; }
                else trigger.isTrigger = true;
                Checkpoints.Add(go);
            }
        }

        private void BuildShortcuts(int count)
        {
            for (int i = 0; i < count; i++)
            {
                float d = spline.TotalLength * (i + 0.75f) / (count + 1f);
                var centre = spline.GetPointAtDistance(d);
                var tangent = spline.GetTangentAtDistance(d);
                var right = Vector3.Cross(Vector3.up, tangent).normalized;
                var gatePos = centre + right * (spline.TrackWidth * 0.5f + 6f);
                var gate = shortcutGatePrefab != null ? Instantiate(shortcutGatePrefab, gatePos, Quaternion.LookRotation(tangent), BuiltRoot.transform) : MakeBox($"Shortcut_{i}", gatePos + Vector3.up * 2f, new Vector3(0.3f, 4f, 5f), new Color(0.2f, 0.9f, 0.4f), BuiltRoot.transform);
                gate.name = $"Shortcut_{i}";
            }
        }
    }

    // INTEGRATION FIX: the Racing NitroPad class and INitroReceiver interface
    // that used to live here are deleted. Canonical NitroPad is
    // DesiDrift.Nitro.NitroPad (Scripts/Nitro/NitroPad.cs), brought in via the
    // using above. It fills NitroSystem directly (+35 nitro, small speed
    // boost, 3s cooldown, emissive ready/cooling colour) instead of going
    // through INitroReceiver, which no car implemented. No other file used
    // INitroReceiver.
}

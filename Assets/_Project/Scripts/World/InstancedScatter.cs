using System.Collections.Generic;
using UnityEngine;

namespace DesiDrift.World
{
    public enum ScatterKind { Pine, Deodar, TeaBush, CherryTree, Rock }

    [System.Serializable]
    public class ScatterEntry
    {
        public ScatterKind kind;
        public Mesh mesh;
        public Material material;
        public int count = 200;
        public Vector2 scaleRange = new Vector2(0.8f, 1.6f);
        public float minSpacing = 4f;
    }

    public class InstancedScatter : MonoBehaviour
    {
        [Header("Area")]
        [SerializeField] private Vector2 areaSize = new Vector2(1800f, 1800f);
        [SerializeField] private Vector3 areaCentre;
        [SerializeField] private int seed = 12345;
        [SerializeField] private LayerMask terrainMask = ~0;
        [SerializeField] private float groundOffset = -0.2f;

        [Header("Entries - one draw call per kind via GPU instancing")]
        [SerializeField] private List<ScatterEntry> entries = new List<ScatterEntry>();

        [Header("LOD")]
        [SerializeField] private bool createLodGroups = true;
        [SerializeField] private Mesh lodLowMesh;
        [SerializeField] private float lodCullDistance = 220f;

        private readonly Dictionary<ScatterKind, List<Matrix4x4>> _matricesByKind = new Dictionary<ScatterKind, List<Matrix4x4>>();
        private readonly List<Vector3> _placedPositions = new List<Vector3>();

        private void Awake()
        {
            if (entries.Count == 0) BuildFallbackEntries();
        }

        private void BuildFallbackEntries()
        {
            entries.Add(new ScatterEntry { kind = ScatterKind.Pine, count = 300, minSpacing = 6f });
            entries.Add(new ScatterEntry { kind = ScatterKind.TeaBush, count = 400, minSpacing = 2f, scaleRange = new Vector2(0.6f, 1f) });
            entries.Add(new ScatterEntry { kind = ScatterKind.CherryTree, count = 120, minSpacing = 8f });
        }

        private void Start() => ScatterAll();

        public void ScatterAll()
        {
            Random.InitState(seed);
            _matricesByKind.Clear();
            _placedPositions.Clear();
            foreach (var entry in entries)
            {
                if (entry.mesh == null || entry.material == null) continue;
                entry.material.enableInstancing = true;
                var list = new List<Matrix4x4>();
                int placed = 0;
                int attempts = 0;
                while (placed < entry.count && attempts < entry.count * 12)
                {
                    attempts++;
                    Vector3 pos = areaCentre + new Vector3(Random.Range(-areaSize.x / 2f, areaSize.x / 2f), 0f, Random.Range(-areaSize.y / 2f, areaSize.y / 2f));
                    if (!IsSpaced(pos, entry.minSpacing)) continue;
                    if (Physics.Raycast(pos + Vector3.up * 200f, Vector3.down, out var hit, 400f, terrainMask))
                        pos.y = hit.point.y + groundOffset;
                    else
                        pos.y = 0f;
                    float scale = Random.Range(entry.scaleRange.x, entry.scaleRange.y);
                    var rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                    list.Add(Matrix4x4.TRS(pos, rot, Vector3.one * scale));
                    _placedPositions.Add(pos);
                    placed++;
                }
                _matricesByKind[entry.kind] = list;
            }
        }

        private bool IsSpaced(Vector3 pos, float minSpacing)
        {
            foreach (var p in _placedPositions)
                if (Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(pos.x, 0f, pos.z)) < minSpacing) return false;
            return true;
        }

        private void Update()
        {
            foreach (var entry in entries)
            {
                if (entry.mesh == null || entry.material == null) continue;
                if (!_matricesByKind.TryGetValue(entry.kind, out var list) || list.Count == 0) continue;
                for (int i = 0; i < list.Count; i += 1023)
                {
                    int batch = Mathf.Min(1023, list.Count - i);
                    var slice = list.GetRange(i, batch).ToArray();
                    Graphics.DrawMeshInstanced(entry.mesh, 0, entry.material, slice, batch);
                }
            }
        }

        public static LODGroup SetupLodGroup(GameObject go, Mesh highMesh, Mesh lowMesh, Material material, float highToLowDistance = 60f, float cullDistance = 220f)
        {
            var lodGroup = go.GetComponent<LODGroup>();
            if (lodGroup == null) lodGroup = go.AddComponent<LODGroup>();
            var high = go.GetComponent<MeshFilter>();
            if (high == null) high = go.AddComponent<MeshFilter>();
            high.sharedMesh = highMesh;
            var rend = go.GetComponent<MeshRenderer>();
            if (rend == null) rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = material;
            var lowGo = new GameObject("LOD_Low");
            lowGo.transform.SetParent(go.transform, false);
            var lowFilter = lowGo.AddComponent<MeshFilter>();
            lowFilter.sharedMesh = lowMesh;
            var lowRend = lowGo.AddComponent<MeshRenderer>();
            lowRend.sharedMaterial = material;
            var lods = new LOD[2];
            lods[0] = new LOD(0.6f, new Renderer[] { rend });
            lods[1] = new LOD(0.15f, new Renderer[] { lowRend });
            lodGroup.SetLODs(lods);
            lodGroup.fadeMode = LODFadeMode.CrossFade;
            lodGroup.animateCrossFading = true;
            return lodGroup;
        }

        public int TotalPlaced
        {
            get { int total = 0; foreach (var kv in _matricesByKind) total += kv.Value.Count; return total; }
        }
    }
}

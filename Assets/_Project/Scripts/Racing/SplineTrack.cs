using System;
using System.Collections.Generic;
using UnityEngine;

namespace DesiDrift.Racing
{
    [Serializable]
    public class Checkpoint
    {
        public int index;
        public Vector3 position;
        public Vector3 forward;
        public float distanceAlongTrack;
        public float radius = 12f;
    }

    public class SplineTrack : MonoBehaviour
    {
        [Header("Spline")]
        [SerializeField] private List<Transform> controlPoints = new List<Transform>();
        [SerializeField] private bool isClosedLoop = true;
        [SerializeField] private int samplesPerSegment = 20;
        [SerializeField] private float trackWidth = 14f;

        [Header("Checkpoints")]
        [SerializeField] private int checkpointCount = 12;
        [SerializeField] private float checkpointRadius = 12f;

        public IReadOnlyList<Transform> ControlPoints => controlPoints;
        public bool IsClosedLoop => isClosedLoop;
        public float TrackWidth => trackWidth;
        public float TotalLength { get; private set; }
        public IReadOnlyList<Checkpoint> Checkpoints => _checkpoints;
        public IReadOnlyList<Vector3> SampledPoints => _sampledPoints;

        private readonly List<Vector3> _sampledPoints = new List<Vector3>();
        private readonly List<float> _cumulativeLengths = new List<float>();
        private readonly List<Checkpoint> _checkpoints = new List<Checkpoint>();

        private void Awake() => Rebuild();

        public void SetControlPoints(List<Transform> points) { controlPoints = points; Rebuild(); }

        public void Rebuild()
        {
            _sampledPoints.Clear();
            _cumulativeLengths.Clear();
            _checkpoints.Clear();
            if (controlPoints.Count < 4) { TotalLength = 0f; return; }
            int segmentCount = isClosedLoop ? controlPoints.Count : controlPoints.Count - 3;
            for (int seg = 0; seg < segmentCount; seg++)
            {
                var p0 = controlPoints[Mod(seg - 1)].position;
                var p1 = controlPoints[Mod(seg)].position;
                var p2 = controlPoints[Mod(seg + 1)].position;
                var p3 = controlPoints[Mod(seg + 2)].position;
                for (int i = 0; i < samplesPerSegment; i++)
                {
                    float t = i / (float)samplesPerSegment;
                    _sampledPoints.Add(CatmullRom(p0, p1, p2, p3, t));
                }
            }
            if (!isClosedLoop) _sampledPoints.Add(controlPoints[controlPoints.Count - 1].position);
            float total = 0f;
            _cumulativeLengths.Add(0f);
            for (int i = 1; i < _sampledPoints.Count; i++)
            {
                total += Vector3.Distance(_sampledPoints[i - 1], _sampledPoints[i]);
                _cumulativeLengths.Add(total);
            }
            if (isClosedLoop && _sampledPoints.Count > 1)
            {
                total += Vector3.Distance(_sampledPoints[_sampledPoints.Count - 1], _sampledPoints[0]);
            }
            TotalLength = total;
            BuildCheckpoints();
        }

        private int Mod(int i)
        {
            int n = controlPoints.Count;
            if (isClosedLoop) return ((i % n) + n) % n;
            return Mathf.Clamp(i, 0, n - 1);
        }

        public static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private void BuildCheckpoints()
        {
            if (_sampledPoints.Count == 0 || TotalLength <= 0f) return;
            for (int i = 0; i < checkpointCount; i++)
            {
                float d = (i / (float)checkpointCount) * TotalLength;
                var pos = GetPointAtDistance(d);
                var fwd = GetTangentAtDistance(d);
                _checkpoints.Add(new Checkpoint { index = i, position = pos, forward = fwd, distanceAlongTrack = d, radius = checkpointRadius });
            }
        }

        public Vector3 GetPointAtDistance(float distance)
        {
            if (_sampledPoints.Count == 0) return transform.position;
            if (isClosedLoop) distance = Mathf.Repeat(distance, TotalLength);
            else distance = Mathf.Clamp(distance, 0f, TotalLength);
            int idx = 0;
            for (int i = 0; i < _cumulativeLengths.Count; i++) { if (_cumulativeLengths[i] <= distance) idx = i; else break; }
            int next = Mathf.Min(idx + 1, _sampledPoints.Count - 1);
            float segLen = _cumulativeLengths[next] - _cumulativeLengths[idx];
            float t = segLen > 0.001f ? (distance - _cumulativeLengths[idx]) / segLen : 0f;
            return Vector3.Lerp(_sampledPoints[idx], _sampledPoints[next], t);
        }

        public Vector3 GetTangentAtDistance(float distance)
        {
            var a = GetPointAtDistance(distance);
            var b = GetPointAtDistance(distance + 2f);
            var dir = b - a;
            return dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
        }

        public float GetClosestDistance(Vector3 worldPos)
        {
            if (_sampledPoints.Count == 0) return 0f;
            float best = float.MaxValue;
            int bestIdx = 0;
            for (int i = 0; i < _sampledPoints.Count; i++)
            {
                float d = Vector3.SqrMagnitude(_sampledPoints[i] - worldPos);
                if (d < best) { best = d; bestIdx = i; }
            }
            float baseDist = _cumulativeLengths[bestIdx];
            int next = (bestIdx + 1) % _sampledPoints.Count;
            if (next < _cumulativeLengths.Count && isClosedLoop || next < _sampledPoints.Count)
            {
                Vector3 segA = _sampledPoints[bestIdx];
                Vector3 segB = _sampledPoints[next];
                float segLen = Vector3.Distance(segA, segB);
                if (segLen > 0.001f)
                {
                    float proj = Mathf.Clamp01(Vector3.Dot(worldPos - segA, (segB - segA).normalized) / segLen);
                    baseDist += proj * segLen;
                }
            }
            return isClosedLoop ? Mathf.Repeat(baseDist, TotalLength) : Mathf.Clamp(baseDist, 0f, TotalLength);
        }

        public float GetLateralOffset(Vector3 worldPos)
        {
            float d = GetClosestDistance(worldPos);
            var centre = GetPointAtDistance(d);
            var tangent = GetTangentAtDistance(d);
            var right = Vector3.Cross(Vector3.up, tangent).normalized;
            return Vector3.Dot(worldPos - centre, right);
        }

        public bool IsOffTrack(Vector3 worldPos) => Mathf.Abs(GetLateralOffset(worldPos)) > trackWidth * 0.5f + 2f;

        public Vector2 GetMinimapPosition(Vector3 worldPos, Vector2 mapSize)
        {
            if (_sampledPoints.Count == 0) return Vector2.zero;
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var p in _sampledPoints)
            {
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z);
            }
            float nx = (worldPos.x - minX) / Mathf.Max(0.01f, maxX - minX);
            float nz = (worldPos.z - minZ) / Mathf.Max(0.01f, maxZ - minZ);
            return new Vector2(nx * mapSize.x, (1f - nz) * mapSize.y);
        }

        public List<Vector2> GetMinimapPath(Vector2 mapSize, int step = 4)
        {
            var path = new List<Vector2>();
            for (int i = 0; i < _sampledPoints.Count; i += step) path.Add(GetMinimapPosition(_sampledPoints[i], mapSize));
            return path;
        }

        public float EstimatedLapTimeSeconds(float averageSpeedKmh)
        {
            if (averageSpeedKmh <= 1f || TotalLength <= 0f) return 0f;
            return TotalLength / (averageSpeedKmh / 3.6f);
        }

        private void OnDrawGizmos()
        {
            if (controlPoints == null) return;
            Gizmos.color = Color.magenta;
            foreach (var p in controlPoints) if (p != null) Gizmos.DrawSphere(p.position, 1.5f);
            if (_sampledPoints.Count > 1)
            {
                Gizmos.color = Color.cyan;
                for (int i = 0; i < _sampledPoints.Count - 1; i++) Gizmos.DrawLine(_sampledPoints[i], _sampledPoints[i + 1]);
            }
        }
    }
}

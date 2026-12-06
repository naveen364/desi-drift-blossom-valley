using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DesiDrift.Racing
{
    public class MinimapSystem : MonoBehaviour
    {
        [Header("Track")]
        [SerializeField] private SplineTrack track;
        [SerializeField] private RectTransform mapRect;
        [SerializeField] private RawImage mapBackground;
        [SerializeField] private int pathTextureWidth = 256;
        [SerializeField] private int pathTextureHeight = 256;
        [SerializeField] private Color pathColor = new Color(1f, 0.75f, 0.2f);
        [SerializeField] private Color backgroundColor = new Color(0.05f, 0.08f, 0.18f, 0.75f);

        [Header("Markers")]
        [SerializeField] private RectTransform playerMarker;
        [SerializeField] private GameObject rivalMarkerPrefab;
        [SerializeField] private Transform playerCar;
        [SerializeField] private List<Transform> rivalCars = new List<Transform>();
        [SerializeField] private float markerRotationOffset;

        private Texture2D _pathTexture;
        private readonly List<RectTransform> _rivalMarkers = new List<RectTransform>();
        private Vector2 _mapSize = new Vector2(256f, 256f);

        private void Awake()
        {
            if (track == null) track = FindObjectOfType<SplineTrack>();
            if (mapRect != null) _mapSize = mapRect.rect.size;
        }

        private void Start()
        {
            BuildPathTexture();
            foreach (var rival in rivalCars) AddRivalMarker(rival);
        }

        public void SetTrack(SplineTrack splineTrack)
        {
            track = splineTrack;
            BuildPathTexture();
        }

        public void SetPlayer(Transform player) => playerCar = player;

        public void AddRivalMarker(Transform rival)
        {
            if (rivalMarkerPrefab == null || mapRect == null) return;
            var go = Instantiate(rivalMarkerPrefab, mapRect);
            var rect = go.GetComponent<RectTransform>();
            if (rect != null) _rivalMarkers.Add(rect);
            if (rival != null && !rivalCars.Contains(rival)) rivalCars.Add(rival);
        }

        private void BuildPathTexture()
        {
            if (track == null || track.SampledPoints.Count < 2) return;
            _pathTexture = new Texture2D(pathTextureWidth, pathTextureHeight, TextureFormat.RGBA32, false);
            var pixels = new Color32[pathTextureWidth * pathTextureHeight];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = backgroundColor;
            _pathTexture.SetPixels32(pixels);
            var path = track.GetMinimapPath(new Vector2(pathTextureWidth, pathTextureHeight), 2);
            foreach (var p in path)
            {
                for (int dx = -3; dx <= 3; dx++)
                    for (int dy = -3; dy <= 3; dy++)
                    {
                        int x = Mathf.Clamp(Mathf.RoundToInt(p.x) + dx, 0, pathTextureWidth - 1);
                        int y = Mathf.Clamp(Mathf.RoundToInt(p.y) + dy, 0, pathTextureHeight - 1);
                        _pathTexture.SetPixel(x, y, pathColor);
                    }
            }
            _pathTexture.Apply();
            if (mapBackground != null) mapBackground.texture = _pathTexture;
        }

        private void Update()
        {
            if (track == null || mapRect == null) return;
            _mapSize = mapRect.rect.size;
            if (_mapSize.x <= 0f) _mapSize = new Vector2(256f, 256f);
            UpdateMarker(playerMarker, playerCar, true);
            for (int i = 0; i < _rivalMarkers.Count && i < rivalCars.Count; i++)
                UpdateMarker(_rivalMarkers[i], rivalCars[i], false);
        }

        private void UpdateMarker(RectTransform marker, Transform car, bool isPlayer)
        {
            if (marker == null || car == null) return;
            var pos = track.GetMinimapPosition(car.position, _mapSize);
            marker.anchoredPosition = new Vector2(pos.x - _mapSize.x * 0.5f, pos.y - _mapSize.y * 0.5f);
            if (isPlayer)
            {
                float heading = car.eulerAngles.y;
                marker.rotation = Quaternion.Euler(0f, 0f, -heading + markerRotationOffset);
            }
        }

        public Vector2 WorldToMapPosition(Vector3 worldPos)
        {
            if (track == null) return Vector2.zero;
            return track.GetMinimapPosition(worldPos, _mapSize);
        }
    }
}

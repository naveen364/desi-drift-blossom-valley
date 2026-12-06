using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DesiDrift.Cars;
using DesiDrift.Core;
using DesiDrift.Data;
using DesiDrift.Services;

namespace DesiDrift.Garage
{
    /// <summary>
    /// Module 4: garage showroom. 360-degree turntable, stat display, 1-5 star
    /// upgrades, paint/wrap/rim/decal/neon controls, car select and buy.
    /// Wire the serialized UI fields in the Garage scene; every button calls
    /// one of the public methods below, so the scene works without code changes.
    /// </summary>
    public class GarageManager : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private CarDatabase carDatabase;
        [SerializeField] private CarUnlockSystem unlockSystem;
        [SerializeField] private CarCustomization customization;

        [Header("Showroom")]
        [SerializeField] private Transform turntable;
        [SerializeField] private Transform carSpawnPoint;
        [SerializeField] private float autoRotateSpeed = 12f;
        [SerializeField] private float dragRotateSpeed = 0.4f;
        [SerializeField] private bool autoRotate = true;

        [Header("UI - Info")]
        [SerializeField] private TextMeshProUGUI carNameText;
        [SerializeField] private TextMeshProUGUI carClassText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private TextMeshProUGUI priceText;
        [SerializeField] private TextMeshProUGUI starsText;
        [SerializeField] private TextMeshProUGUI coinsText;
        [SerializeField] private TextMeshProUGUI tokensText;

        [Header("UI - Stats (0-1 sliders)")]
        [SerializeField] private Slider topSpeedSlider;
        [SerializeField] private Slider accelerationSlider;
        [SerializeField] private Slider handlingSlider;
        [SerializeField] private Slider nitroSlider;
        [SerializeField] private TextMeshProUGUI topSpeedValueText;
        [SerializeField] private TextMeshProUGUI powerRatingText;

        [Header("UI - Buttons")]
        [SerializeField] private Button selectButton;
        [SerializeField] private Button buyCoinsButton;
        [SerializeField] private Button buyTokensButton;
        [SerializeField] private Button buyBlueprintsButton;
        [SerializeField] private Button upgradeSpeedButton;
        [SerializeField] private Button upgradeAccelButton;
        [SerializeField] private Button upgradeHandlingButton;
        [SerializeField] private Button upgradeNitroButton;
        [SerializeField] private Button previousCarButton;
        [SerializeField] private Button nextCarButton;

        [Header("Upgrades")]
        [SerializeField] private List<UpgradeData> upgradeCatalog = new List<UpgradeData>();

        private List<CarData> _cars = new List<CarData>();
        private int _currentIndex;
        private GameObject _currentCarInstance;
        private bool _dragging;
        private float _lastDragX;

        public CarData CurrentCar => _cars.Count == 0 ? null : _cars[_currentIndex];
        public int CurrentIndex => _currentIndex;

        private void Awake()
        {
            if (carDatabase == null) carDatabase = ScriptableObject.CreateInstance<CarDatabase>();
            if (unlockSystem == null) unlockSystem = GetComponent<CarUnlockSystem>() ?? gameObject.AddComponent<CarUnlockSystem>();
            if (customization == null) customization = GetComponent<CarCustomization>() ?? gameObject.AddComponent<CarCustomization>();
            unlockSystem.SetDatabase(carDatabase);
        }

        private void Start()
        {
            _cars = new List<CarData>(carDatabase.AllCars);
            if (_cars.Count == 0) { Debug.LogError("[Garage] CarDatabase is empty."); return; }
            string selected = null;
            if (ServiceLocator.TryGet<ISaveService>(out var save)) selected = save.Data.selectedCarId;
            int selectedIndex = _cars.FindIndex(c => c.carId == selected);
            _currentIndex = selectedIndex >= 0 ? selectedIndex : 0;

            if (selectButton != null) selectButton.onClick.AddListener(SelectCurrentCar);
            if (buyCoinsButton != null) buyCoinsButton.onClick.AddListener(() => BuyCurrentCar(false));
            if (buyTokensButton != null) buyTokensButton.onClick.AddListener(() => BuyCurrentCar(true));
            if (buyBlueprintsButton != null) buyBlueprintsButton.onClick.AddListener(BuyCurrentCarWithBlueprints);
            if (upgradeSpeedButton != null) upgradeSpeedButton.onClick.AddListener(() => UpgradeStat(UpgradeStat.TopSpeed));
            if (upgradeAccelButton != null) upgradeAccelButton.onClick.AddListener(() => UpgradeStat(UpgradeStat.Acceleration));
            if (upgradeHandlingButton != null) upgradeHandlingButton.onClick.AddListener(() => UpgradeStat(UpgradeStat.Handling));
            if (upgradeNitroButton != null) upgradeNitroButton.onClick.AddListener(() => UpgradeStat(UpgradeStat.Nitro));
            if (previousCarButton != null) previousCarButton.onClick.AddListener(PreviousCar);
            if (nextCarButton != null) nextCarButton.onClick.AddListener(NextCar);

            ShowCar(_currentIndex);
            RefreshCurrencyUI();
        }

        private void Update()
        {
            if (turntable == null) return;
            if (autoRotate && !_dragging) turntable.Rotate(Vector3.up, autoRotateSpeed * Time.deltaTime);

            if (Input.GetMouseButtonDown(0)) { _dragging = true; _lastDragX = Input.mousePosition.x; }
            if (Input.GetMouseButtonUp(0)) _dragging = false;
            if (_dragging && Input.GetMouseButton(0))
            {
                float delta = Input.mousePosition.x - _lastDragX;
                turntable.Rotate(Vector3.up, -delta * dragRotateSpeed);
                _lastDragX = Input.mousePosition.x;
            }
            if (Input.touchCount == 1)
            {
                var touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Moved) turntable.Rotate(Vector3.up, -touch.deltaPosition.x * dragRotateSpeed);
            }
        }

        public void ShowCar(int index)
        {
            if (_cars.Count == 0) return;
            _currentIndex = Mathf.Clamp(index, 0, _cars.Count - 1);
            var car = CurrentCar;
            SpawnCar(car);
            RefreshCarUI(car);
        }

        public void NextCar() => ShowCar((_currentIndex + 1) % _cars.Count);
        public void PreviousCar() => ShowCar((_currentIndex - 1 + _cars.Count) % _cars.Count);

        public void SetAutoRotate(bool enabled) => autoRotate = enabled;

        private void SpawnCar(CarData car)
        {
            if (_currentCarInstance != null) Destroy(_currentCarInstance);
            if (car.carPrefab != null)
            {
                var spawn = carSpawnPoint != null ? carSpawnPoint : turntable;
                _currentCarInstance = Instantiate(car.carPrefab, spawn.position, spawn.rotation, turntable);
            }
            else
            {
                _currentCarInstance = CreatePlaceholderCar(car, turntable);
            }
            customization.ApplyToCar(_currentCarInstance, car.carId);
        }

        private GameObject CreatePlaceholderCar(CarData car, Transform parent)
        {
            var root = new GameObject(car.displayName);
            root.transform.SetParent(parent, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(2.0f, 0.55f, 4.2f);
            body.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            var cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cabin.name = "BodyCabin";
            cabin.transform.SetParent(root.transform, false);
            cabin.transform.localScale = new Vector3(1.7f, 0.5f, 2.0f);
            cabin.transform.localPosition = new Vector3(0f, 1.05f, -0.2f);
            var bodyMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            bodyMat.SetColor("_BaseColor", car.bodyColor);
            body.GetComponent<Renderer>().material = bodyMat;
            cabin.GetComponent<Renderer>().material = bodyMat;
            for (int i = 0; i < 4; i++)
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = "Wheel" + i;
                wheel.transform.SetParent(root.transform, false);
                wheel.transform.localScale = new Vector3(0.7f, 0.35f, 0.7f);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                float x = i % 2 == 0 ? -0.95f : 0.95f;
                float z = i < 2 ? 1.35f : -1.35f;
                wheel.transform.localPosition = new Vector3(x, 0.35f, z);
                var rim = new GameObject("Rim");
                rim.transform.SetParent(wheel.transform, false);
            }
            var decalMount = new GameObject("DecalMount");
            decalMount.transform.SetParent(root.transform, false);
            decalMount.transform.localPosition = new Vector3(0f, 0.85f, 2.12f);
            var neon = new GameObject("Neon");
            neon.transform.SetParent(root.transform, false);
            var neonStrip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            neonStrip.name = "NeonStrip";
            neonStrip.transform.SetParent(neon.transform, false);
            neonStrip.transform.localScale = new Vector3(2.1f, 0.06f, 4.3f);
            neonStrip.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            var neonLight = neon.AddComponent<Light>();
            neonLight.type = LightType.Point;
            neonLight.range = 4f;
            neonLight.intensity = 1.5f;
            neon.SetActive(false);
            return root;
        }

        private CarProgress GetProgress(string carId)
        {
            if (!ServiceLocator.TryGet<ISaveService>(out var save)) return new CarProgress { carId = carId };
            var progress = save.Data.carProgress.Find(p => p.carId == carId);
            if (progress == null)
            {
                progress = new CarProgress { carId = carId };
                save.Data.carProgress.Add(progress);
            }
            return progress;
        }

        private void RefreshCarUI(CarData car)
        {
            var progress = GetProgress(car.carId);
            var stats = CarStatsCalculator.Calculate(car, progress);
            bool owned = ServiceLocator.TryGet<IEconomyService>(out var economy) && economy.OwnsCar(car.carId);

            if (carNameText != null) carNameText.text = car.displayName;
            if (carClassText != null) carClassText.text = $"CLASS {car.carClass}";
            if (descriptionText != null) descriptionText.text = car.description;
            if (starsText != null) starsText.text = new string('★', stats.Stars) + new string('☆', Mathf.Max(0, 5 - stats.Stars));
            if (powerRatingText != null) powerRatingText.text = $"Power {stats.PowerRating:F0}";
            if (topSpeedSlider != null) topSpeedSlider.value = Mathf.Clamp01(stats.TopSpeedKmh / 320f);
            if (accelerationSlider != null) accelerationSlider.value = Mathf.Clamp01(stats.Acceleration / 10f);
            if (handlingSlider != null) handlingSlider.value = Mathf.Clamp01(stats.Handling / 10f);
            if (nitroSlider != null) nitroSlider.value = Mathf.Clamp01(stats.NitroPower / 10f);
            if (topSpeedValueText != null) topSpeedValueText.text = $"{stats.TopSpeedKmh} km/h  •  Acc {stats.Acceleration:F1}  •  Handling {stats.Handling:F1}  •  Nitro {stats.NitroPower:F1}";

            if (priceText != null)
            {
                if (owned) priceText.text = "OWNED";
                else if (car.priceCoins <= 0 && car.priceTokens <= 0) priceText.text = "FREE";
                else priceText.text = car.priceTokens > 0 && car.priceCoins > 0
                    ? $"{car.priceCoins:N0} coins or {car.priceTokens} tokens"
                    : car.priceTokens > 0 ? $"{car.priceTokens} Chai Tokens" : $"{car.priceCoins:N0} Rupee Coins";
            }

            if (selectButton != null) selectButton.gameObject.SetActive(owned);
            if (buyCoinsButton != null) buyCoinsButton.gameObject.SetActive(!owned && car.priceCoins > 0);
            if (buyTokensButton != null) buyTokensButton.gameObject.SetActive(!owned && car.priceTokens > 0);
            if (buyBlueprintsButton != null)
            {
                bool showBlueprints = !owned && car.blueprintCost > 0;
                buyBlueprintsButton.gameObject.SetActive(showBlueprints);
                if (showBlueprints)
                {
                    var label = buyBlueprintsButton.GetComponentInChildren<TextMeshProUGUI>();
                    if (label != null) label.text = $"Blueprints {unlockSystem.GetBlueprintCount(car.carId)}/{car.blueprintCost}";
                }
            }
            RefreshCurrencyUI();
        }

        private void RefreshCurrencyUI()
        {
            if (!ServiceLocator.TryGet<IEconomyService>(out var economy)) return;
            if (coinsText != null) coinsText.text = economy.Coins.ToString("N0");
            if (tokensText != null) tokensText.text = economy.ChaiTokens.ToString("N0");
        }

        public void SelectCurrentCar()
        {
            var car = CurrentCar;
            if (car == null) return;
            if (!ServiceLocator.TryGet<ISaveService>(out var save)) return;
            if (!ServiceLocator.TryGet<IEconomyService>(out var economy)) return;
            if (!economy.OwnsCar(car.carId)) return;
            save.Data.selectedCarId = car.carId;
            _ = save.SaveAsync();
            if (carNameText != null) carNameText.text = $"{car.displayName}  •  SELECTED";
            Debug.Log($"[Garage] Selected car {car.carId}");
        }

        public void BuyCurrentCar(bool useTokens)
        {
            var car = CurrentCar;
            if (car == null) return;
            var result = unlockSystem.UnlockViaShop(car.carId, useTokens);
            if (result == UnlockResult.Unlocked)
            {
                RefreshCarUI(car);
                Debug.Log($"[Garage] Bought {car.carId} with {(useTokens ? "tokens" : "coins")}");
            }
            else
            {
                Debug.LogWarning($"[Garage] Buy failed for {car.carId}: {result}");
            }
        }

        public void BuyCurrentCarWithBlueprints()
        {
            var car = CurrentCar;
            if (car == null) return;
            var result = unlockSystem.UnlockViaBlueprints(car.carId);
            if (result == UnlockResult.Unlocked) RefreshCarUI(car);
            else Debug.LogWarning($"[Garage] Blueprint unlock failed for {car.carId}: {result}");
        }

        public void UpgradeStat(UpgradeStat stat)
        {
            var car = CurrentCar;
            if (car == null) return;
            if (!ServiceLocator.TryGet<IEconomyService>(out var economy)) return;
            if (!ServiceLocator.TryGet<ISaveService>(out var save)) return;
            if (!economy.OwnsCar(car.carId)) { Debug.LogWarning("[Garage] Cannot upgrade a car you do not own."); return; }

            var progress = GetProgress(car.carId);
            if (CarStatsCalculator.IsMaxed(progress, stat)) { Debug.Log("[Garage] Stat already at max level 5."); return; }
            int currentLevel = CarStatsCalculator.LevelOf(progress, stat);
            var upgrade = upgradeCatalog.Find(u => u != null && u.stat == stat);
            int coinCost = CarStatsCalculator.UpgradeCostCoins(upgrade, currentLevel);
            int blueprintCost = CarStatsCalculator.UpgradeCostBlueprints(upgrade, currentLevel);
            if (!economy.SpendCoins(coinCost, $"upgrade_{car.carId}_{stat}")) { Debug.LogWarning("[Garage] Not enough coins to upgrade."); return; }
            if (!unlockSystem.HasBlueprints(car.carId, blueprintCost))
            {
                economy.AddCoins(coinCost, "upgrade_refund");
                Debug.LogWarning("[Garage] Not enough blueprints to upgrade.");
                return;
            }
            if (!unlockSystem.SpendBlueprints(car.carId, blueprintCost))
            {
                economy.AddCoins(coinCost, "upgrade_refund");
                Debug.LogWarning("[Garage] Not enough blueprints to upgrade.");
                return;
            }
            CarStatsCalculator.SetLevel(progress, stat, currentLevel + 1);
            _ = save.SaveAsync();
            RefreshCarUI(car);
            Debug.Log($"[Garage] {car.carId} {stat} upgraded to level {currentLevel + 1}");
        }

        // Customization passthroughs for UI buttons
        public void SetPaint(int index) { if (CurrentCar != null) customization.SetPaint(CurrentCar.carId, index, _currentCarInstance); }
        public void SetWrap(int index) { if (CurrentCar != null) customization.SetWrap(CurrentCar.carId, index, _currentCarInstance); }
        public void SetRims(int index) { if (CurrentCar != null) customization.SetRims(CurrentCar.carId, index, _currentCarInstance); }
        public void SetDecal(int index) { if (CurrentCar != null) customization.SetDecal(CurrentCar.carId, index, _currentCarInstance); }
        public void SetNeon(bool enabled) { if (CurrentCar != null) customization.SetNeon(CurrentCar.carId, enabled, 0, _currentCarInstance); }
    }
}

using Mediapipe.Unity;
using UnityEngine;
using Screen = Mediapipe.Unity.Screen;

namespace Mori.PoseDetection
{
  /// <summary>Shows the raised-arm settings gesture and guides T-pose calibration.</summary>
  public class PoseSkeletonView : MonoBehaviour
  {
    private const string CalibrationInstructions = "Extend both arms sideways and hold a T-pose for 1 second.";

    [SerializeField] private PoseDetectionRunner _runner;
    [SerializeField] private Screen _screen;
    [SerializeField] private MultiPoseLandmarkListAnnotation _annotations;
    [SerializeField] private RectTransform _settingsPanel;
    private GameObject _calibrationPrompt;
    private TMPro.TextMeshProUGUI _settingsInstructions;
    private UnityEngine.UI.Button _applyButton;

    private void OnEnable()
    {
      if (_runner == null) return;
      _runner.SourceReady += Initialize;
      _runner.SourceStopped += Clear;
      if (_settingsPanel != null) _runner.Catalog.SettingsPoseRecognized += OpenSettings;
      if (_runner.Source != null && _runner.Source.isPrepared) Initialize(_runner.Source);
    }

    private void OnDisable()
    {
      if (_runner != null)
      {
        _runner.SourceReady -= Initialize;
        _runner.SourceStopped -= Clear;
        _runner.Catalog.SettingsPoseRecognized -= OpenSettings;
      }
      Clear();
    }

    private void Initialize(ImageSource source)
    {
      if (_screen != null) _screen.Initialize(source);
      if (_annotations == null) return;
      // The sample's Annotation Layer prefab uses Transform; its drawing area needs a RectTransform.
      var layer = _annotations.transform.parent.gameObject;
      if (!layer.TryGetComponent<RectTransform>(out var rect))
      {
        rect = layer.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition3D = Vector3.zero;
        rect.sizeDelta = Vector2.zero;
      }

      if (_calibrationPrompt == null) _calibrationPrompt = CreateCalibrationPrompt(rect);
    }

    private void Clear()
    {
      if (_calibrationPrompt != null) _calibrationPrompt.SetActive(false);
      CloseSettings(apply: false);
    }

    private void LateUpdate()
    {
      if (_runner == null) return;
      var catalog = _runner.Catalog;
      bool cameraReady = _runner.Source?.isPrepared == true;
      if (_calibrationPrompt != null)
      {
        bool showPrompt = cameraReady && !catalog.IsCalibrated && !catalog.IsSettingsOpen;
        if (_calibrationPrompt.activeSelf != showPrompt) _calibrationPrompt.SetActive(showPrompt);
      }

      if (!catalog.IsSettingsOpen || _applyButton == null) return;

      bool readyToApply = catalog.HasPendingCalibration;
      string instructions = readyToApply ? "Calibration pose captured. Select Apply to save it." : CalibrationInstructions;
      if (_settingsInstructions.text != instructions) _settingsInstructions.text = instructions;
      if (_applyButton.interactable != readyToApply) _applyButton.interactable = readyToApply;
    }

    private GameObject CreateCalibrationPrompt(RectTransform layer)
    {
      string instructions = _settingsPanel != null
        ? "Raise both hands with elbows bent at 90° for 1 second to open settings"
        : CalibrationInstructions;
      return CreateLabel("CalibrationPrompt", layer, instructions,
        new Vector2(0.12f, 0.84f), new Vector2(0.88f, 0.96f), 28f).gameObject;
    }

    private void OpenSettings()
    {
      if (_applyButton == null)
      {
        var card = CreateImage("PoseSettings", _settingsPanel, new Color(0.08f, 0.1f, 0.15f),
          new Vector2(0.3f, 0.32f), new Vector2(0.7f, 0.68f));
        var rect = card.rectTransform;
        CreateLabel("Title", rect, "Pose Settings", new Vector2(0.05f, 0.69f), new Vector2(0.95f, 0.91f), 48f);
        _settingsInstructions = CreateLabel("Instructions", rect, string.Empty,
          new Vector2(0.1f, 0.42f), new Vector2(0.9f, 0.68f), 30f);
        CreateButton("Cancel", rect, new Vector2(0.1f, 0.12f), new Vector2(0.47f, 0.35f),
          new Color(0.23f, 0.27f, 0.36f), () => CloseSettings(apply: false));
        _applyButton = CreateButton("Apply", rect, new Vector2(0.53f, 0.12f), new Vector2(0.9f, 0.35f),
          new Color(0.12f, 0.34f, 0.62f), () => CloseSettings(apply: true));
      }

      _settingsInstructions.text = CalibrationInstructions;
      _applyButton.interactable = false;
      _settingsPanel.gameObject.SetActive(true);
    }

    private void CloseSettings(bool apply)
    {
      if (_settingsPanel == null || (apply && !_runner.Catalog.HasPendingCalibration)) return;
      _runner?.Catalog.CompleteCalibration(apply);
      _settingsPanel.gameObject.SetActive(false);
    }

    private static UnityEngine.UI.Image CreateImage(string name, RectTransform parent, Color color,
      Vector2 anchorMin, Vector2 anchorMax)
    {
      var image = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image))
        .GetComponent<UnityEngine.UI.Image>();
      image.color = color;
      Place(image.rectTransform, parent, anchorMin, anchorMax);
      return image;
    }

    private static UnityEngine.UI.Button CreateButton(string label, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax,
      Color color, UnityEngine.Events.UnityAction onClick)
    {
      var image = CreateImage(label, parent, color, anchorMin, anchorMax);
      var button = image.gameObject.AddComponent<UnityEngine.UI.Button>();
      button.targetGraphic = image;
      button.onClick.AddListener(onClick);
      CreateLabel("Label", image.rectTransform, label, new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.88f), 34f);
      return button;
    }

    private static TMPro.TextMeshProUGUI CreateLabel(string name, RectTransform parent, string label,
      Vector2 anchorMin, Vector2 anchorMax, float fontSizeMax)
    {
      var text = new GameObject(name, typeof(RectTransform), typeof(TMPro.TextMeshProUGUI))
        .GetComponent<TMPro.TextMeshProUGUI>();
      Place(text.rectTransform, parent, anchorMin, anchorMax);
      text.alignment = TMPro.TextAlignmentOptions.Center;
      text.enableAutoSizing = true;
      text.fontSizeMin = 10f;
      text.fontSizeMax = fontSizeMax;
      text.raycastTarget = false;
      text.text = label;
      return text;
    }

    private static void Place(RectTransform rect, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
      rect.gameObject.layer = parent.gameObject.layer;
      rect.SetParent(parent, false);
      rect.anchorMin = anchorMin;
      rect.anchorMax = anchorMax;
      rect.offsetMin = Vector2.zero;
      rect.offsetMax = Vector2.zero;
    }
  }
}

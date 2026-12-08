#if MEDIAPIPE_PRESENT
using Mediapipe.Tasks.Vision.PoseLandmarker;
using Mediapipe.Unity;
using UnityEngine;
using Screen = Mediapipe.Unity.Screen;

namespace Mori.PoseDetection
{
  /// <summary>Draws results; disabling this component does not stop detection.</summary>
  public class PoseSkeletonView : MonoBehaviour
  {
    [SerializeField] private PoseDetectionRunner _runner;
    [SerializeField] private Screen _screen;
    [SerializeField] private MultiPoseLandmarkListAnnotation _annotations;
    private GameObject _calibrationPrompt;

    private void OnEnable()
    {
      if (_runner == null) return;
      _runner.SourceReady += Initialize;
      _runner.SourceStopped += Clear;
      _runner.ResultReceived += Draw;
      if (_runner.Source != null && _runner.Source.isPrepared) Initialize(_runner.Source);
    }

    private void OnDisable()
    {
      if (_runner != null)
      {
        _runner.SourceReady -= Initialize;
        _runner.SourceStopped -= Clear;
        _runner.ResultReceived -= Draw;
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
      _annotations.isMirrored = false;

      if (_calibrationPrompt == null) _calibrationPrompt = CreateCalibrationPrompt(rect);
    }

    private void Draw(PoseLandmarkerResult result, long timestamp)
    {
      if (_annotations != null) _annotations.Draw(result.poseLandmarks, false);
    }

    private void Clear()
    {
      if (_calibrationPrompt != null) _calibrationPrompt.SetActive(false);
      if (_annotations != null) _annotations.Draw(default(PoseLandmarkerResult).poseLandmarks, false);
    }

    private void LateUpdate()
    {
      if (_calibrationPrompt == null || _runner == null) return;
      bool showPrompt = _runner.Source?.isPrepared == true && !_runner.Catalog.IsCalibrated;
      if (_calibrationPrompt.activeSelf != showPrompt) _calibrationPrompt.SetActive(showPrompt);
    }

    private static GameObject CreateCalibrationPrompt(RectTransform layer)
    {
      var prompt = new GameObject("CalibrationPrompt", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
      prompt.layer = layer.gameObject.layer;
      var text = prompt.GetComponent<TMPro.TextMeshProUGUI>();
      var rect = text.rectTransform;
      rect.SetParent(layer, false);
      rect.anchorMin = new Vector2(0.12f, 0.84f);
      rect.anchorMax = new Vector2(0.88f, 0.96f);
      rect.offsetMin = Vector2.zero;
      rect.offsetMax = Vector2.zero;
      text.alignment = TMPro.TextAlignmentOptions.Center;
      text.enableAutoSizing = true;
      text.fontSizeMin = 10f;
      text.fontSizeMax = 28f;
      text.raycastTarget = false;
      text.text = "Raise both hands and hold for 1 second";
      return prompt;
    }
  }
}

#endif

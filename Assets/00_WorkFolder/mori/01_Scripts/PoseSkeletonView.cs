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
    [SerializeField] private bool _showDebugGuides = true;

    private static readonly Color SlipGuideColor = new Color(0f, 0.85f, 1f, 0.9f);
    private static readonly Color DuckGuideColor = new Color(1f, 0.65f, 0.1f, 0.9f);
    private GameObject _debugGuides;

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

      if (_debugGuides == null)
      {
        var guides = new GameObject("DebugGuides", typeof(RectTransform));
        guides.layer = rect.gameObject.layer;
        var guideRect = (RectTransform)guides.transform;
        guideRect.SetParent(rect, false);
        guideRect.anchorMin = Vector2.zero;
        guideRect.anchorMax = Vector2.one;
        guideRect.offsetMin = Vector2.zero;
        guideRect.offsetMax = Vector2.zero;
        CreateGuide(guideRect, "ScreenLeftSlipGuide", PoseCatalog.ScreenLeftSlipX, true, SlipGuideColor);
        CreateGuide(guideRect, "ScreenRightSlipGuide", PoseCatalog.ScreenRightSlipX, true, SlipGuideColor);
        CreateGuide(guideRect, "DuckGuide", 1f - PoseCatalog.DuckY, false, DuckGuideColor);
        _debugGuides = guides;
      }

      UpdateGuideVisibility();
    }

    private void Draw(PoseLandmarkerResult result, long timestamp)
    {
      if (_annotations != null) _annotations.Draw(result.poseLandmarks, false);
    }

    private void Clear()
    {
      if (_debugGuides != null) _debugGuides.SetActive(false);
      Draw(default, 0);
    }

    private void LateUpdate() => UpdateGuideVisibility();

    private void UpdateGuideVisibility()
    {
      if (_debugGuides == null) return;
      bool visible = _showDebugGuides && _runner != null && _runner.Source?.isPrepared == true;
      if (_debugGuides.activeSelf != visible) _debugGuides.SetActive(visible);
    }

    private static void CreateGuide(RectTransform layer, string name, float position, bool vertical, Color color)
    {
      var guide = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
      guide.layer = layer.gameObject.layer;
      guide.transform.SetParent(layer, false);
      var image = guide.GetComponent<UnityEngine.UI.Image>();
      image.raycastTarget = false;
      image.color = color;

      var rect = image.rectTransform;
      rect.anchorMin = vertical ? new Vector2(position, 0f) : new Vector2(0f, position);
      rect.anchorMax = vertical ? new Vector2(position, 1f) : new Vector2(1f, position);
      rect.anchoredPosition = Vector2.zero;
      rect.sizeDelta = vertical ? new Vector2(3f, 0f) : new Vector2(0f, 3f);
    }
  }
}

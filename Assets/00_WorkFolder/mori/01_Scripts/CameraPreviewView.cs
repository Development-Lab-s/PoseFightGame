#if MEDIAPIPE_PRESENT
using Mediapipe.Unity;
using UnityEngine;
using Screen = Mediapipe.Unity.Screen;

namespace Mori.PoseDetection
{
  /// <summary>Displays the camera texture independently of pose detection.</summary>
  public class CameraPreviewView : MonoBehaviour
  {
    [SerializeField] private PoseDetectionRunner _runner;
    [SerializeField] private Screen _screen;
    [SerializeField] private UnityEngine.UI.RawImage _image;

    private static readonly Color SlipGuideColor = new Color(0f, 0.85f, 1f, 0.9f);
    private static readonly Color DuckGuideColor = new Color(1f, 0.65f, 0.1f, 0.9f);
    private RectTransform _leftSlipGuide;
    private RectTransform _rightSlipGuide;
    private RectTransform _duckGuide;
    private bool _flipGuideX;
    private bool _invertGuideY;

    private void OnEnable()
    {
      if (_image != null) _image.enabled = true;
      if (_runner == null) return;
      _runner.SourceReady += Initialize;
      _runner.SourceStopped += Clear;
      if (_runner.Source != null && _runner.Source.isPrepared) Initialize(_runner.Source);
    }

    private void OnDisable()
    {
      if (_runner != null)
      {
        _runner.SourceReady -= Initialize;
        _runner.SourceStopped -= Clear;
      }
      if (_image != null) _image.enabled = false;
      HideGuides();
    }

    private void Initialize(ImageSource source)
    {
      if (_screen != null) _screen.Initialize(source);
      if (_image == null) return;

      var transformOptions = source.GetTransformationOptions();
      _flipGuideX = transformOptions.flipHorizontally != (_image.uvRect.width < 0f);
      _invertGuideY = transformOptions.flipVertically != (_image.uvRect.height < 0f);
      if (_leftSlipGuide == null) _leftSlipGuide = CreateGuide("LeftSlipGuide", SlipGuideColor, vertical: true);
      if (_rightSlipGuide == null) _rightSlipGuide = CreateGuide("RightSlipGuide", SlipGuideColor, vertical: true);
      if (_duckGuide == null) _duckGuide = CreateGuide("DuckGuide", DuckGuideColor, vertical: false);
    }

    private void Clear()
    {
      if (_image != null) _image.texture = null;
      HideGuides();
    }

    private void LateUpdate()
    {
      if (_image == null || !_image.isActiveAndEnabled || _runner?.Source?.isPrepared != true ||
          !_runner.Catalog.IsCalibrated)
      {
        HideGuides();
        return;
      }

      var lines = _runner.Catalog.GuideLines;
      SetGuide(_leftSlipGuide, _flipGuideX ? 1f - lines.y : lines.x, vertical: true);
      SetGuide(_rightSlipGuide, _flipGuideX ? 1f - lines.x : lines.y, vertical: true);
      SetGuide(_duckGuide, _invertGuideY ? 1f - lines.z : lines.z, vertical: false);
    }

    private RectTransform CreateGuide(string name, Color color, bool vertical)
    {
      var guide = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
      guide.layer = _image.gameObject.layer;
      guide.transform.SetParent(_image.rectTransform, false);
      var line = guide.GetComponent<UnityEngine.UI.Image>();
      line.color = color;
      line.raycastTarget = false;
      line.rectTransform.sizeDelta = vertical ? new Vector2(5f, 0f) : new Vector2(0f, 5f);
      guide.SetActive(false);
      return line.rectTransform;
    }

    private static void SetGuide(RectTransform guide, float position, bool vertical)
    {
      if (guide == null) return;
      bool visible = position > 0f && position < 1f;
      if (guide.gameObject.activeSelf != visible) guide.gameObject.SetActive(visible);
      if (!visible) return;
      guide.anchorMin = vertical ? new Vector2(position, 0f) : new Vector2(0f, position);
      guide.anchorMax = vertical ? new Vector2(position, 1f) : new Vector2(1f, position);
      guide.anchoredPosition = Vector2.zero;
    }

    private void HideGuides()
    {
      if (_leftSlipGuide != null) _leftSlipGuide.gameObject.SetActive(false);
      if (_rightSlipGuide != null) _rightSlipGuide.gameObject.SetActive(false);
      if (_duckGuide != null) _duckGuide.gameObject.SetActive(false);
    }
  }
}

#endif

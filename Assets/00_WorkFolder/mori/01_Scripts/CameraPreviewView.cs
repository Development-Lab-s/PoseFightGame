using UnityEngine;
using UnityEngine.UI;

namespace Mori.PoseDetection
{
  public class CameraPreviewView : MonoBehaviour
  {
    [SerializeField] private PoseDetectionRunner _runner;
    [SerializeField] private RawImage _image;
    [SerializeField] private AspectRatioFitter _fitter;
    [SerializeField] private RectTransform _leftSlipGuide;
    [SerializeField] private RectTransform _rightSlipGuide;
    [SerializeField] private RectTransform _duckGuide;

    void LateUpdate()
    {
      WebCamTexture cam = _runner.Cam;
      if (cam == null) return;
      _image.texture = cam;
      _image.uvRect = new Rect(1f, 0f, -1f, 1f);
      _fitter.aspectRatio = (float)cam.width / cam.height;

      if (_duckGuide == null) return;

      bool calibrated = _runner.Catalog.IsCalibrated;
      _leftSlipGuide.gameObject.SetActive(calibrated);
      _rightSlipGuide.gameObject.SetActive(calibrated);
      _duckGuide.gameObject.SetActive(calibrated);
      if (!calibrated) return;

      Vector3 lines = _runner.Catalog.GuideLines;
      _leftSlipGuide.anchorMin = new Vector2(lines.x, 0f);
      _leftSlipGuide.anchorMax = new Vector2(lines.x, 1f);
      _rightSlipGuide.anchorMin = new Vector2(lines.y, 0f);
      _rightSlipGuide.anchorMax = new Vector2(lines.y, 1f);
      _duckGuide.anchorMin = new Vector2(0f, 1f - lines.z);
      _duckGuide.anchorMax = new Vector2(1f, 1f - lines.z);
    }
  }
}

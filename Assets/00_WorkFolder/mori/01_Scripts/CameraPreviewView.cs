using UnityEngine;
using UnityEngine.UI;

namespace Mori.PoseDetection
{
  // 웹캠 화면 거울로 보여주고 피하기 기준선 표시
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
      _image.texture = cam;
      _image.uvRect = new Rect(1f, 0f, -1f, 1f);   // 좌우 뒤집기
      _fitter.aspectRatio = (float)cam.width / cam.height;

      if (_duckGuide == null) return;   // 기준선을 안 넣은 화면 (전투 씬)은 웹캠만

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
      _duckGuide.anchorMin = new Vector2(0f, 1f - lines.z);   // UI는 아래가 0
      _duckGuide.anchorMax = new Vector2(1f, 1f - lines.z);
    }
  }
}

using UnityEngine;
using UnityEngine.UI;

namespace Mori.PoseDetection
{
  // 웹캠 화면을 RawImage에 거울처럼 보여 주고, 피하기 기준선(왼쪽·오른쪽 슬립, 덕)을 표시한다.
  public class CameraPreviewView : MonoBehaviour
  {
    [SerializeField] private PoseDetectionRunner _runner;
    [SerializeField] private RawImage _image;
    [SerializeField] private AspectRatioFitter _fitter;   // 웹캠 비율에 맞춰 크기 조절
    [SerializeField] private RectTransform _leftSlipGuide;
    [SerializeField] private RectTransform _rightSlipGuide;
    [SerializeField] private RectTransform _duckGuide;

    internal static readonly Color SlipGuideColor = new Color(0f, 0.85f, 1f, 0.9f);   // PoseCueViews(어퍼컷 화살표)도 같은 색을 씀

    private void LateUpdate()
    {
      WebCamFeed camera = _runner.Camera;
      _image.enabled = camera.IsReady;
      if (!camera.IsReady)
      {
        ShowGuides(false);
        return;
      }

      _image.texture = camera.Texture;
      _image.uvRect = new Rect(1f, 0f, -1f, 1f);   // 좌우 뒤집기 = 거울
      _fitter.aspectRatio = camera.Width / (float)camera.Height;

      bool calibrated = _runner.Catalog.IsCalibrated;
      ShowGuides(calibrated);
      if (!calibrated) return;

      Vector3 lines = _runner.Catalog.GuideLines;   // 0~1, 덕 선은 위에서부터
      PlaceVertical(_leftSlipGuide, lines.x);
      PlaceVertical(_rightSlipGuide, lines.y);
      PlaceHorizontal(_duckGuide, 1f - lines.z);    // UI는 아래가 0
    }

    private void ShowGuides(bool show)
    {
      _leftSlipGuide.gameObject.SetActive(show);
      _rightSlipGuide.gameObject.SetActive(show);
      _duckGuide.gameObject.SetActive(show);
    }

    private static void PlaceVertical(RectTransform guide, float x)
    {
      guide.anchorMin = new Vector2(x, 0f);
      guide.anchorMax = new Vector2(x, 1f);
    }

    private static void PlaceHorizontal(RectTransform guide, float y)
    {
      guide.anchorMin = new Vector2(0f, y);
      guide.anchorMax = new Vector2(1f, y);
    }
  }
}

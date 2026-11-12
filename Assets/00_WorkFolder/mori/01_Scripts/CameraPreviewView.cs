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
    }

    private void Initialize(ImageSource source)
    {
      if (_screen != null) _screen.Initialize(source);
    }

    private void Clear()
    {
      if (_image != null) _image.texture = null;
    }
  }
}

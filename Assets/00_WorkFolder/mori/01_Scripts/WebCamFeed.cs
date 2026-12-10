using UnityEngine;

namespace Mori.PoseDetection
{
  // 웹캠을 켜고 끄는 일만 한다.
  public sealed class WebCamFeed
  {
    // 60fps를 지원하는 카메라면 빠른 펀치가 덜 번져서 인식이 좋아진다 (지원 안 하면 카메라가 알아서 낮춤)
    private const int RequestWidth = 1280;
    private const int RequestHeight = 720;
    private const int RequestFps = 60;

    private WebCamTexture _camera;

    public Texture Texture => _camera;
    public int Width => _camera != null ? _camera.width : 0;
    public int Height => _camera != null ? _camera.height : 0;

    // 처음 몇 프레임은 크기가 16x16으로 나와서 그 뒤부터 준비된 것으로 본다
    public bool IsReady => _camera != null && _camera.isPlaying && _camera.width > 16;

    // 이번 Unity 프레임에 웹캠 새 화면이 들어왔는지
    public bool HasNewFrame => IsReady && _camera.didUpdateThisFrame;

    public void Start()
    {
      if (_camera != null) return;
      if (WebCamTexture.devices.Length == 0)
      {
        Debug.LogError("웹캠을 찾을 수 없습니다.");
        return;
      }
      _camera = new WebCamTexture(RequestWidth, RequestHeight, RequestFps);
      _camera.wrapMode = TextureWrapMode.Clamp;
      _camera.Play();
    }

    public void Stop()
    {
      if (_camera == null) return;
      _camera.Stop();
      Object.Destroy(_camera);
      _camera = null;
    }
  }
}

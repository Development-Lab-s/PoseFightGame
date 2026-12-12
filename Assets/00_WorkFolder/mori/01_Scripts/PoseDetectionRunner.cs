using Unity.InferenceEngine;
using UnityEngine;

namespace Mori.PoseDetection
{
  // 웹캠 -> RTMPose -> PoseCatalog 판정까지 매 프레임 돌림
  // GPU 기다리면 느려서 이번 프레임에 넣은 건 다음 프레임에 꺼냄
  public class PoseDetectionRunner : MonoBehaviour
  {
    [SerializeField] private ModelAsset _model;   // 02_Models/rtmpose-m_body7_256x192.onnx

    const float BoxPadding = 1.25f;   // 지난번 관절 상자보다 이만큼 넓게 자름

    public PoseFrame Latest { get; } = new PoseFrame();
    public PoseCatalog Catalog { get; } = new PoseCatalog();
    public WebCamTexture Cam { get; private set; }

    RtmPoseModel _pose;
    bool _waiting;
    Rect _box;
    long _boxTime;

    void Start()
    {
      _pose = new RtmPoseModel(_model);
      Cam = new WebCamTexture(1280, 720, 60);   // 60fps 되는 캠이면 빠른 펀치가 덜 번짐
      Cam.Play();
    }

    void OnDestroy()
    {
      Cam.Stop();
      _pose.Dispose();
    }

    void Update()
    {
      if (_waiting)
      {
        _waiting = false;
        _pose.Read(Latest, _box);
        Latest.Width = Cam.width;
        Latest.Height = Cam.height;
        Latest.Timestamp = _boxTime;

        // 웹캠은 카메라가 본 그대로라 좌우 뒤집어서 거울로
        for (int i = 0; i < BodyJoint.Count; i++)
          Latest.Points[i].x = Cam.width - Latest.Points[i].x;

        float shoulderScore = (Latest.Scores[BodyJoint.LeftShoulder] + Latest.Scores[BodyJoint.RightShoulder]) / 2f;
        Latest.HasPerson = shoulderScore >= 0.3f;

        Catalog.Evaluate(Latest);
      }

      // 처음 몇 프레임은 16x16으로 나옴
      if (!Cam.didUpdateThisFrame || Cam.width <= 16) return;
      _box = NextBox();
      _boxTime = (long)(Time.realtimeSinceStartupAsDouble * 1000);
      _pose.Run(Cam, _box);
      _waiting = true;
    }

    // 지난번 관절들 감싸는 상자. 사람 놓쳤으면 화면 가운데
    Rect NextBox()
    {
      float aspect = (float)RtmPoseModel.InputWidth / RtmPoseModel.InputHeight;

      if (!Latest.HasPerson)
      {
        return new Rect((Cam.width - Cam.height * aspect) / 2f, 0f, Cam.height * aspect, Cam.height);
      }

      Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
      Vector2 max = new Vector2(float.MinValue, float.MinValue);
      for (int i = 0; i < BodyJoint.Count; i++)
      {
        if (!Latest.IsVisible(i)) continue;
        Vector2 p = new Vector2(Cam.width - Latest.Points[i].x, Latest.Points[i].y);   // 거울 좌표를 원래대로
        min = Vector2.Min(min, p);
        max = Vector2.Max(max, p);
      }

      float w = (max.x - min.x) * BoxPadding;
      float h = (max.y - min.y) * BoxPadding;
      // 모델 입력 비율(3:4) 맞추기
      if (w > h * aspect) h = w / aspect;
      else w = h * aspect;

      Vector2 center = (min + max) / 2f;
      return new Rect(center.x - w / 2f, center.y - h / 2f, w, h);
    }
  }
}

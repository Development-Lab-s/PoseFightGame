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
    const float MinBoxHeight = 0.5f;  // 자르는 상자는 화면 높이의 절반보다 작아지지 않게 (너무 작아지면 사람을 놓침)
    const float ScaleShrink = 0.3f;   // 몸 크기 기준이 1초에 줄어드는 비율 (뒤로 물러났을 때 따라가는 속도)

    public PoseFrame Latest { get; } = new PoseFrame();
    public PoseCatalog Catalog { get; } = new PoseCatalog();
    public WebCamTexture Cam { get; private set; }

    RtmPoseModel _pose;
    bool _waiting;
    Rect _box;
    long _boxTime;
    int _searchStep;

    void Awake()
    {
      Catalog.LoadCalibration();   // 메인 메뉴에서 저장한 보정값이 있으면 바로 사용
    }

    void Start()
    {
      _pose = new RtmPoseModel(_model);
      Cam = new WebCamTexture(1280, 720, 60);   // 60fps 되는 캠이면 빠른 펀치가 덜 번짐
      Cam.wrapMode = TextureWrapMode.Clamp;      // 상자가 화면 밖으로 나가도 반대쪽 그림이 딸려 들어오지 않게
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
        float dt = (_boxTime - Latest.Timestamp) / 1000f;
        Latest.Timestamp = _boxTime;

        // 웹캠은 카메라가 본 그대로라 좌우 뒤집어서 거울로
        for (int i = 0; i < BodyJoint.Count; i++)
          Latest.Points[i].x = Cam.width - Latest.Points[i].x;

        float shoulderScore = (Latest.Scores[BodyJoint.LeftShoulder] + Latest.Scores[BodyJoint.RightShoulder]) / 2f;
        Latest.HasPerson = shoulderScore >= 0.3f;

        // 펀치 칠 때 몸이 돌아가면 어깨가 좁아 보여서 판정 숫자가 다 커짐
        // 그래서 최근에 제일 넓던 어깨너비를 기준으로 씀. 사람 놓치면 처음부터
        if (Latest.HasPerson) Latest.Scale = Mathf.Max(Latest.ShoulderWidth, Latest.Scale - Latest.Scale * ScaleShrink * dt);
        else Latest.Scale = 0f;

        Catalog.Evaluate(Latest);
      }

      // 처음 몇 프레임은 16x16으로 나옴
      if (!Cam.didUpdateThisFrame || Cam.width <= 16) return;
      _box = NextBox();
      _boxTime = (long)(Time.realtimeSinceStartupAsDouble * 1000);
      _pose.Run(Cam, _box);
      _waiting = true;
    }

    // 지난번 관절들 감싸는 상자. 사람 놓쳤으면 왼쪽 / 가운데 / 오른쪽을 번갈아 찾아봄
    Rect NextBox()
    {
      float aspect = (float)RtmPoseModel.InputWidth / RtmPoseModel.InputHeight;

      if (!Latest.HasPerson)
      {
        float searchWidth = Cam.height * aspect;
        _searchStep = (_searchStep + 1) % 3;
        return new Rect((Cam.width - searchWidth) * _searchStep / 2f, 0f, searchWidth, Cam.height);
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
      h = Mathf.Max(h, Cam.height * MinBoxHeight);
      // 모델 입력 비율(3:4) 맞추기
      if (w > h * aspect) h = w / aspect;
      else w = h * aspect;

      // 팔을 들어서 상자가 화면 위로 나가면 그 부분은 빈 그림이라 사람을 놓침. 화면 안으로 밀어 넣음
      Vector2 center = (min + max) / 2f;
      if (w < Cam.width) center.x = Mathf.Clamp(center.x, w / 2f, Cam.width - w / 2f);
      if (h < Cam.height) center.y = Mathf.Clamp(center.y, h / 2f, Cam.height - h / 2f);
      return new Rect(center.x - w / 2f, center.y - h / 2f, w, h);
    }
  }
}

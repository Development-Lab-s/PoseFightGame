using System;
using Unity.InferenceEngine;
using UnityEngine;

namespace Mori.PoseDetection
{
  // 포즈 인식 전체를 매 프레임 이어 주는 컴포넌트.
  //   1. WebCamFeed   : 웹캠 화면 받기
  //   2. RtmPoseModel : 사람 상자를 잘라서 관절 17개 찾기 (GPU)
  //   3. PoseCatalog  : 관절 움직임으로 잽/훅/어퍼/피하기 판정 → PoseRecognized 이벤트
  // GPU를 기다리지 않도록, 이번 프레임에 맡긴 결과는 다음 프레임에 가져온다.
  public class PoseDetectionRunner : MonoBehaviour
  {
    [SerializeField] private ModelAsset _model;        // 02_Models/rtmpose-m_body7_256x192.onnx
    [SerializeField] private ModelAsset _depthModel;   // 02_Models/depth-anything-v2-small.onnx (비워 두면 깊이 없이 동작)

    private const float BoxPadding = 1.25f;       // 지난 결과의 관절 상자를 이만큼 넓혀서 자른다 (RTMPose 기본값)
    private const float FirstBoxHeight = 1f;      // 사람을 놓쳤을 땐 화면 가운데를 (세로 높이 × 이 값) 크기로 자른다
    private const float MinShoulderScore = 0.3f;  // 두 어깨 점수 평균이 이보다 낮으면 사람을 놓친 것

    public PoseFrame Latest { get; } = new PoseFrame();
    public long LatestTimestamp => Latest.Timestamp;
    public WebCamFeed Camera { get; } = new WebCamFeed();
    public PoseCatalog Catalog { get; } = new PoseCatalog();

    private RtmPoseModel _detector;
    private DepthModel _depth;
    private bool _waiting;     // 모델이 GPU에서 도는 중
    private Rect _box;         // 모델에 넣은 상자 (웹캠 원본 픽셀)
    private long _boxTimestamp;

    // 웹캠 프레임을 받은 뒤 지난 시간 (MusicPlayer가 판정 시각을 보정할 때 씀)
    internal double SecondsSinceFrame(long timestamp) => Math.Max(0L, NowMs() - timestamp) / 1000.0;

    private static long NowMs() => (long)(Time.realtimeSinceStartupAsDouble * 1000.0);

    private void OnEnable()
    {
      _detector = new RtmPoseModel(_model);
      if (_depthModel != null) _depth = new DepthModel(_depthModel);
      Camera.Start();
    }

    private void OnDisable()
    {
      Camera.Stop();
      _detector?.Dispose();
      _depth?.Dispose();
      _detector = null;
      _depth = null;
      _waiting = false;
      Latest.HasPerson = false;
      Latest.Timestamp = -1;
      Catalog.Reset();
    }

    private void Update()
    {
      if (_detector == null) return;

      // 1) 지난 프레임에 맡긴 결과 받기
      if (_waiting)
      {
        _waiting = false;
        _detector.Read(Latest, _box);
        _depth?.Read(Latest, _box);   // 거울로 뒤집기 전 (원본 좌표)에 읽어야 함
        Latest.Width = Camera.Width;
        Latest.Height = Camera.Height;
        Latest.Timestamp = _boxTimestamp;
        MirrorX(Latest);
        float shoulderScore = (Latest.Scores[BodyJoint.LeftShoulder] + Latest.Scores[BodyJoint.RightShoulder]) * 0.5f;
        Latest.HasPerson = shoulderScore >= MinShoulderScore;

        Catalog.Evaluate(Latest);
      }

      // 2) 웹캠 새 화면이 왔으면 모델에 맡기기
      if (!Camera.HasNewFrame) return;
      _box = NextBox();
      _boxTimestamp = NowMs();
      _detector.Run(Camera.Texture, _box);
      _depth?.Run(_detector.Crop);
      _waiting = true;
    }

    // 웹캠 원본은 카메라가 보는 그대로라, 좌우를 뒤집어서 거울처럼 만든다
    private static void MirrorX(PoseFrame frame)
    {
      for (int i = 0; i < BodyJoint.Count; i++)
        frame.Points[i].x = frame.Width - frame.Points[i].x;
    }

    // 다음에 잘라낼 상자: 지난 결과의 관절을 감싸는 상자를 조금 넓힌 것. 사람을 놓쳤으면 화면 가운데.
    private Rect NextBox()
    {
      float width = Camera.Width, height = Camera.Height;
      float aspect = RtmPoseModel.InputWidth / (float)RtmPoseModel.InputHeight;

      if (!Latest.HasPerson)
      {
        float h = height * FirstBoxHeight;
        return Centered(new Vector2(width * 0.5f, height * 0.5f), h * aspect, h);
      }

      Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
      Vector2 max = new Vector2(float.MinValue, float.MinValue);
      for (int i = 0; i < BodyJoint.Count; i++)
      {
        if (!Latest.IsVisible(i)) continue;
        var p = new Vector2(width - Latest.Points[i].x, Latest.Points[i].y);   // 거울 좌표 → 웹캠 원본 좌표
        min = Vector2.Min(min, p);
        max = Vector2.Max(max, p);
      }

      float boxWidth = (max.x - min.x) * BoxPadding;
      float boxHeight = (max.y - min.y) * BoxPadding;
      if (boxWidth > boxHeight * aspect) boxHeight = boxWidth / aspect;   // 모델 입력 비율(3:4)에 맞추기
      else boxWidth = boxHeight * aspect;
      return Centered((min + max) * 0.5f, boxWidth, boxHeight);
    }

    private static Rect Centered(Vector2 center, float width, float height)
      => new Rect(center.x - width * 0.5f, center.y - height * 0.5f, width, height);
  }
}

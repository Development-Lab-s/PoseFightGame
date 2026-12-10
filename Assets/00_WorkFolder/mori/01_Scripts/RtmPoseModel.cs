using Unity.InferenceEngine;
using UnityEngine;

namespace Mori.PoseDetection
{
  // RTMPose 모델 실행 (Unity Inference Engine, GPU).
  // 사용법: Run(웹캠, 사람 상자) → 다음 프레임에 Read(결과 담을 곳)
  //
  // RTMPose는 "사람이 들어 있는 상자"를 192x256으로 잘라서 넣으면
  // 관절마다 가로 위치 점수표(simcc_x)와 세로 위치 점수표(simcc_y)를 돌려준다.
  // 점수표에서 가장 높은 칸이 그 관절의 위치다.
  public sealed class RtmPoseModel : System.IDisposable
  {
    public const int InputWidth = 192;
    public const int InputHeight = 256;
    private const float CellsPerPixel = 2f;   // 점수표 칸 수 = 입력 픽셀 × 2

    // RTMPose와 Depth Anything이 학습할 때 쓴 색 정규화 값 (ImageNet, RGB)
    private static readonly float[] Mean = { 0.485f, 0.456f, 0.406f };
    private static readonly float[] Std = { 0.229f, 0.224f, 0.225f };

    private readonly Worker _normalize;   // 색 정규화만 하는 작은 모델
    private readonly Worker _worker;      // RTMPose
    private readonly RenderTexture _crop;
    private readonly Tensor<float> _input;

    public Texture Crop => _crop;   // 잘라 둔 사람 이미지 (DepthModel도 같이 씀)

    public RtmPoseModel(ModelAsset asset)
    {
      _normalize = CreateNormalizer(InputWidth, InputHeight);
      _worker = new Worker(ModelLoader.Load(asset), BackendType.GPUCompute);
      _crop = new RenderTexture(InputWidth, InputHeight, 0);
      _input = new Tensor<float>(new TensorShape(1, 3, InputHeight, InputWidth));
    }

    // 텍스처 색(0~1) → (색 - 평균) / 표준편차 를 GPU에서 하는 작은 모델.
    // 큰 모델 앞에 바로 붙이면 Depth Anything에서 Inference Engine 최적화가 오류를 내서 따로 돌린다.
    internal static Worker CreateNormalizer(int width, int height)
    {
      var graph = new FunctionalGraph();
      FunctionalTensor image = graph.AddInput<float>(new TensorShape(1, 3, height, width));
      FunctionalTensor mean = Functional.Constant(new TensorShape(1, 3, 1, 1), Mean);
      FunctionalTensor std = Functional.Constant(new TensorShape(1, 3, 1, 1), Std);
      return new Worker(graph.Compile((image - mean) / std), BackendType.GPUCompute);
    }

    // box: 웹캠 원본 픽셀 좌표 (x 오른쪽, y 아래). GPU에 맡기기만 하고 기다리지 않는다.
    public void Run(Texture camera, Rect box)
    {
      // Blit의 uv는 아래쪽이 0이라 y를 뒤집어서 상자 부분만 잘라낸다
      var scale = new Vector2(box.width / camera.width, box.height / camera.height);
      var offset = new Vector2(box.x / camera.width, 1f - (box.y + box.height) / camera.height);
      Graphics.Blit(camera, _crop, scale, offset);

      TextureConverter.ToTensor(_crop, _input);
      _normalize.Schedule(_input);
      _worker.Schedule(_normalize.PeekOutput());
    }

    // 관절 위치(웹캠 원본 픽셀)와 점수를 frame에 채운다. box는 Run에 넣었던 상자.
    public void Read(PoseFrame frame, Rect box)
    {
      var xTensor = _worker.PeekOutput(0) as Tensor<float>;   // simcc_x: [1, 17, 384]
      var yTensor = _worker.PeekOutput(1) as Tensor<float>;   // simcc_y: [1, 17, 512]
      float[] xScores = xTensor.DownloadToArray();
      float[] yScores = yTensor.DownloadToArray();
      int xCells = xTensor.shape[2];
      int yCells = yTensor.shape[2];

      for (int joint = 0; joint < BodyJoint.Count; joint++)
      {
        int bestX = FindBest(xScores, joint * xCells, xCells, out float xScore);
        int bestY = FindBest(yScores, joint * yCells, yCells, out float yScore);

        // 칸 → 잘라낸 이미지 픽셀 → 웹캠 픽셀
        float cropX = bestX / CellsPerPixel;
        float cropY = bestY / CellsPerPixel;
        frame.Points[joint] = new Vector2(
          box.x + cropX / InputWidth * box.width,
          box.y + cropY / InputHeight * box.height);
        frame.Scores[joint] = Mathf.Min(xScore, yScore);
      }
    }

    // 점수표 한 줄에서 가장 높은 칸 번호
    private static int FindBest(float[] scores, int start, int count, out float best)
    {
      int bestIndex = 0;
      best = scores[start];
      for (int i = 1; i < count; i++)
      {
        if (scores[start + i] <= best) continue;
        best = scores[start + i];
        bestIndex = i;
      }
      return bestIndex;
    }

    public void Dispose()
    {
      _normalize.Dispose();
      _worker.Dispose();
      _input.Dispose();
      _crop.Release();
      Object.Destroy(_crop);
    }
  }
}

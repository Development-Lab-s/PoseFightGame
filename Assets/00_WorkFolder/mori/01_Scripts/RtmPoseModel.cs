using Unity.InferenceEngine;
using UnityEngine;

namespace Mori.PoseDetection
{
  // RTMPose 돌리기
  // 사람 있는 부분을 192x256으로 잘라 넣으면 관절마다 가로/세로 점수표가 나오고
  // 점수가 제일 높은 칸이 관절 위치
  public class RtmPoseModel
  {
    public const int InputWidth = 192;
    public const int InputHeight = 256;

    // 학습할 때 쓴 색 평균 / 표준편차 (ImageNet)
    static readonly float[] Mean = { 0.485f, 0.456f, 0.406f };
    static readonly float[] Std = { 0.229f, 0.224f, 0.225f };

    Worker _normalize;
    Worker _worker;
    RenderTexture _crop;
    Tensor<float> _input;

    public RtmPoseModel(ModelAsset asset)
    {
      var graph = new FunctionalGraph();
      var image = graph.AddInput<float>(new TensorShape(1, 3, InputHeight, InputWidth));
      var mean = Functional.Constant(new TensorShape(1, 3, 1, 1), Mean);
      var std = Functional.Constant(new TensorShape(1, 3, 1, 1), Std);
      _normalize = new Worker(graph.Compile((image - mean) / std), BackendType.GPUCompute);

      _worker = new Worker(ModelLoader.Load(asset), BackendType.GPUCompute);
      _crop = new RenderTexture(InputWidth, InputHeight, 0);
      _input = new Tensor<float>(new TensorShape(1, 3, InputHeight, InputWidth));
    }

    // box는 웹캠 픽셀 기준. GPU에 넣기만 하고 결과는 다음 프레임에 Read로 받음
    public void Run(Texture cam, Rect box)
    {
      // Blit uv는 아래가 0이라 y 뒤집어서 자름
      var scale = new Vector2(box.width / cam.width, box.height / cam.height);
      var offset = new Vector2(box.x / cam.width, 1f - (box.y + box.height) / cam.height);
      Graphics.Blit(cam, _crop, scale, offset);

      TextureConverter.ToTensor(_crop, _input);
      _normalize.Schedule(_input);
      _worker.Schedule(_normalize.PeekOutput());
    }

    public void Read(PoseFrame frame, Rect box)
    {
      var xTensor = _worker.PeekOutput(0) as Tensor<float>;
      var yTensor = _worker.PeekOutput(1) as Tensor<float>;
      float[] xs = xTensor.DownloadToArray();
      float[] ys = yTensor.DownloadToArray();
      int xCells = xTensor.shape[2];
      int yCells = yTensor.shape[2];

      for (int j = 0; j < BodyJoint.Count; j++)
      {
        int bx = Best(xs, j * xCells, xCells);
        int by = Best(ys, j * yCells, yCells);

        // 점수표는 픽셀당 2칸
        float x = bx / 2f / InputWidth;
        float y = by / 2f / InputHeight;
        frame.Points[j] = new Vector2(box.x + x * box.width, box.y + y * box.height);
        frame.Scores[j] = Mathf.Min(xs[j * xCells + bx], ys[j * yCells + by]);
      }
    }

    static int Best(float[] scores, int start, int count)
    {
      int best = 0;
      for (int i = 1; i < count; i++)
        if (scores[start + i] > scores[start + best]) best = i;
      return best;
    }

    public void Dispose()
    {
      _normalize.Dispose();
      _worker.Dispose();
      _input.Dispose();
      _crop.Release();
    }
  }
}

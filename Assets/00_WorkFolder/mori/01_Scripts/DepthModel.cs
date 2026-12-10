using Unity.InferenceEngine;
using UnityEngine;

namespace Mori.PoseDetection
{
  // Depth Anything V2 (깊이 추정, GPU).
  // RTMPose가 잘라 둔 사람 이미지로 "얼마나 가까운지" 지도를 만들고, 관절 위치의 값을 PoseFrame.Depth에 넣는다.
  // 사용법: Run(잘라 둔 이미지) → 다음 프레임에 Read(결과 담을 곳)
  public sealed class DepthModel : System.IDisposable
  {
    // 14의 배수여야 한다. 사람 상자 비율(3:4)에 맞춤
    private const int InputWidth = 196;
    private const int InputHeight = 252;

    private readonly Worker _normalize;   // 색 정규화만 하는 작은 모델
    private readonly Worker _worker;      // Depth Anything
    private readonly Tensor<float> _input;

    public DepthModel(ModelAsset asset)
    {
      _normalize = RtmPoseModel.CreateNormalizer(InputWidth, InputHeight);
      _worker = new Worker(ModelLoader.Load(asset), BackendType.GPUCompute);
      _input = new Tensor<float>(new TensorShape(1, 3, InputHeight, InputWidth));
    }

    public void Run(Texture crop)
    {
      TextureConverter.ToTensor(crop, _input);
      _normalize.Schedule(_input);
      _worker.Schedule(_normalize.PeekOutput());
    }

    // frame.Points는 아직 웹캠 원본 픽셀일 때 부른다. box는 사람 상자.
    public void Read(PoseFrame frame, Rect box)
    {
      var output = _worker.PeekOutput(0) as Tensor<float>;   // predicted_depth: [1, 252, 196]
      float[] depth = output.DownloadToArray();
      int width = output.shape[output.shape.rank - 1];
      int height = output.shape[output.shape.rank - 2];

      for (int joint = 0; joint < BodyJoint.Count; joint++)
      {
        Vector2 p = frame.Points[joint];
        int x = Mathf.Clamp(Mathf.RoundToInt((p.x - box.x) / box.width * (width - 1)), 0, width - 1);
        int y = Mathf.Clamp(Mathf.RoundToInt((p.y - box.y) / box.height * (height - 1)), 0, height - 1);
        frame.Depth[joint] = depth[y * width + x];
      }
    }

    public void Dispose()
    {
      _normalize.Dispose();
      _worker.Dispose();
      _input.Dispose();
    }
  }
}

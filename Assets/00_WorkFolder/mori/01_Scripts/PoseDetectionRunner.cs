using Unity.InferenceEngine;
using UnityEngine;

namespace Mori.PoseDetection
{
  public class PoseDetectionRunner : MonoBehaviour
  {
    [SerializeField] private ModelAsset _model;

    const float BoxPadding = 1.25f;
    const float MinBoxHeight = 0.5f;
    const float ScaleShrink = 0.3f;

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
      Catalog.LoadCalibration();
    }

    void Start()
    {
      _pose = new RtmPoseModel(_model);
      Cam = new WebCamTexture(1280, 720, 60);
      Cam.wrapMode = TextureWrapMode.Clamp;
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

        for (int i = 0; i < BodyJoint.Count; i++)
          Latest.Points[i].x = Cam.width - Latest.Points[i].x;

        float shoulderScore = (Latest.Scores[BodyJoint.LeftShoulder] + Latest.Scores[BodyJoint.RightShoulder]) / 2f;
        Latest.HasPerson = shoulderScore >= 0.3f;

        if (Latest.HasPerson) Latest.Scale = Mathf.Max(Latest.ShoulderWidth, Latest.Scale - Latest.Scale * ScaleShrink * dt);
        else Latest.Scale = 0f;

        Catalog.Evaluate(Latest);
      }

      if (!Cam.didUpdateThisFrame || Cam.width <= 16) return;
      _box = NextBox();
      _boxTime = (long)(Time.realtimeSinceStartupAsDouble * 1000);
      _pose.Run(Cam, _box);
      _waiting = true;
    }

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
        Vector2 p = new Vector2(Cam.width - Latest.Points[i].x, Latest.Points[i].y);
        min = Vector2.Min(min, p);
        max = Vector2.Max(max, p);
      }

      float w = (max.x - min.x) * BoxPadding;
      float h = (max.y - min.y) * BoxPadding;
      h = Mathf.Max(h, Cam.height * MinBoxHeight);
      if (w > h * aspect) h = w / aspect;
      else w = h * aspect;

      Vector2 center = (min + max) / 2f;
      if (w < Cam.width) center.x = Mathf.Clamp(center.x, w / 2f, Cam.width - w / 2f);
      if (h < Cam.height) center.y = Mathf.Clamp(center.y, h / 2f, Cam.height - h / 2f);
      return new Rect(center.x - w / 2f, center.y - h / 2f, w, h);
    }
  }
}

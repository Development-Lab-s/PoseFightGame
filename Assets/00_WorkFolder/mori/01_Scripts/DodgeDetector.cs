using UnityEngine;

namespace Mori.PoseDetection
{
  public class DodgeDetector
  {
    const float CalibrateTime = 1f;
    const float FistsUpHeight = 0.3f;
    const float SlipDistance = 0.14f;
    const float DuckDistance = 0.25f;
    const float DuckOverSlip = 0.5f;
    const float FollowTime = 2f;
    const float FollowTimeDodging = 8f;
    const string SaveKey = "PoseCalibration.";

    public bool IsCalibrated { get; private set; }
    public float Progress { get; private set; }

    float _fistsUpTime = -1f;
    Vector2 _savedNose = new Vector2(0.5f, 0.3f);
    Vector2 _nose;
    float _headHeight;
    float _slip;
    float _duck;
    float _width = 1f, _height = 1f;
    float _lastTime;

    public void Load()
    {
      if (!PlayerPrefs.HasKey(SaveKey + "Head")) return;
      _headHeight = PlayerPrefs.GetFloat(SaveKey + "Head");
      _savedNose = new Vector2(PlayerPrefs.GetFloat(SaveKey + "NoseX"), PlayerPrefs.GetFloat(SaveKey + "NoseY"));
      _width = 1f;
      IsCalibrated = true;
    }

    public void Recalibrate()
    {
      IsCalibrated = false;
      Progress = 0f;
      _fistsUpTime = -1f;
    }

    public void Calibrate(PoseFrame frame, float time)
    {
      bool fistsUp = frame.IsVisible(BodyJoint.Nose) &&
                     frame.IsVisible(BodyJoint.LeftWrist) && frame.IsVisible(BodyJoint.RightWrist) &&
                     frame.Body(BodyJoint.LeftWrist).y > FistsUpHeight &&
                     frame.Body(BodyJoint.RightWrist).y > FistsUpHeight;
      if (!fistsUp)
      {
        _fistsUpTime = -1f;
        Progress = 0f;
        return;
      }

      if (_fistsUpTime < 0f) _fistsUpTime = time;
      Progress = Mathf.Clamp01((time - _fistsUpTime) / CalibrateTime);
      if (time - _fistsUpTime < CalibrateTime) return;

      _nose = frame.Points[BodyJoint.Nose];
      _headHeight = (frame.ShoulderCenter.y - _nose.y) / frame.Scale;
      _slip = frame.Scale * SlipDistance;
      _duck = frame.Scale * _headHeight * DuckDistance;
      _width = frame.Width;
      _height = frame.Height;
      _lastTime = time;
      IsCalibrated = true;

      PlayerPrefs.SetFloat(SaveKey + "Head", _headHeight);
      PlayerPrefs.SetFloat(SaveKey + "NoseX", _nose.x / _width);
      PlayerPrefs.SetFloat(SaveKey + "NoseY", _nose.y / _height);
      PlayerPrefs.Save();
    }

    public PoseAction Detect(PoseFrame frame, float time)
    {
      if (!frame.IsVisible(BodyJoint.Nose)) return PoseAction.None;

      if (_width <= 1f)
      {
        _width = frame.Width;
        _height = frame.Height;
        _nose = new Vector2(_savedNose.x * _width, _savedNose.y * _height);
        _lastTime = time;
      }

      _slip = frame.Scale * SlipDistance;
      _duck = frame.Scale * _headHeight * DuckDistance;

      Vector2 nose = frame.Points[BodyJoint.Nose];
      float side = nose.x - _nose.x;
      float down = nose.y - _nose.y;

      PoseAction action = PoseAction.None;
      if (down >= _duck && down >= Mathf.Abs(side) * DuckOverSlip) action = PoseAction.Duck;
      else if (side <= -_slip) action = PoseAction.LeftSlip;
      else if (side >= _slip) action = PoseAction.RightSlip;

      float follow = action == PoseAction.None ? FollowTime : FollowTimeDodging;
      _nose = Vector2.Lerp(_nose, nose, (time - _lastTime) / follow);
      _lastTime = time;
      return action;
    }

    public Vector3 GuideLines => new Vector3((_nose.x - _slip) / _width, (_nose.x + _slip) / _width, (_nose.y + _duck) / _height);
  }
}

// Copyright (c) 2023 homuler. Derived from the MIT-licensed MediaPipe sample.
using System;
using System.Collections;
using System.Text;
using Mediapipe.Tasks.Core;
using Mediapipe.Tasks.Vision.PoseLandmarker;
using Mediapipe.Unity;
using Mediapipe.Unity.Sample;
using UnityEngine;
using UnityEngine.Rendering;
using TextureFramePool = Mediapipe.Unity.Experimental.TextureFramePool;

namespace Mori.PoseDetection
{
  /// <summary>CPUAsync live-stream detection, independent of screen and drawing components.</summary>
  public class PoseDetectionRunner : BaseRunner
  {
    public enum Model { Lite, Full, Heavy }
    [SerializeField] private Model _model = Model.Full;
    [SerializeField, Min(1)] private int _numPoses = 1;
    [SerializeField, Range(0, 1)] private float _minDetectionConfidence = 0.5f;
    [SerializeField, Range(0, 1)] private float _minPresenceConfidence = 0.5f;
    [SerializeField, Range(0, 1)] private float _minTrackingConfidence = 0.5f;

    public event Action<ImageSource> SourceReady;
    public event Action SourceStopped;
    /// <summary>Main-thread event. CloneTo your own buffer to retain results beyond this callback.</summary>
    public event Action<PoseLandmarkerResult, long> ResultReceived;
    public ImageSource Source { get; private set; }
    public PoseLandmarkerResult LatestResult => _publishedResult;
    public long LatestTimestamp { get; private set; } = -1;
    public PoseCatalog Catalog { get; } = new PoseCatalog();

    private readonly object _resultLock = new object();
    private PoseLandmarkerResult _pendingResult;
    private PoseLandmarkerResult _publishedResult;
    private long _pendingTimestamp;
    private bool _hasPendingResult;
    private bool _acceptResults;
    private PoseLandmarker _task;
    private TextureFramePool _frames;
    private Coroutine _routine;
    private long _lastSubmittedTimestamp = -1;
    
    [SerializeField] private bool _debugPose = true;
    [SerializeField] private bool _debugFullBody;
    private long _lastDebugTimestamp = -1;
    private long _lastBodyLogTimestamp = -1;

    public override void Play()
    {
      Stop();
      base.Play();
      _lastSubmittedTimestamp = -1;
      lock (_resultLock) { _acceptResults = true; }
      _routine = StartCoroutine(Run());
    }

    public override void Pause()
    {
      base.Pause();
      Source?.Pause();
    }

    public override void Resume()
    {
      base.Resume();
      if (Source != null) StartCoroutine(Source.Resume());
    }

    public override void Stop()
    {
      base.Stop();
      lock (_resultLock)
      {
        _acceptResults = false;
        _hasPendingResult = false;
      }
      if (_routine != null) StopCoroutine(_routine);
      _routine = null;
      _task?.Close();
      _task = null;
      _frames?.Dispose();
      _frames = null;
      var source = Source;
      Source = null;
      source?.Stop();
      _pendingResult = default;
      _publishedResult = default;
      LatestTimestamp = -1;
      _lastDebugTimestamp = -1;
      _lastBodyLogTimestamp = -1;
      Catalog.Reset();
      if (source != null) SourceStopped?.Invoke();
    }

    private void OnDisable() => Stop();

    private IEnumerator Run()
    {
      var modelPath = _model switch
      {
        Model.Lite => "pose_landmarker_lite.bytes",
        Model.Heavy => "pose_landmarker_heavy.bytes",
        _ => "pose_landmarker_full.bytes"
      };
      yield return AssetLoader.PrepareAssetAsync(modelPath);
      var options = new PoseLandmarkerOptions(
        new BaseOptions(BaseOptions.Delegate.CPU, modelAssetPath: modelPath),
        runningMode: Mediapipe.Tasks.Vision.Core.RunningMode.LIVE_STREAM,
        numPoses: Mathf.Max(1, _numPoses),
        minPoseDetectionConfidence: _minDetectionConfidence,
        minPosePresenceConfidence: _minPresenceConfidence,
        minTrackingConfidence: _minTrackingConfidence,
        outputSegmentationMasks: false,
        resultCallback: OnDetectionOutput);
      _task = PoseLandmarker.CreateFromOptions(options);
      Source = ImageSourceProvider.ImageSource;
      if (Source == null)
      {
        Debug.LogError("Pose detection needs an image source.", this);
        Stop();
        yield break;
      }
      yield return Source.Play();
      if (!Source.isPrepared)
      {
        Debug.LogError("Failed to start the pose image source.", this);
        Stop();
        yield break;
      }
      _frames = new TextureFramePool(Source.textureWidth, Source.textureHeight, TextureFormat.RGBA32, 10);
      SourceReady?.Invoke(Source);
      var transformOptions = Source.GetTransformationOptions();
      var processingOptions = new Mediapipe.Tasks.Vision.Core.ImageProcessingOptions(rotationDegrees: 0);
      AsyncGPUReadbackRequest request = default;
      var waitForReadback = new WaitUntil(() => request.done);
      var waitForFrame = new WaitForEndOfFrame();
      var waitWhilePaused = new WaitWhile(() => isPaused);

      while (true)
      {
        if (isPaused) yield return waitWhilePaused;
        if (!_frames.TryGetTextureFrame(out var frame))
        {
          yield return waitForFrame;
          continue;
        }
        request = frame.ReadTextureAsync(Source.GetCurrentTexture(), transformOptions.flipHorizontally, transformOptions.flipVertically);
        yield return waitForReadback;
        if (request.hasError)
        {
          frame.Release();
          Debug.LogWarning("Failed to read a camera frame.", this);
          continue;
        }
        using var image = frame.BuildCPUImage();
        frame.Release();
        var timestamp = Math.Max(GetCurrentTimestampMillisec(), _lastSubmittedTimestamp + 1);
        _task.DetectAsync(image, timestamp, processingOptions);
        _lastSubmittedTimestamp = timestamp;
      }
    }

    // MediaPipe calls from a worker thread. Copy before its result buffer is reused.
    private void OnDetectionOutput(PoseLandmarkerResult result, Mediapipe.Image image, long timestamp)
    {
      lock (_resultLock)
      {
        if (!_acceptResults) return;
        result.CloneTo(ref _pendingResult);
        _pendingTimestamp = timestamp;
        _hasPendingResult = true;
      }
    }

    private void Update()
    {
      lock (_resultLock)
      {
        if (!_hasPendingResult) return;
        // Worker and listeners use separate buffers; reuse both without a per-frame allocation.
        (_pendingResult, _publishedResult) = (_publishedResult, _pendingResult);
        LatestTimestamp = _pendingTimestamp;
        _hasPendingResult = false;
      }

      bool mirrored = Source?.isFrontFacing == true;
      ElbowAngle(_publishedResult, LatestTimestamp, mirrored);
      Catalog.Evaluate(_publishedResult, LatestTimestamp, mirrored);
      if (_debugFullBody) LogFullBody(_publishedResult, LatestTimestamp, mirrored);
      ResultReceived?.Invoke(_publishedResult, LatestTimestamp);
    }

    private void LogFullBody(PoseLandmarkerResult result, long timestamp, bool mirrored)
    {
      if (_lastBodyLogTimestamp >= 0 && timestamp - _lastBodyLogTimestamp < 67) return;
      _lastBodyLogTimestamp = timestamp;

      var poses = result.poseWorldLandmarks;
      var joints = poses != null && poses.Count > 0 ? poses[0].landmarks : null;
      if (joints == null || joints.Count == 0) return;

      var log = new StringBuilder(1800).Append($"[PoseBody] t={timestamp} ms");
      int leftOffset = mirrored ? 1 : 0;
      int rightOffset = 1 - leftOffset;
      if (PoseCatalog.TryGetPoint(joints, 11 + leftOffset, out var leftShoulder) &&
          PoseCatalog.TryGetPoint(joints, 11 + rightOffset, out var rightShoulder))
      {
        float width = Vector3.Distance(leftShoulder, rightShoulder);
        if (width > 0.001f)
        {
          if (PoseCatalog.TryGetPoint(joints, 15 + leftOffset, out var leftWrist, PoseCatalog.PunchMinWristVisibility))
            log.Append($" L depth={(leftShoulder.z - leftWrist.z) / width:F2} reach={Vector3.Distance(leftShoulder, leftWrist) / width:F2}");
          if (PoseCatalog.TryGetPoint(joints, 15 + rightOffset, out var rightWrist, PoseCatalog.PunchMinWristVisibility))
            log.Append($" R depth={(rightShoulder.z - rightWrist.z) / width:F2} reach={Vector3.Distance(rightShoulder, rightWrist) / width:F2}");
        }
      }

      for (int i = 0; i < joints.Count; i++)
      {
        var joint = joints[i];
        log.Append($"\n{i:D2} x={joint.x:F3} y={joint.y:F3} z={joint.z:F3} visibility={joint.visibility:F2}");
      }
      Debug.Log(log.ToString(), this);
    }

    private void ElbowAngle(PoseLandmarkerResult result, long timestamp, bool mirrored)
    {
      if (!_debugPose || (_lastDebugTimestamp >= 0 && timestamp - _lastDebugTimestamp < 500))
        return;

      var poses = result.poseWorldLandmarks;
      if (poses == null || poses.Count == 0)
        return;

      var joints = poses[0].landmarks;
      int leftOffset = mirrored ? 1 : 0;
      if (!PoseCatalog.TryGetPoint(joints, 11 + leftOffset, out var shoulder) ||
          !PoseCatalog.TryGetPoint(joints, 13 + leftOffset, out var elbow) ||
          !PoseCatalog.TryGetPoint(joints, 15 + leftOffset, out var wrist))
        return;

      var upperArm = shoulder - elbow;
      var forearm = wrist - elbow;

      float angle = Vector3.Angle(upperArm, forearm);
      _lastDebugTimestamp = timestamp;
      Debug.Log($"팔꿈치 각도={angle:F1}°");
    }
  }
}

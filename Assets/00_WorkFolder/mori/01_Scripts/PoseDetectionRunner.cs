// Copyright (c) 2023 homuler. Derived from the MIT-licensed MediaPipe sample.
using System;
using System.Collections;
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
    private long _lastDebugTimestamp = -1;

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

      DebugPose(_publishedResult, LatestTimestamp);
      ResultReceived?.Invoke(_publishedResult, LatestTimestamp);
    }
    
    private void DebugPose(PoseLandmarkerResult result, long timestamp)
    {
      if (!_debugPose)
        return;

      // 매 프레임 출력하면 Console이 너무 빠르게 쌓이므로 제한합니다.
      if (_lastDebugTimestamp >= 0 &&
          timestamp - _lastDebugTimestamp < 500)
        return;

      _lastDebugTimestamp = timestamp;

      if (result.poseWorldLandmarks == null ||
          result.poseWorldLandmarks.Count == 0)
      {
        Debug.Log("[Pose] 사람이 감지되지 않음");
        return;
      }

      var joints = result.poseWorldLandmarks[0].landmarks;
      if (joints == null || joints.Count <= 15)
        return;

      var shoulder = joints[11];
      var elbow = joints[13];
      var wrist = joints[15];

      // 가려진 관절의 각도는 신뢰하기 어렵습니다.
      const float minVisibility = 0.5f;
      if ((shoulder.visibility ?? 0f) < minVisibility ||
          (elbow.visibility ?? 0f) < minVisibility ||
          (wrist.visibility ?? 0f) < minVisibility)
      {
        Debug.Log("[Pose] 오른팔 관절이 잘 보이지 않음");
        return;
      }

      var a = new Vector3(shoulder.x, shoulder.y, shoulder.z);
      var b = new Vector3(elbow.x, elbow.y, elbow.z);
      var c = new Vector3(wrist.x, wrist.y, wrist.z);

      var upperArm = a - b;
      var forearm = c - b;

      if (upperArm.sqrMagnitude < 0.000001f ||
          forearm.sqrMagnitude < 0.000001f)
        return;

      float angle = Vector3.Angle(upperArm, forearm);

      Debug.Log(
        $"[Pose / 오른팔] " +
        $"어깨={a.ToString("F3")}, " +
        $"팔꿈치={b.ToString("F3")}, " +
        $"손목={c.ToString("F3")}, " +
        $"팔꿈치 각도={angle:F1}°");
    }
  }
}

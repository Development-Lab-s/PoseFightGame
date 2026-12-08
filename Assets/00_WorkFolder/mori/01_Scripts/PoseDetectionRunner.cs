#if MEDIAPIPE_PRESENT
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
    public PoseCatalog Catalog { get; } = new PoseCatalog();

    internal double SecondsSinceFrame(long timestamp)
      => Math.Max(0L, GetCurrentTimestampMillisec() - timestamp) / 1000.0;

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
        var timestamp = Math.Max(GetCurrentTimestampMillisec(), _lastSubmittedTimestamp + 1);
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
      Catalog.Evaluate(_publishedResult, LatestTimestamp, mirrored);
      ResultReceived?.Invoke(_publishedResult, LatestTimestamp);
    }
  }
}

#else
namespace Mori.PoseDetection
{
  public class PoseDetectionRunner : UnityEngine.MonoBehaviour
  {
    public PoseCatalog Catalog { get; } = new PoseCatalog();
    internal double SecondsSinceFrame(long timestamp) => 0d;
  }
}
#endif

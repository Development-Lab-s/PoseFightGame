using System;
using _00_WorkFolder.JUN.Script.Music;
using UnityEngine;
using UnityEngine.Playables;

[RequireComponent(typeof(PlayableDirector))]
public class MusicPlayer : MonoBehaviour, INotificationReceiver
{
    [SerializeField] private MusicData _musicData;
    [SerializeField] private bool _playOnStart = true;

    public MusicData Data => _musicData;
    public event Action<Pattern, double> PatternReached;

    // Use this player's Start or Play to begin playback.
    private void Reset() => GetComponent<PlayableDirector>().playOnAwake = false;
    private void Awake() => GetComponent<PlayableDirector>().playOnAwake = false;

    private void Start()
    {
        if (_playOnStart && _musicData != null)
            Play();
    }

    public void Play()
    {
        var director = GetComponent<PlayableDirector>();
        director.Stop(); // Reset one-shot markers before replaying.

        if (_musicData == null || _musicData.Timeline == null)
        {
            Debug.LogWarning("Assign MusicData with a Timeline before playing.", this);
            return;
        }

        director.playableAsset = _musicData.Timeline;
        director.timeUpdateMode = DirectorUpdateMode.DSPClock;
        director.extrapolationMode = DirectorWrapMode.None;
        director.initialTime = 0.0;
        director.time = 0.0;
        director.Play();
    }

    // The main Markers track sends its notifications to the Director's GameObject.
    public void OnNotify(Playable origin, INotification notification, object context)
    {
        if (!Application.isPlaying || !isActiveAndEnabled || _musicData == null ||
            notification is not PatternMarker marker)
            return;

        Pattern pattern = marker.Pattern;
        if (pattern == null)
        {
            Debug.LogWarning($"Assign a pattern to the marker at {marker.time:F3}s.", this);
            return;
        }

        // Share the authored target time, even when the frame receives it slightly later.
        PatternReached?.Invoke(pattern, marker.time);
        Debug.Log($"{pattern.name} | target {marker.time:F3}s", this);
    }
}

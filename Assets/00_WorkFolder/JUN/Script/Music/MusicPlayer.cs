using System;
using _00_WorkFolder.JUN.Script.Music;
using UnityEngine;

public class MusicPlayer : MonoBehaviour
{
    private MusicData _musicData;
    private AudioClip _clip;
    private double _bpm;
    private double _firstBeatOffset;
    private float _songTime;

    public void SetMusicData(MusicData musicData)
    {
        _musicData = musicData;
        
        _clip = _musicData.Clip;
        _bpm = _musicData.BPM;
        _songTime = _musicData.songTime - _musicData.firstBeatOffset;

        MusicStart();
    }

    private void MusicStart()
    {
        _musicDate;
    }

    private bool _isPlaying = false;
    private void Update()
    {
        if (!_isPlaying) return;
        
        double secondsPerBeat = 60.0 / _bpm;
        double beatPosition = (_songTime - _firstBeatOffset) / secondsPerBeat;
    }

    public void Stop()
    {
        _isPlaying = false;
    }

    public void Play()
    {
        _isPlaying = true;
    }
}

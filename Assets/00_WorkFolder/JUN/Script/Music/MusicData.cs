using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Timeline;

namespace _00_WorkFolder.JUN.Script.Music
{
    [CreateAssetMenu(fileName = "MusicData", menuName = "SO/MusicDataSO")]
    public class MusicData : ScriptableObject
    {
        [SerializeField] private TimelineAsset _timeline;
        [SerializeField, Min(1f)] private double _bpm = 100.0;
        [SerializeField, Min(0f)] private double _firstBeatOffset;
        [SerializeField] private bool _loop;

        public TimelineAsset Timeline => _timeline;
        public double BPM => _bpm;
        public bool Loop => _loop;

        public double SnapToHalfBeat(double time)
        {
            double halfBeatSeconds = 60.0 / _bpm / 2.0;
            double halfBeats = (time - _firstBeatOffset) / halfBeatSeconds;
            double nearestHalfBeat = Math.Round(halfBeats, MidpointRounding.AwayFromZero);
            double snappedTime = _firstBeatOffset + nearestHalfBeat * halfBeatSeconds;

            // Timeline markers start at zero, so use the next grid point if needed.
            if (snappedTime < 0.0) snappedTime += halfBeatSeconds;
            return snappedTime;
        }

#if UNITY_EDITOR
        // MusicData 인스펙터 ⋮ 메뉴 → 타임라인에 올린 노래로 BPM과 첫 박 위치를 재서 채운다.
        [ContextMenu("Detect BPM and First Beat")]
        private void DetectBeat()
        {
            var audio = _timeline == null ? null : _timeline.GetOutputTracks().OfType<AudioTrack>()
                .SelectMany(track => track.GetClips())
                .FirstOrDefault(c => c.asset is AudioPlayableAsset { clip: not null });
            var clip = (audio?.asset as AudioPlayableAsset)?.clip;
            var samples = clip == null ? null : new float[clip.samples * clip.channels];
            if (clip == null || !clip.LoadAudioData() || !clip.GetData(samples, 0))
            {
                Debug.LogWarning("타임라인 Audio Track에 노래를 올리고, 오디오 Load Type을 Decompress On Load로 해주세요.", this);
                return;
            }

            var (bpm, offset) = FindBeat(samples, clip.channels, clip.frequency);
            UnityEditor.Undo.RecordObject(this, "Detect BPM");
            _bpm = Math.Round(bpm, 2);
            _firstBeatOffset = audio.start - audio.clipIn + offset;
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"[MusicData] {clip.name}: {_bpm} BPM, 첫 박 {_firstBeatOffset:F3}s", this);
        }

        private static (double Bpm, double Offset) FindBeat(float[] samples, int channels, int frequency)
        {
            // 1) 박이 치면 소리가 확 커진다 → 짧은 구간(256샘플)마다 직전보다 커진 양을 기록.
            const int Hop = 256;
            double hopSec = (double)Hop / frequency;
            int step = Hop * channels;
            var onset = new float[samples.Length / step];
            float previous = 0f;
            for (int i = 0; i < onset.Length; i++)
            {
                float loud = 0f;
                for (int j = i * step; j < (i + 1) * step; j++) loud += Math.Abs(samples[j]);
                onset[i] = Math.Max(0f, loud - previous);
                previous = loud;
            }

            // 2) 대략적인 박 간격: 90~180 BPM(한 옥타브라 2배/절반 헷갈림 없음) 중 소리가 가장 잘 반복되는 간격.
            int lag = 0;
            double best = 0;
            for (int l = (int)(60 / 180.0 / hopSec); l <= (int)(60 / 90.0 / hopSec); l++)
            {
                double score = 0;
                for (int i = l; i < onset.Length; i++) score += onset[i] * onset[i - l];
                if (score > best) (best, lag) = (score, l);
            }

            // 3) 정밀 BPM(0.01 단위)과 첫 박: 곡 전체에서 박 자리에 소리가 가장 많이 걸리는 격자.
            double bpm = 0, offset = 0;
            best = 0;
            for (double b = 60 / ((lag + 1) * hopSec); b <= 60 / ((lag - 1) * hopSec); b += 0.01)
            {
                double period = 60 / b / hopSec;
                for (int phase = 0; phase < period; phase++)
                {
                    double score = 0;
                    for (double t = phase; t < onset.Length; t += period) score += onset[(int)t];
                    if (score > best) (best, bpm, offset) = (score, b, phase * hopSec);
                }
            }
            return (bpm, offset);
        }
#endif
    }
}

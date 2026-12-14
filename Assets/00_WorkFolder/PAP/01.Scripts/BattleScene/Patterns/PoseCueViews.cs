using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    public sealed class PoseCueViews : MonoBehaviour
    {
        [Serializable]
        private sealed class Slot
        {
            public RectTransform Punch;
            public RectTransform DeclineCircle;
            public ComicCueArrow Arrow;
            public Image Region;
            public Image Meter;
            public RectTransform LabelFrame;

            [NonSerialized] public Sequence Owner;
            [NonSerialized] public bool Late;
            [NonSerialized] public Vector2 PunchPosition;
            [NonSerialized] public Vector3 CircleStartScale;
            [NonSerialized] public ComicCueRing CircleRing;
        }

        [SerializeField] private Slot[] _slots;

        private static readonly float[] SlotSteps = { 0f, 1f, -1f, 2f, -2f };
        private static readonly Vector2 PunchGap = new Vector2(0.22f, 0f);
        private static readonly Vector2 HookGap = new Vector2(0f, 0.12f);
        private static readonly Vector2 UppercutGap = new Vector2(0.12f, 0f);

        private const float PulseSeconds = 0.14f;
        private const float StayAfterBeat = 0.2f;

        private static readonly Color HookOrange = new Color(1f, 0.55f, 0.2f);
        private static readonly Color UppercutCyan = new Color(0.3f, 0.85f, 1f);
        private static readonly Color DodgeRed = new Color(1f, 0.36f, 0.32f);
        private static readonly Color DodgeShade = new Color(0f, 0f, 0f, 0.35f);

        private Vector2 CanvasSize => ((RectTransform)transform).rect.size;

        private void Awake()
        {
            foreach (Slot slot in _slots)
            {
                slot.PunchPosition = slot.Punch.anchoredPosition;
                slot.CircleStartScale = slot.DeclineCircle.localScale;
                slot.CircleRing = slot.DeclineCircle.GetComponent<ComicCueRing>();
                HideSlot(slot);
            }
        }

        public bool ShowPunch(Sequence sequence, float duration)
        {
            return Show(sequence, duration, PunchGap, (slot, shift, progress, onBeat) =>
            {
                slot.Punch.anchoredPosition = slot.PunchPosition + shift * CanvasSize;
                slot.Punch.gameObject.SetActive(true);
                slot.DeclineCircle.localScale = Vector3.Lerp(slot.CircleStartScale, Vector3.one, progress);
                if (slot.CircleRing != null) slot.CircleRing.SetOnBeat(onBeat);
            });
        }

        public bool ShowHook(Sequence sequence, float duration, bool isLeft)
        {
            Vector2 start = isLeft ? new Vector2(0.21f, 0.43f) : new Vector2(0.79f, 0.43f);
            Vector2 target = isLeft ? new Vector2(0.72f, 0.43f) : new Vector2(0.28f, 0.43f);
            return ShowArrow(sequence, duration, start, target, HookOrange, HookGap);
        }

        public bool ShowUppercut(Sequence sequence, float duration, bool isLeft)
        {
            float x = isLeft ? 0.28f : 0.72f;
            return ShowArrow(sequence, duration, new Vector2(x, 0.13f), new Vector2(x, 0.67f), UppercutCyan, UppercutGap);
        }

        public bool ShowDuck(Sequence sequence, float duration)
        {
            return ShowDodge(sequence, duration, new Vector2(0f, 0.62f), Vector2.one,
                fill => (new Vector2(0f, 1f - fill), Vector2.one));
        }

        public bool ShowSlip(Sequence sequence, float duration, bool isLeft)
        {
            if (isLeft)
                return ShowDodge(sequence, duration, new Vector2(0.56f, 0f), Vector2.one,
                    fill => (new Vector2(1f - fill, 0f), Vector2.one));
            return ShowDodge(sequence, duration, Vector2.zero, new Vector2(0.44f, 1f),
                fill => (Vector2.zero, new Vector2(fill, 1f)));
        }

        public void Hide(Sequence sequence)
        {
            foreach (Slot slot in _slots)
            {
                if (slot.Owner != sequence) continue;
                slot.Owner = null;
                slot.Late = false;
                HideSlot(slot);
            }
        }

        private bool ShowArrow(Sequence sequence, float duration, Vector2 start, Vector2 target, Color tint, Vector2 gap)
        {
            return Show(sequence, duration, gap, (slot, shift, progress, onBeat) =>
                slot.Arrow.Show(start + shift, target + shift, progress, onBeat, tint));
        }

        private bool ShowDodge(Sequence sequence, float duration, Vector2 min, Vector2 max,
            Func<float, (Vector2 Min, Vector2 Max)> fillArea)
        {
            return Show(sequence, duration, Vector2.zero, (slot, shift, progress, onBeat) =>
            {
                Stretch(slot.Region.rectTransform, min, max);
                var (fillMin, fillMax) = fillArea(progress);
                Stretch(slot.Meter.rectTransform, fillMin, fillMax);
                float late = sequence.Elapsed() - duration;
                float pulse = onBeat ? Mathf.Clamp01(1f - late / PulseSeconds) : 0f;
                slot.Region.color = DodgeShade;
                slot.Meter.color = new Color(DodgeRed.r, DodgeRed.g, DodgeRed.b, 0.35f + pulse * 0.3f);
                slot.Region.enabled = true;
                slot.Meter.enabled = progress > 0f;
            });
        }

        private bool Show(Sequence sequence, float duration, Vector2 gap, Action<Slot, Vector2, float, bool> draw)
        {
            if (sequence == null || duration <= 0f) return false;

            sequence.AppendInterval(duration);
            sequence.OnUpdate(() =>
            {
                float elapsed = sequence.Elapsed();
                bool late = elapsed >= duration;
                int index = FindSlot(sequence, late);
                if (index < 0) return;

                Slot slot = _slots[index];
                slot.Late = late;
                if (elapsed > duration + StayAfterBeat)
                {
                    HideSlot(slot);
                    return;
                }
                draw(slot, gap * SlotSteps[index], Mathf.Clamp01(elapsed / duration), late);
            });
            return true;
        }

        private int FindSlot(Sequence sequence, bool late)
        {
            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i].Owner == sequence) return i;

            int pick = -1;
            for (int i = 0; i < _slots.Length && pick < 0; i++)
                if (_slots[i].Owner == null) pick = i;
            for (int i = 0; i < _slots.Length && pick < 0 && !late; i++)
                if (_slots[i].Late) pick = i;
            if (pick < 0) return -1;

            HideSlot(_slots[pick]);
            _slots[pick].Owner = sequence;
            return pick;
        }

        private static void HideSlot(Slot slot)
        {
            slot.Punch.gameObject.SetActive(false);
            slot.Arrow.enabled = false;
            slot.Region.enabled = false;
            slot.Meter.enabled = false;
            slot.LabelFrame.gameObject.SetActive(false);
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}

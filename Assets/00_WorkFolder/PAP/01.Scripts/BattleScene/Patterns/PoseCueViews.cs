using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns
{
    // KJS의 PatternViews와 같은 모양: ShowXXX(sequence, duration)로 패턴 큐를 화면에 띄운다.
    // 큐 그림이 슬롯 5벌 있어서 패턴이 겹치면 같이 보인다 (빌리 진은 최대 4개가 동시에 뜸).
    // 0번 슬롯은 제자리, 1~4번은 양옆(또는 위아래)으로 옮겨서 서로 안 겹치게 한다.
    public sealed class PoseCueViews : MonoBehaviour
    {
        // 큐 그림 한 벌 (씬에 5벌 복사해 둠)
        [Serializable]
        private sealed class Slot
        {
            public RectTransform Punch;           // 잽 과녁 링
            public RectTransform DeclineCircle;   // 과녁으로 줄어드는 링
            public ComicCueArrow Arrow;           // 훅 · 어퍼 화살표
            public Image Region;                  // 피하기 영역
            public Image Meter;                   // 피하기 영역이 차오르는 부분
            public RectTransform LabelFrame;      // 글자 뒤 검은 리본 프레임
            public TMP_Text Label;                // HOOK LEFT 같은 글자 (프레임 안)

            [NonSerialized] public Sequence Owner;   // 이 슬롯을 쓰고 있는 패턴
            [NonSerialized] public bool Late;        // 그 패턴이 타이밍을 지났는지
            [NonSerialized] public Vector2 PunchPosition;
            [NonSerialized] public Vector3 CircleStartScale;
            [NonSerialized] public ComicCueRing CircleRing;
        }

        [SerializeField] private Slot[] _slots;

        // 슬롯마다 옮기는 방향 (화면 비율). 0번 제자리, 1번 +, 2번 -, 3번 ++, 4번 --
        private static readonly float[] SlotSteps = { 0f, 1f, -1f, 2f, -2f };
        private static readonly Vector2 PunchGap = new Vector2(0.22f, 0f);       // 잽 링은 옆으로
        private static readonly Vector2 HookGap = new Vector2(0f, 0.12f);        // 훅 화살표는 위아래로
        private static readonly Vector2 UppercutGap = new Vector2(0.12f, 0f);    // 어퍼 화살표는 옆으로
        private static readonly Vector2 DodgeLabelGap = new Vector2(0f, -0.12f); // 피하기는 글자만 아래로

        private const float LabelPopTime = 0.24f;
        private const float PulseSeconds = 0.14f;
        private const float ArrowLabelHeight = 0.22f;                       // 화살표 글자 높이 (화면 높이 비율)
        private const float LabelEdge = 0.42f;                              // 글자가 가운데에서 갈 수 있는 끝 (화면 비율)
        private static readonly Vector2 DodgeLabelPosition = new Vector2(0f, 42f);

        // 게임 색 (결과창 · HUD와 같은 계열)
        private static readonly Color HookOrange = new Color(1f, 0.55f, 0.2f);
        private static readonly Color UppercutCyan = new Color(0.3f, 0.85f, 1f);
        private static readonly Color DodgeRed = new Color(1f, 0.36f, 0.32f);
        private static readonly Color DodgeShade = new Color(0f, 0f, 0f, 0.35f);   // 피해야 하는 쪽을 어둡게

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
            return Show(sequence, duration, null, Color.white, PunchGap, (slot, shift, progress, onBeat) =>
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
            return ShowArrow(sequence, duration, isLeft ? "HOOK LEFT" : "HOOK RIGHT", start, target, HookOrange, HookGap);
        }

        public bool ShowUppercut(Sequence sequence, float duration, bool isLeft)
        {
            float x = isLeft ? 0.28f : 0.72f;
            return ShowArrow(sequence, duration, isLeft ? "UPPER LEFT" : "UPPER RIGHT",
                new Vector2(x, 0.13f), new Vector2(x, 0.67f), UppercutCyan, UppercutGap);
        }

        public bool ShowDuck(Sequence sequence, float duration)
        {
            return ShowDodge(sequence, duration, "DUCK", new Vector2(0f, 0.62f), Vector2.one,
                fill => (new Vector2(0f, 1f - fill), Vector2.one));
        }

        public bool ShowSlip(Sequence sequence, float duration, bool isLeft)
        {
            // 왼쪽으로 피하라 = 오른쪽에서 공격이 온다 → 오른쪽 영역이 찬다
            if (isLeft)
                return ShowDodge(sequence, duration, "SLIP LEFT", new Vector2(0.56f, 0f), Vector2.one,
                    fill => (new Vector2(1f - fill, 0f), Vector2.one));
            return ShowDodge(sequence, duration, "SLIP RIGHT", Vector2.zero, new Vector2(0.44f, 1f),
                fill => (Vector2.zero, new Vector2(fill, 1f)));
        }

        // 패턴이 끝났을 때 (맞췄거나 시간이 지남). 그 패턴이 쓰던 슬롯을 비운다.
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

        private bool ShowArrow(Sequence sequence, float duration, string label, Vector2 start, Vector2 target, Color tint, Vector2 gap)
        {
            return Show(sequence, duration, label, tint, gap, (slot, shift, progress, onBeat) =>
            {
                Vector2 size = slot.Arrow.rectTransform.rect.size;
                // 글자는 화면 밖으로 안 나가게
                Vector2 labelPosition = Vector2.up * ArrowLabelHeight + shift;
                labelPosition.x = Mathf.Clamp(labelPosition.x, -LabelEdge, LabelEdge);
                labelPosition.y = Mathf.Clamp(labelPosition.y, -LabelEdge, LabelEdge);
                slot.LabelFrame.anchoredPosition = labelPosition * size;
                slot.Arrow.Show(start + shift, target + shift, progress, onBeat, tint);
            });
        }

        private bool ShowDodge(Sequence sequence, float duration, string label, Vector2 min, Vector2 max,
            Func<float, (Vector2 Min, Vector2 Max)> fillArea)
        {
            return Show(sequence, duration, label, DodgeRed, DodgeLabelGap, (slot, shift, progress, onBeat) =>
            {
                slot.LabelFrame.anchoredPosition = DodgeLabelPosition + shift * CanvasSize;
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

        // KJS PatternViews.Show와 같은 역할: duration만큼 기다리는 동안 매 프레임 draw(슬롯, 옮길 거리, 진행도 0~1, 타이밍 지남)
        private bool Show(Sequence sequence, float duration, string label, Color labelColor, Vector2 gap,
            Action<Slot, Vector2, float, bool> draw)
        {
            if (sequence == null || duration <= 0f) return false;

            sequence.AppendInterval(duration);
            sequence.OnUpdate(() =>
            {
                float elapsed = sequence.Elapsed();
                bool late = elapsed >= duration;
                int index = FindSlot(sequence, late);
                if (index < 0) return;   // 슬롯이 다 차 있으면 이번 프레임은 못 그림

                Slot slot = _slots[index];
                slot.Late = late;
                draw(slot, gap * SlotSteps[index], Mathf.Clamp01(elapsed / duration), late);
                if (label != null) ShowLabel(slot, label, labelColor, elapsed);
            });
            return true;
        }

        // 이 패턴이 쓰는 슬롯 번호. 처음이면 빈 슬롯을 잡음
        // 빈 슬롯이 없으면 타이밍이 이미 지난 패턴의 슬롯을 가져옴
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

        // 검은 리본 프레임에 색 글자가 "뿅" 하고 커지며 나타남
        private static void ShowLabel(Slot slot, string label, Color color, float elapsed)
        {
            float pop = Mathf.Clamp01(elapsed / LabelPopTime);
            slot.Label.text = label;
            slot.Label.color = color;
            slot.LabelFrame.localScale = Vector3.one * (Mathf.Lerp(0.7f, 1f, pop) + Mathf.Sin(Mathf.PI * pop) * 0.3f);
            slot.LabelFrame.gameObject.SetActive(true);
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

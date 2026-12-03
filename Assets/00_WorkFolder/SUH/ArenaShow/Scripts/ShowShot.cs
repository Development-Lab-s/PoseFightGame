using System;
using UnityEngine;
using UnityEngine.Events;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts
{
    public enum ShotTransition { Cut, FadeFromBlack, DipToBlack, WhiteFlash, Blend }

    public enum FlashFocusMode { None, Camera, LookTarget, Custom }

    [Serializable]
    public sealed class ShotEvent
    {
        public float time;
        public UnityEvent action = new();
    }

    [Serializable]
    public sealed class LowerThird
    {
        public bool show;
        public float delay = .6f;
        public float hold = 3.5f;
        public string label = "CHALLENGER";
        public string title = "PLAYER";
        public string subtitle = "";
        public Color accent = new(.25f, .55f, 1f);
    }

    [Serializable]
    public sealed class ShowShot
    {
        public string name = "Shot";
        public float duration = 4f;
        public Transform[] path = Array.Empty<Transform>();
        public AnimationCurve ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        public Transform lookAt;
        public Vector2 fov = new(50f, 50f);
        public float walkBob;
        public float stepsPerSecond = 1.8f;
        public float handheld = .2f;
        public ShotTransition transition = ShotTransition.Cut;
        public float transitionTime = .5f;
        public float flashRate = 4f;
        public int flashBurst;
        public FlashFocusMode flashFocus = FlashFocusMode.None;
        public Transform flashFocusTarget;
        public float flashFocusRadius = 22f;
        public float flashFocusBias = .6f;
        public bool followSpot;
        public Transform followSpotTarget;
        public LowerThird lowerThird = new();
        public ShotEvent[] events = Array.Empty<ShotEvent>();
    }
}

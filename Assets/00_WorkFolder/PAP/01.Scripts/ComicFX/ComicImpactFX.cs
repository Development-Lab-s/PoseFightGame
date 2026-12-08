using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace _00_WorkFolder.PAP._01.Scripts.ComicFX
{
    // Spawns the comic drawings (smoke, fire, ink, words...) at the impact point and plays the MMF_Player
    // for that judgement. Everything that is "feel" - camera shake, flash, impact frame, enemy knockback,
    // UI shake, the judgement stamp - lives in the MMF_Players so it can be tuned in the inspector.
    // Strike (player lands a punch, health goes up) / Hit (enemy lands a punch, OnPlayerHit).
    public sealed class ComicImpactFX : MonoBehaviour
    {
        [SerializeField] private HealthSystem health;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Transform enemyFocus;
        [SerializeField] private RectTransform fxRoot;
        [SerializeField] private ComicSpeedLines speedLines;
        [SerializeField] private ComicStreakLines streakLines;
        [SerializeField] private RgbSplitDirector rgbSplit;

        [Header("Feel")]
        [SerializeField] private MMF_Player[] strikeFeedbacks; // bad, good, perfect
        [SerializeField] private MMF_Player hitFeedback;

        [Header("Judgement stamp (animated by the MMF_Players)")]
        [SerializeField] private RectTransform stamp;
        [SerializeField] private RawImage[] stampStars;

        [Header("Piece pools")]
        [SerializeField] private ComicFxPiece[] smoke;
        [SerializeField] private ComicFxPiece[] fire;
        [SerializeField] private ComicFxPiece[] swooshes;
        [SerializeField] private ComicFxPiece[] inkSwirls;
        [SerializeField] private ComicFxPiece[] shards;
        [SerializeField] private ComicFxPiece[] flecks;
        [SerializeField] private ComicFxPiece[] sparkles;
        [SerializeField] private ComicFxPiece[] rays;

        [Header("Sound effect words")]
        [SerializeField] private ComicFxPiece word;
        [SerializeField] private RawImage wordImage;
        [SerializeField] private Texture[] strikeWords; // bad, good, perfect
        [SerializeField] private Texture[] hitWords;

        private const int WeakAmount = 1;
        private const int PerfectAmount = 7;
        private const float FocusHeight = 1.35f;
        private const float WordLift = 120f;
        private const float StampDrop = 250f;

        private static readonly Color White = Color.white;
        private static readonly Color StrikeLines = new Color32(16, 8, 22, 235);
        private static readonly Color HitLines = new Color32(110, 6, 18, 225);
        private static readonly Color LineAccent = new Color32(225, 252, 255, 255);
        private static readonly Color HitLineAccent = new Color32(255, 214, 200, 255);
        private static readonly Color HitSmoke = new Color32(255, 226, 226, 255);

        private readonly int[] _cursor = new int[9];
        private int _lastHealth = -1;
        private int _testStep;
        private float _side = 1f;

        private void OnEnable()
        {
            health.OnHealthBarChanged.AddListener(OnHealthChanged);
            health.OnPlayerHit.AddListener(PlayHit);
        }

        private void OnDisable()
        {
            health.OnHealthBarChanged.RemoveListener(OnHealthChanged);
            health.OnPlayerHit.RemoveListener(PlayHit);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            // Test keys do not touch health, so they kick the RGB split themselves.
            if (keyboard.fKey.wasPressedThisFrame)
            {
                int amount = new[] { 1, 3, 7 }[_testStep++ % 3];
                rgbSplit.Punch(amount);
                PlayStrike(amount);
            }
            if (keyboard.hKey.wasPressedThisFrame)
            {
                rgbSplit.Hit();
                PlayHit(3);
            }
        }

        private void OnHealthChanged(int current, int max)
        {
            int gained = _lastHealth < 0 ? 0 : current - _lastHealth;
            _lastHealth = current;
            if (gained > 0) PlayStrike(gained);
        }

        public void PlayStrike(int amount)
        {
            float s = Mathf.InverseLerp(WeakAmount, PerfectAmount, amount);
            int grade = amount >= PerfectAmount ? 2 : amount > WeakAmount ? 1 : 0;
            Vector2 screen = EnemyScreenPoint();
            Vector2 p = ToLocal(screen);
            _side = -_side;

            speedLines.color = StrikeLines;
            speedLines.Accent = LineAccent;
            speedLines.Play(screen, s);
            if (grade >= 1) Streaks(screen, s, _side, StrikeLines, LineAccent);

            Ink(p, s);
            if (grade >= 1) Fire(p, s);
            if (grade == 2) Swooshes(p);
            Smoke(p, 3 + grade * 2, s, White);
            Shards(p, 4 + grade * 2, s);
            Flecks(p, 4 + grade * 4, s);
            if (grade >= 1) Sparkles(p, 2 + grade * 2, s);
            if (grade == 2) Rays(p);
            Word(p, strikeWords[grade], s);

            PrepareStamp(p);
            strikeFeedbacks[grade].PlayFeedbacks();
        }

        public void PlayHit(int damageTaken)
        {
            float s = Mathf.InverseLerp(WeakAmount, PerfectAmount, damageTaken);
            Vector2 screen = new Vector2(Screen.width * Random.Range(.42f, .58f), Screen.height * Random.Range(.42f, .56f));
            Vector2 p = ToLocal(screen);

            speedLines.color = HitLines;
            speedLines.Accent = HitLineAccent;
            speedLines.Play(screen, s);
            Streaks(screen, s, screen.x < Screen.width * .5f ? 1f : -1f, HitLines, HitLineAccent);

            Ink(p, s);
            Smoke(p, 4, s, HitSmoke);
            Shards(p, 6, s);
            Word(p, hitWords[Random.Range(0, hitWords.Length)], s);

            PrepareStamp(p);
            hitFeedback.PlayFeedbacks();
        }

        // The stamp's slam/fade/star pops are MMF feedbacks; only its position and hidden stars are set here.
        private void PrepareStamp(Vector2 p)
        {
            stamp.anchoredPosition = p + new Vector2(Random.Range(-30f, 30f), -StampDrop);
            foreach (RawImage star in stampStars) star.rectTransform.localScale = Vector3.zero;
        }

        // ------------------------------------------------------------------ drawings

        private void Streaks(Vector2 screen, float s, float direction, Color ink, Color accent)
        {
            streakLines.color = ink;
            streakLines.Accent = accent;
            streakLines.Direction = direction;
            streakLines.Play(screen, s);
        }

        private void Ink(Vector2 p, float s)
        {
            Next(inkSwirls, 0).Play(p, Vector2.zero, .55f, Mathf.Lerp(.95f, 1.25f, s),
                Random.Range(-12f, 12f), Random.Range(-25f, 25f), .5f, .35f, White);
        }

        private void Fire(Vector2 p, float s)
        {
            int count = s > .9f ? 2 : 1;
            for (int i = 0; i < count; i++)
                Next(fire, 1).Play(p + Random.insideUnitCircle * 30f, Random.insideUnitCircle * 40f,
                    .3f, Mathf.Lerp(.8f, 1.2f, s), Random.Range(0f, 360f), Random.Range(-40f, 40f), .48f, .25f, White, i * .04f);
        }

        // Two flame arcs curling around the target in opposite directions.
        private void Swooshes(Vector2 p)
        {
            float tilt = Random.Range(-20f, 20f);
            Next(swooshes, 2).Play(p + new Vector2(0f, 60f), Vector2.zero, .6f, 1.15f, tilt, -50f, .5f, .3f, White);
            Next(swooshes, 2).Play(p + new Vector2(0f, -60f), Vector2.zero, .6f, 1.15f, tilt + 180f, -50f, .5f, .3f, White, .03f);
        }

        private void Smoke(Vector2 p, int count, float s, Color tint)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Direction(i, count);
                Next(smoke, 3).Play(p + dir * 40f, dir * Random.Range(120f, 260f) + Vector2.up * 40f,
                    .3f, Random.Range(.8f, 1.25f) * Mathf.Lerp(.8f, 1.1f, s), Random.Range(0f, 360f),
                    Random.Range(-30f, 30f), Random.Range(.6f, .8f), .3f, tint, Random.Range(0f, .06f));
            }
        }

        // Black splinters fly outward, tip first.
        private void Shards(Vector2 p, int count, float s)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Direction(i, count);
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                Next(shards, 4).Play(p + dir * Random.Range(150f, 210f), dir * Random.Range(90f, 170f),
                    .4f, Random.Range(.8f, 1.2f) * Mathf.Lerp(.85f, 1.15f, s), angle, 0f, .34f, .4f, White);
            }
        }

        private void Flecks(Vector2 p, int count, float s)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Direction(i, count);
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                Next(flecks, 5).Play(p + dir * 60f, dir * Random.Range(260f, 480f) * Mathf.Lerp(.8f, 1.2f, s),
                    Random.Range(.8f, 1.2f), .3f, angle, 0f, Random.Range(.3f, .42f), .5f, White);
            }
        }

        private void Sparkles(Vector2 p, int count, float s)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 offset = new Vector2(Random.Range(-1f, 1f) * 300f, Random.Range(-.6f, 1f) * 220f);
                Next(sparkles, 6).Play(p + offset, Vector2.zero, 0f, Random.Range(.6f, 1.3f) * Mathf.Lerp(.9f, 1.2f, s),
                    Random.Range(-15f, 15f), Random.Range(-40f, 40f), .55f, .45f, White, i * .045f);
            }
        }

        // Crossing lens streaks for a perfect hit.
        private void Rays(Vector2 p)
        {
            float a = Random.Range(10f, 40f);
            Next(rays, 7).Play(p, Vector2.zero, .2f, 1.3f, a, 6f, .36f, .3f, White);
            Next(rays, 7).Play(p, Vector2.zero, .2f, 1f, a - Random.Range(60f, 110f), -6f, .36f, .3f, White, .03f);
        }

        // The word slams in big, vibrates, drifts and then erodes away.
        private void Word(Vector2 p, Texture texture, float s)
        {
            wordImage.texture = texture;
            float size = Mathf.Lerp(.8f, 1.15f, s);
            word.Play(p + new Vector2(Random.Range(-40f, 40f), WordLift), new Vector2(50f, 18f),
                size * 2.1f, size, Random.Range(-10f, 6f), 2f, .8f, .65f, White, 0f, Mathf.Lerp(10f, 22f, s));
        }

        // ------------------------------------------------------------------ helpers

        private ComicFxPiece Next(ComicFxPiece[] pool, int slot)
        {
            ComicFxPiece piece = pool[_cursor[slot] % pool.Length];
            _cursor[slot]++;
            return piece;
        }

        private static Vector2 Direction(int i, int count)
        {
            float a = (i + Random.Range(-.35f, .35f)) * Mathf.PI * 2f / count + Random.Range(0f, .3f);
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .8f);
        }

        private Vector2 ToLocal(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(fxRoot, screen, null, out Vector2 local);
            return local;
        }

        private Vector2 EnemyScreenPoint()
        {
            Vector3 p = worldCamera.WorldToScreenPoint(enemyFocus.position + Vector3.up * FocusHeight);
            if (p.z <= 0f) return new Vector2(Screen.width * .5f, Screen.height * .5f);
            return new Vector2(Mathf.Clamp(p.x, Screen.width * .15f, Screen.width * .85f),
                Mathf.Clamp(p.y, Screen.height * .2f, Screen.height * .8f));
        }
    }
}

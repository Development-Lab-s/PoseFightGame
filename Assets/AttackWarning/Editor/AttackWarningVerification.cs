using System;
using System.IO;
using System.Reflection;
using _00_WorkFolder.PAP._01.Scripts;
using MoreMountains.Feedbacks;
using UnityEditor;
using UnityEngine;

namespace PoseFightGame.Feedbacks.Editor
{
    /// <summary>Exercises the real BattleScene trigger, feedback, health target, and cancellation in Play Mode.</summary>
    [InitializeOnLoad]
    public static class AttackWarningVerification
    {
        private const string RunningKey = "PoseFight.AttackWarning.Verify";
        private static string OutputDirectory => Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/AttackWarning"));
        private static AttackWarning warning;
        private static TestDamageLogic trigger;
        private static HealthSystem health;
        private static MMF_Player punch;
        private static CanvasGroup visual;
        private static int initialHealth, initialPunches, completions, stage, damagePerAttack;
        private static double stageTime, started;
        private static float pausedTimer;
        private static Transform timer;

        static AttackWarningVerification() => EditorApplication.update += Update;

        [MenuItem("Pose Fight/Attack Warning/Install And Verify")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before verification.");
            started = 0;
            completions = 0;
            AttackWarningBuilder.BuildAndInstall();
            Directory.CreateDirectory(OutputDirectory);
            SessionState.SetBool(RunningKey, true);
            EditorApplication.isPlaying = true;
        }

        private static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        private static void Next(int value)
        {
            stage = value;
            stageTime = EditorApplication.timeSinceStartup;
        }

        private static void Update()
        {
            if (!SessionState.GetBool(RunningKey, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling)
                return;
            try
            {
                double now = EditorApplication.timeSinceStartup;
                if (started == 0) { started = now; Next(0); }
                if (now - started > 25) throw new TimeoutException("Play Mode verification timed out at stage " + stage);
                double elapsed = now - stageTime;
                switch (stage)
                {
                    case 0:
                        if (elapsed < 0.6) return;
                        warning = UnityEngine.Object.FindFirstObjectByType<AttackWarning>();
                        trigger = UnityEngine.Object.FindFirstObjectByType<TestDamageLogic>();
                        Require(warning != null && trigger != null, "Missing warning or attack trigger.");
                        health = Field<HealthSystem>(trigger, "healthCompo");
                        punch = Field<MMF_Player>(trigger, "feedbackPlayer");
                        visual = Field<CanvasGroup>(warning, "visual");
                        timer = warning.transform.Find("Visual/Danger icon");
                        initialHealth = Field<int>(health, "_health");
                        initialPunches = punch.PlayCount;
                        warning.OnAttackReady.AddListener(() => completions++);
                        Require(visual.alpha == 0, "Warning must start hidden.");
                        trigger.TestDamageCharacter();
                        trigger.TestDamageCharacter();
                        Require(warning.IsWarning, "Warning did not start.");
                        Require(Field<int>(health, "_health") == initialHealth && punch.PlayCount == initialPunches,
                            "Attack fired before warning completion.");
                        Next(1);
                        break;
                    case 1:
                        if (elapsed < 0.23) return;
                        Require(visual.alpha > 0.8f, "Warning is not visible during telegraph.");
                        ScreenCapture.CaptureScreenshot(OutputDirectory + "/attack-warning-preview.png");
                        Time.timeScale = 0;
                        pausedTimer = timer.localScale.x;
                        Next(2);
                        break;
                    case 2:
                        // timeScale takes effect on the next player frame; sample once it has settled.
                        if (elapsed < 0.08) { pausedTimer = timer.localScale.x; return; }
                        if (elapsed < 0.35) return;
                        Require(warning.IsWarning && completions == 0 && Field<int>(health, "_health") == initialHealth,
                            "Attack advanced while paused.");
                        Require(Mathf.Abs(timer.localScale.x - pausedTimer) < 0.01f, "Icon animation advanced while paused.");
                        Time.timeScale = 1;
                        Next(3);
                        break;
                    case 3:
                        if (warning.IsWarning) return;
                        damagePerAttack = initialHealth - Field<int>(health, "_health");
                        Require(damagePerAttack != 0 && completions == 1 && punch.PlayCount == initialPunches + 1 &&
                            Field<int>(health, "_health") == initialHealth - damagePerAttack && visual.alpha == 0,
                            $"Attack completion: events={completions}, punch={punch.PlayCount - initialPunches}, " +
                            $"damage={damagePerAttack}, alpha={visual.alpha}, triggerActive={trigger.isActiveAndEnabled}, " +
                            $"sameWarning={Field<AttackWarning>(trigger, "attackWarning") == warning}.");
                        trigger.TestDamageCharacter();
                        Next(4);
                        break;
                    case 4:
                        if (elapsed < 0.2) return;
                        warning.CancelWarning();
                        Require(!warning.IsWarning && visual.alpha == 0, "Cancel must hide warning immediately.");
                        Next(5);
                        break;
                    case 5:
                        if (elapsed < 1.2) return;
                        Require(completions == 1 && Field<int>(health, "_health") == initialHealth - damagePerAttack,
                            "Cancelled warning still attacked.");
                        trigger.TestDamageCharacter();
                        trigger.enabled = false;
                        Require(!warning.IsWarning, "Disabling attacker must cancel warning.");
                        Next(6);
                        break;
                    case 6:
                        if (elapsed < 1.2) return;
                        Require(completions == 1, "Disabled attacker still attacked.");
                        trigger.enabled = true;
                        trigger.TestDamageCharacter();
                        warning.gameObject.SetActive(false);
                        Require(!warning.IsWarning, "Disabling warning must cancel it.");
                        Next(7);
                        break;
                    case 7:
                        if (elapsed < 1.2) return;
                        Require(completions == 1, "Disabled warning still attacked.");
                        warning.gameObject.SetActive(true);
                        trigger.TestDamageCharacter();
                        Next(8);
                        break;
                    case 8:
                        if (warning.IsWarning) return;
                        Require(completions == 2 && punch.PlayCount == initialPunches + 2 &&
                            Field<int>(health, "_health") == initialHealth - 2 * damagePerAttack,
                            "Replay after cancellation did not produce one attack.");
                        var serialized = new SerializedObject(warning);
                        serialized.FindProperty("warningDuration").floatValue = 0.35f;
                        serialized.ApplyModifiedPropertiesWithoutUndo();
                        trigger.TestDamageCharacter();
                        Next(9);
                        break;
                    case 9:
                        if (warning.IsWarning) return;
                        Require(elapsed >= 0.3 && elapsed < 1.0 && completions == 3 &&
                            Field<int>(health, "_health") == initialHealth - 3 * damagePerAttack,
                            $"Changed warning duration out of sync: elapsed={elapsed:F3}, completions={completions}, " +
                            $"HP={Field<int>(health, "_health")}, expected={initialHealth - 3 * damagePerAttack}.");
                        Finish(true, "PASS: visible warning before damage; repeated input produces one attack; " +
                            "pause freezes icon animation and attack; explicit cancel, attacker disable and UI disable prevent attack; " +
                            "replay succeeds; changed duration remains synchronized; three completed warnings caused exactly three attacks.");
                        break;
                }
            }
            catch (Exception exception) { Finish(false, exception.ToString()); }
        }

        private static void Finish(bool success, string details)
        {
            SessionState.SetBool(RunningKey, false);
            Time.timeScale = 1;
            Directory.CreateDirectory(OutputDirectory);
            File.WriteAllText(OutputDirectory + "/attack-warning-verification.txt", details);
            if (success) Debug.Log("ATTACK_WARNING_VERIFY_OK: " + details);
            else Debug.LogError("ATTACK_WARNING_VERIFY_FAILED: " + details);
            EditorApplication.isPlaying = false;
        }
    }
}

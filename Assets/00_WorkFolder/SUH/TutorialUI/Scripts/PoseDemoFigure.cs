using _00_WorkFolder.PAP._01.Scripts.BattleScene.Patterns;
using Mori.PoseDetection;
using UnityEngine;
using UnityEngine.UI;

namespace _00_WorkFolder.SUH.TutorialUI.Scripts
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PoseDemoFigure : MaskableGraphic
    {
        public const float Beat = .5f;

        private const float Period = 1.9f;
        private const float WindupStart = .28f;
        private const float StrikeStart = .42f;
        private const float ReturnStart = .74f;
        private const float ReturnEnd = .9f;

        private const float DesignHeight = 1.08f;
        private const float DesignWidth = .9f;
        private const float LimbWidth = .075f;
        private const float TorsoWidth = .17f;
        private const float HeadRadius = .105f;
        private const float GloveRadius = .072f;
        private const float RimWidth = .018f;

        private const int Head = 0, Neck = 1, Hip = 2, ShoulderL = 3, ShoulderR = 4, ElbowL = 5, ElbowR = 6;
        private const int GloveL = 7, GloveR = 8, KneeL = 9, KneeR = 10, FootL = 11, FootR = 12, JointCount = 13;

        private const PoseAction RightMoves = PoseAction.RightPunch | PoseAction.RightHook |
                                              PoseAction.RightUppercut | PoseAction.RightSlip;

        private static readonly Color Accent = new(.93f, .12f, .2f);

        private static readonly Vector3[] Guard =
        {
            new(0f, .86f, 1f), new(0f, .76f), new(0f, .45f),
            new(-.14f, .73f), new(.14f, .73f), new(-.22f, .56f), new(.22f, .56f),
            new(-.1f, .72f, 1f), new(.1f, .72f, 1f),
            new(-.13f, .24f), new(.13f, .24f), new(-.2f, .03f), new(.2f, .03f)
        };

        private readonly Vector3[] _joints = new Vector3[JointCount];
        private PoseAction _move;
        private float _phase;

        public static float Phase(float since) => since % Period / Period;

        public void SetPose(PoseAction move, float phase)
        {
            _move = move;
            _phase = phase;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float scale = Mathf.Min(rect.height / DesignHeight, rect.width / DesignWidth);
            Vector2 origin = new(rect.center.x, rect.center.y - DesignHeight * .5f * scale);
            Blend();

            CueMesh.Line(mesh, origin + new Vector2(-.36f, .02f) * scale, origin + new Vector2(.36f, .02f) * scale,
                .012f * scale, color);

            bool right = (_move & RightMoves) != 0;
            bool punching = (_move & (PoseAction.Duck | PoseAction.LeftSlip | PoseAction.RightSlip)) == 0;
            int active = right ? GloveR : GloveL;

            if (punching && _phase >= StrikeStart && _phase < ReturnStart) Trail(mesh, origin, scale, active);

            Limb(mesh, origin, scale, Hip, KneeL, FootL);
            Limb(mesh, origin, scale, Hip, KneeR, FootR);
            Segment(mesh, At(origin, scale, Hip), At(origin, scale, Neck), TorsoWidth * scale, color);
            Segment(mesh, At(origin, scale, ShoulderL), At(origin, scale, ShoulderR), LimbWidth * scale, color);
            CueMesh.Disc(mesh, At(origin, scale, Head), HeadRadius * scale * _joints[Head].z, color);
            Limb(mesh, origin, scale, ShoulderL, ElbowL, GloveL);
            Limb(mesh, origin, scale, ShoulderR, ElbowR, GloveR);
            Glove(mesh, origin, scale, right ? GloveL : GloveR, false);
            Glove(mesh, origin, scale, active, punching);
        }

        private Vector2 At(Vector2 origin, float scale, int joint) => origin + (Vector2)_joints[joint] * scale;

        private void Blend()
        {
            Vector3[] windup = Build(false);
            Vector3[] strike = Build(true);
            for (int i = 0; i < JointCount; i++)
            {
                if (_phase < WindupStart || _phase >= ReturnEnd) _joints[i] = Guard[i];
                else if (_phase < StrikeStart)
                    _joints[i] = Vector3.Lerp(Guard[i], windup[i], Ease(WindupStart, StrikeStart));
                else if (_phase < ReturnStart)
                    _joints[i] = Vector3.Lerp(windup[i], strike[i], Ease(StrikeStart, Beat));
                else _joints[i] = Vector3.Lerp(strike[i], Guard[i], Ease(ReturnStart, ReturnEnd));
            }
        }

        private float Ease(float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, _phase));

        private Vector3[] Build(bool strike)
        {
            Vector3[] pose = (Vector3[])Guard.Clone();
            switch (_move)
            {
                case PoseAction.LeftPunch:
                case PoseAction.RightPunch:
                    pose[ElbowL] = strike ? new Vector3(-.15f, .68f) : new Vector3(-.25f, .57f);
                    pose[GloveL] = strike ? new Vector3(-.07f, .69f, 2.1f) : new Vector3(-.15f, .7f, .9f);
                    break;
                case PoseAction.LeftHook:
                case PoseAction.RightHook:
                    pose[ElbowL] = strike ? new Vector3(-.12f, .74f) : new Vector3(-.34f, .7f);
                    pose[GloveL] = strike ? new Vector3(.13f, .77f, 1.35f) : new Vector3(-.37f, .84f, 1f);
                    break;
                case PoseAction.LeftUppercut:
                case PoseAction.RightUppercut:
                    pose[ElbowL] = strike ? new Vector3(-.16f, .7f) : new Vector3(-.26f, .46f);
                    pose[GloveL] = strike ? new Vector3(-.05f, .99f, 1.4f) : new Vector3(-.16f, .4f, 1f);
                    if (!strike) Shift(pose, -.05f, -.05f, Head, Neck, ShoulderL, ShoulderR);
                    break;
                case PoseAction.Duck:
                    if (!strike) break;
                    Shift(pose, 0f, -.24f, Head, Neck, ShoulderL, ShoulderR, ElbowL, ElbowR, GloveL, GloveR);
                    Shift(pose, 0f, -.17f, Hip);
                    pose[KneeL] = new Vector3(-.24f, .2f);
                    pose[KneeR] = new Vector3(.24f, .2f);
                    break;
                case PoseAction.LeftSlip:
                case PoseAction.RightSlip:
                    if (!strike) break;
                    Shift(pose, -.25f, -.08f, Head);
                    Shift(pose, -.2f, -.06f, Neck, ShoulderL, ShoulderR, ElbowL, ElbowR, GloveL, GloveR);
                    Shift(pose, -.04f, -.03f, Hip);
                    pose[KneeL] = new Vector3(-.19f, .23f);
                    break;
            }

            return (_move & RightMoves) != 0 ? Mirror(pose) : pose;
        }

        private static void Shift(Vector3[] pose, float x, float y, params int[] joints)
        {
            foreach (int joint in joints) pose[joint] += new Vector3(x, y);
        }

        private static Vector3[] Mirror(Vector3[] pose)
        {
            Vector3[] flipped = new Vector3[JointCount];
            for (int i = 0; i < JointCount; i++) flipped[i] = new Vector3(-pose[i].x, pose[i].y, pose[i].z);
            for (int left = ShoulderL; left < JointCount; left += 2)
                (flipped[left], flipped[left + 1]) = (flipped[left + 1], flipped[left]);
            return flipped;
        }

        private void Limb(VertexHelper mesh, Vector2 origin, float scale, int root, int middle, int end)
        {
            Segment(mesh, At(origin, scale, root), At(origin, scale, middle), LimbWidth * scale, color);
            Segment(mesh, At(origin, scale, middle), At(origin, scale, end), LimbWidth * scale, color);
        }

        private static void Segment(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color tint)
        {
            CueMesh.Line(mesh, from, to, width, tint);
            CueMesh.Disc(mesh, from, width * .5f, tint);
            CueMesh.Disc(mesh, to, width * .5f, tint);
        }

        private void Glove(VertexHelper mesh, Vector2 origin, float scale, int joint, bool active)
        {
            float radius = GloveRadius * scale * _joints[joint].z;
            CueMesh.Disc(mesh, At(origin, scale, joint), radius + RimWidth * scale, color);
            CueMesh.Disc(mesh, At(origin, scale, joint), radius, active ? Accent : Color.white);
        }

        private void Trail(VertexHelper mesh, Vector2 origin, float scale, int joint)
        {
            Vector2 from = origin + (Vector2)Build(false)[joint] * scale;
            Color faded = Accent;
            faded.a = .35f * (1f - Ease(Beat, ReturnStart));
            CueMesh.Line(mesh, from, At(origin, scale, joint), GloveRadius * 2f * scale, faded);
        }
    }
}

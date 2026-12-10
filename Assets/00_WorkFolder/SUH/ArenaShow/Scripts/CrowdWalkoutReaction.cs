using System;
using System.Collections.Generic;
using _00_WorkFolder.SUH.ArenaShow.Scripts.Data;
using _00_WorkFolder.SUH.Audience.Scripts;
using UnityEngine;
using Random = UnityEngine.Random;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts
{
    public sealed class CrowdWalkoutReaction : MonoBehaviour
    {
        private const float FloorProbeUp = .65f;
        private const float FloorProbeDepth = 1.6f;
        private const float FloorDropMax = .8f;
        private const float FloorRiseMax = .3f;
        private const float MinAimDistanceSq = .25f;
        private const float NearDelayWeight = .4f;
        private const float RandomDelayWeight = .6f;

        [SerializeField] private WalkoutReactionSO data;
        [SerializeField] private ArenaShowDirector director;
        [SerializeField] private Transform seatsRoot;
        [SerializeField] private string[] excludeGroups = { "Ringside" };

        private readonly List<Member> _members = new();
        private int _lastShot = -1;
        private bool _wasPlaying;
        private bool _settled;

        private sealed class Member
        {
            public AudienceMember body;
            public Vector3 seat;
            public Vector3 standSpot;
            public Quaternion baseRotation;
            public Vector3 baseForward;
            public float yaw;
            public float lookYaw;
            public float move;
            public float moveTarget;
            public float pendingAt = -1f;
            public float stoodAt;
            public bool standing;
            public bool pendingStand;
            public bool pendingBoss;
        }

        private void Start()
        {
            foreach (Transform group in seatsRoot)
            {
                if (Array.IndexOf(excludeGroups, group.name) >= 0) continue;
                foreach (AudienceMember body in group.GetComponentsInChildren<AudienceMember>(true))
                    _members.Add(CreateMember(body));
            }
        }

        private void Update()
        {
            bool playing = director.IsPlaying;
            if (!playing && !_wasPlaying && _settled) return;

            _settled = !UpdateSteps(Time.deltaTime);
            if (!playing || director.CurrentShot < _lastShot) Rewind(playing);
            if (!playing) return;

            _wasPlaying = true;
            _lastShot = director.CurrentShot;
            bool hasSubject = TryGetSubject(out Vector3 subject, out bool boss);
            float now = Time.time;
            foreach (Member member in _members)
                React(member, hasSubject, subject, boss, now);
        }

        private Member CreateMember(AudienceMember body)
        {
            Transform seat = body.transform;
            Vector3 standSpot = seat.position + seat.forward * data.standForwardOffset;
            if (data.snapToFloor) standSpot.y += FloorOffset(standSpot, seat.position.y);
            return new Member
            {
                body = body,
                seat = seat.position,
                standSpot = standSpot,
                baseRotation = seat.rotation,
                baseForward = Vector3.ProjectOnPlane(seat.forward, Vector3.up).normalized
            };
        }

        private void Rewind(bool playing)
        {
            if (_wasPlaying) SitEveryone();
            _wasPlaying = false;
            _lastShot = playing ? director.CurrentShot : -1;
        }

        private bool TryGetSubject(out Vector3 subject, out bool boss)
        {
            ShowShot shot = director.ActiveShot;
            boss = shot.followSpotTarget != null;
            subject = boss ? shot.followSpotTarget.position : director.CameraPosition;
            return boss || shot.followSpot || shot.walkBob > 0f;
        }

        private void React(Member member, bool hasSubject, Vector3 subject, bool boss, float now)
        {
            if (!member.body.isActiveAndEnabled) return;
            if (hasSubject) Track(member, subject, boss, now);
            if (member.pendingAt < 0f || now < member.pendingAt) return;

            member.pendingAt = -1f;
            if (member.pendingStand) Stand(member, member.pendingBoss);
            else Sit(member);
        }

        private void Track(Member member, Vector3 subject, bool boss, float now)
        {
            float dx = member.seat.x - subject.x;
            float dz = member.seat.z - subject.z;
            float distanceSq = dx * dx + dz * dz;
            float standSq = data.radius * data.radius;
            float sitSq = standSq * data.sitRadiusScale * data.sitRadiusScale;
            bool rising = member.pendingAt >= 0f && member.pendingStand;
            bool lowering = member.pendingAt >= 0f && !member.pendingStand;
            if (member.standing || rising) AimAt(member, subject);

            if (!member.standing && !rising && distanceSq < standSq)
            {
                float nearness = Mathf.Sqrt(distanceSq) / data.radius;
                Schedule(member, now + data.standDelayMax * (NearDelayWeight * nearness + RandomDelayWeight * Random.value), true);
                member.pendingBoss = boss;
                return;
            }

            if (member.standing && !lowering && distanceSq > sitSq && now - member.stoodAt > data.minStandTime)
            {
                Schedule(member, now + data.sitDelayMax * Random.value, false);
                return;
            }

            if (rising && !member.standing && distanceSq > sitSq) member.pendingAt = -1f;
        }

        private void AimAt(Member member, Vector3 subject)
        {
            Vector3 toSubject = Vector3.ProjectOnPlane(subject - member.standSpot, Vector3.up);
            if (toSubject.sqrMagnitude < MinAimDistanceSq) return;
            float angle = Vector3.SignedAngle(member.baseForward, toSubject, Vector3.up);
            member.lookYaw = Mathf.Clamp(angle, -data.maxTurnAngle, data.maxTurnAngle);
        }

        private bool UpdateSteps(float dt)
        {
            float moveStep = dt / Mathf.Max(.05f, data.fadeTime * data.stepTimeScale);
            float turnStep = data.turnSpeed * dt;
            bool moved = false;
            foreach (Member member in _members)
                moved |= Step(member, moveStep, turnStep);
            return moved;
        }

        private bool Step(Member member, float moveStep, float turnStep)
        {
            float yawTarget = data.faceSubject && member.moveTarget > .5f ? member.lookYaw : 0f;
            bool moving = !Mathf.Approximately(member.move, member.moveTarget);
            bool turning = !Mathf.Approximately(member.yaw, yawTarget);
            Transform body = member.body.transform;
            if (moving)
            {
                member.move = Mathf.MoveTowards(member.move, member.moveTarget, moveStep);
                body.position = Vector3.LerpUnclamped(member.seat, member.standSpot, Smooth(member.move));
            }

            if (turning)
            {
                member.yaw = Mathf.MoveTowardsAngle(member.yaw, yawTarget, turnStep);
                body.rotation = Quaternion.AngleAxis(member.yaw, Vector3.up) * member.baseRotation;
            }

            return moving || turning;
        }

        private void Stand(Member member, bool boss)
        {
            AudienceMember.Anim reaction = boss ? data.bossReaction : data.playerReaction;
            if (boss && Random.value < data.bossBooChance) reaction = AudienceMember.Anim.Boo;
            member.body.CrossFadeTo(reaction, data.fadeTime, Random.value);
            member.standing = true;
            member.stoodAt = Time.time;
            member.moveTarget = 1f;
            _settled = false;
        }

        private void Sit(Member member)
        {
            member.body.CrossFadeTo(AudienceMember.ToSitting(member.body.StartAnim), data.fadeTime, Random.value);
            member.standing = false;
            member.moveTarget = 0f;
            _settled = false;
        }

        private void SitEveryone()
        {
            foreach (Member member in _members)
            {
                member.pendingAt = -1f;
                if (member.standing) Sit(member);
            }
        }

        private static void Schedule(Member member, float at, bool stand)
        {
            member.pendingAt = at;
            member.pendingStand = stand;
        }

        private static float FloorOffset(Vector3 spot, float seatHeight)
        {
            if (!Physics.Raycast(spot + Vector3.up * FloorProbeUp, Vector3.down, out RaycastHit hit, FloorProbeDepth)) return 0f;
            float offset = hit.point.y - seatHeight;
            return offset > -FloorDropMax && offset < FloorRiseMax ? offset : 0f;
        }

        private static float Smooth(float rate) => rate * rate * (3f - 2f * rate);
    }
}

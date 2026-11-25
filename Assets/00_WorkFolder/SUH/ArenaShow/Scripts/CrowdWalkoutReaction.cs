using System.Collections.Generic;
using UnityEngine;

namespace PoseFight.ArenaShow
{
    /// <summary>
    /// 입장 컷신 동안에만, 지나가는 선수/보스 근처의 3D 관중이 자리에서 일어나 그 대상(선수 또는 보스)을 바라보며 응원한다 (서 있는 애니메이션 + 몸 돌리기, 앉으면 원래 방향).
    /// - 대상: 샷의 followSpotTarget(보스)이 있으면 그 캐릭터, 없고 1인칭 걷기 샷(followSpot / walkBob)이면 카메라 발밑(선수).
    /// - 대상이 반경 안에 들어오면 조금씩 시차를 두고 일어나고, 지나가면(반경 x sitRadiusScale 밖 + 최소 시간) 다시 앉는다.
    /// - 컷신이 끝나거나 스킵되면 모두 원래 앉은 상태(StartAnim)로 돌아간다. 게임플레이 중에는 아무것도 하지 않는다.
    /// </summary>
    public class CrowdWalkoutReaction : MonoBehaviour
    {
        public ArenaShowDirector director;
        [Tooltip("3D 관중 루트 (AudiencePlacement/RealSeats). 비우면 이름으로 찾음")]
        public Transform seatsRoot;
        [Tooltip("일어나지 않는 그룹 (배심원석 등)")]
        public string[] excludeGroups = { "Ringside" };

        [Header("반응")]
        [Tooltip("선수가 지나갈 때")]
        public AudienceMember.Anim playerReaction = AudienceMember.Anim.Cheer;
        [Tooltip("보스가 지나갈 때")]
        public AudienceMember.Anim bossReaction = AudienceMember.Anim.Cheer;
        [Tooltip("보스 때 일부는 야유 (0 = 전원 응원)")]
        [Range(0f, 1f)] public float bossBooChance = 0f;

        [Header("범위 / 타이밍")]
        [Tooltip("대상과의 수평 거리(m) 안이면 일어남")]
        [Min(0.5f)] public float radius = 9f;
        [Tooltip("이 배율만큼 멀어지면 다시 앉음 (깜빡임 방지)")]
        [Min(1f)] public float sitRadiusScale = 1.35f;
        [Tooltip("일어날 때 사람마다 랜덤 지연(초) 최대값 - 가까운 사람이 먼저")]
        [Min(0f)] public float standDelayMax = 0.6f;
        [Tooltip("일어난 뒤 최소 유지 시간(초)")]
        [Min(0f)] public float minStandTime = 2.5f;
        [Tooltip("앉을 때 사람마다 랜덤 지연(초) 최대값")]
        [Min(0f)] public float sitDelayMax = 1.2f;
        [Tooltip("일어나기/앉기 블렌드 시간(초)")]
        [Min(0.05f)] public float fadeTime = 0.45f;

        [Header("일어설 때 자리")]
        [Tooltip("서 있는 애니메이션은 의자 위에서 재생되므로, 일어설 때 이만큼(m) 앞으로 나와 의자 앞 바닥에 선다 (측정: 최대 0.64 필요)")]
        public float standForwardOffset = 0.68f;
        [Tooltip("앞으로 나온 자리의 바닥 높이에 발을 맞춤 (스탠드 -0.14m, 입장 통로 -0.4m 정도 낮음)")]
        public bool snapToFloor = true;
        [Tooltip("앞으로 나오기/돌아가기 시간 = 블렌드 시간 x 이 값")]
        [Min(0.5f)] public float stepTimeScale = 1.3f;

        [Header("바라보기")]
        [Tooltip("일어선 관중이 지나가는 대상(선수 = 걷는 카메라, 보스 = 보스 캐릭터)을 향해 몸을 돌림. 앉을 때 원래 방향으로 돌아감")]
        public bool faceSubject = true;
        [Tooltip("원래 방향에서 최대 회전 각도(도). 바로 뒤에서 오면 이 각도까지만 비스듬히 돌아섬")]
        [Range(0f, 180f)] public float maxTurnAngle = 150f;
        [Tooltip("초당 회전 각도")]
        [Min(10f)] public float turnSpeed = 220f;

        class Member
        {
            public AudienceMember m;
            public Vector3 pos, standPos;
            public Quaternion baseRot;
            public Vector3 baseFwd;
            public float yaw, lookYaw; // 원래 방향 기준 회전(도)
            public float move, moveTarget; // 0 = 의자, 1 = 앞으로 나온 자리
            public bool standing;
            public float pendingAt = -1f;   // 예약된 전환 시각
            public bool pendingStand, pendingBoss;
            public float stoodAt;
        }

        readonly List<Member> _members = new List<Member>();
        bool _wasPlaying;
        int _lastShot = -1;

        void Reset() => director = GetComponentInParent<ArenaShowDirector>();

        void Start()
        {
            if (director == null) director = GetComponentInParent<ArenaShowDirector>();
            if (seatsRoot == null)
            {
                var go = GameObject.Find("AudiencePlacement/RealSeats");
                if (go != null) seatsRoot = go.transform;
            }
            if (seatsRoot == null) return;

            foreach (Transform group in seatsRoot)
            {
                if (System.Array.IndexOf(excludeGroups, group.name) >= 0) continue;
                foreach (var m in group.GetComponentsInChildren<AudienceMember>(true))
                {
                    Transform t = m.transform;
                    Vector3 stand = t.position + t.forward * standForwardOffset;
                    if (snapToFloor && Physics.Raycast(stand + Vector3.up * 0.65f, Vector3.down, out RaycastHit h, 1.6f))
                    {
                        float dy = h.point.y - t.position.y;
                        if (dy > -0.8f && dy < 0.3f) stand.y += dy;
                    }
                    Vector3 fwd = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
                    _members.Add(new Member { m = m, pos = t.position, standPos = stand, baseRot = t.rotation, baseFwd = fwd });
                }
            }
        }

        /// <summary>앞으로 나오기 / 의자로 돌아가기 + 대상 바라보기 (컷신이 끝난 뒤에도 마저 돌아가도록 항상 실행).</summary>
        void UpdateSteps(float dt)
        {
            float speed = 1f / Mathf.Max(0.05f, fadeTime * stepTimeScale);
            foreach (var e in _members)
            {
                if (e.m == null) continue;

                if (!Mathf.Approximately(e.move, e.moveTarget))
                {
                    e.move = Mathf.MoveTowards(e.move, e.moveTarget, speed * dt);
                    float k = e.move * e.move * (3f - 2f * e.move);
                    e.m.transform.position = Vector3.LerpUnclamped(e.pos, e.standPos, k);
                }

                // 서 있는 동안만 대상 쪽으로, 앉으면 원래 방향으로
                float yawTarget = faceSubject && e.moveTarget > 0.5f ? e.lookYaw : 0f;
                if (!Mathf.Approximately(e.yaw, yawTarget))
                {
                    e.yaw = Mathf.MoveTowardsAngle(e.yaw, yawTarget, turnSpeed * dt);
                    e.m.transform.rotation = Quaternion.AngleAxis(e.yaw, Vector3.up) * e.baseRot;
                }
            }
        }

        /// <summary>원래 방향 기준으로 대상까지의 수평 각도 (maxTurnAngle 로 제한). 대상이 너무 가까우면 유지.</summary>
        void AimAt(Member e, Vector3 subject)
        {
            Vector3 to = subject - e.standPos;
            to.y = 0f;
            if (to.sqrMagnitude < 0.25f) return;
            float a = Vector3.SignedAngle(e.baseFwd, to, Vector3.up);
            e.lookYaw = Mathf.Clamp(a, -maxTurnAngle, maxTurnAngle);
        }

        void Update()
        {
            UpdateSteps(Time.deltaTime);

            bool playing = director != null && director.IsPlaying;
            // 연출이 다시 처음부터 재생되면(샷 번호가 줄어듦) 일단 모두 앉힘
            if (!playing || director.CurrentShot < _lastShot)
            {
                if (_wasPlaying) SitEveryone();
                _wasPlaying = false;
                _lastShot = playing ? director.CurrentShot : -1;
                if (!playing) return;
            }
            _wasPlaying = true;
            _lastShot = director.CurrentShot;

            bool isBoss;
            bool hasSubject = TryGetSubject(out Vector3 subject, out isBoss);
            float now = Time.time;
            float r2 = radius * radius;
            float sitR2 = r2 * sitRadiusScale * sitRadiusScale;

            foreach (var e in _members)
            {
                if (e.m == null || !e.m.isActiveAndEnabled) continue;

                // 걷는 대상이 없는 샷(관중 리액션, 게이트 등)에서는 지금 상태를 유지
                float d2 = 0f;
                if (hasSubject)
                {
                    float dx = e.pos.x - subject.x, dz = e.pos.z - subject.z;
                    d2 = dx * dx + dz * dz;
                }

                if (hasSubject && (e.standing || (e.pendingAt >= 0f && e.pendingStand))) AimAt(e, subject);

                if (!hasSubject) { }
                else if (!e.standing && !(e.pendingAt >= 0f && e.pendingStand) && d2 < r2)
                {
                    // 가까울수록 빨리, 약간의 랜덤 시차
                    float k = Mathf.Sqrt(d2) / radius;
                    e.pendingAt = now + standDelayMax * (0.4f * k + 0.6f * Random.value);
                    e.pendingStand = true;
                    e.pendingBoss = isBoss;
                }
                else if (e.standing && !(e.pendingAt >= 0f && !e.pendingStand) && d2 > sitR2 && now - e.stoodAt > minStandTime)
                {
                    e.pendingAt = now + sitDelayMax * Random.value;
                    e.pendingStand = false;
                }
                else if (e.pendingAt >= 0f && e.pendingStand && !e.standing && d2 > sitR2)
                {
                    e.pendingAt = -1f; // 일어나기 전에 지나가 버림
                }

                if (e.pendingAt >= 0f && now >= e.pendingAt)
                {
                    e.pendingAt = -1f;
                    if (e.pendingStand) Stand(e, e.pendingBoss);
                    else Sit(e);
                }
            }
        }

        bool TryGetSubject(out Vector3 pos, out bool isBoss)
        {
            pos = default;
            isBoss = false;
            int i = director.CurrentShot;
            if (i < 0 || i >= director.shots.Count) return false;
            ShowShot shot = director.shots[i];

            if (shot.followSpotTarget != null)
            {
                pos = shot.followSpotTarget.position;
                isBoss = true;
                return true;
            }
            if ((shot.followSpot || shot.walkBob > 0f) && director.targetCamera != null)
            {
                pos = director.targetCamera.transform.position; // 수평 거리만 쓰므로 높이는 무관
                return true;
            }
            return false;
        }

        void Stand(Member e, bool boss)
        {
            AudienceMember.Anim a = boss ? bossReaction : playerReaction;
            if (boss && bossBooChance > 0f && Random.value < bossBooChance) a = AudienceMember.Anim.Boo;
            e.m.CrossFadeTo(a, fadeTime, Random.value);
            e.standing = true;
            e.stoodAt = Time.time;
            e.moveTarget = 1f;
        }

        void Sit(Member e)
        {
            e.m.CrossFadeTo(AudienceMember.ToSitting(e.m.StartAnim), fadeTime, Random.value);
            e.standing = false;
            e.moveTarget = 0f;
        }

        void SitEveryone()
        {
            foreach (var e in _members)
            {
                e.pendingAt = -1f;
                if (e.m != null && e.standing) Sit(e);
            }
        }
    }
}

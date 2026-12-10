using UnityEngine;

namespace _00_WorkFolder.SUH.ArenaShow.Scripts
{
    public sealed class ShotCamera
    {
        private const float BobReference = .04f;
        private const float BobBlend = .1f;
        private const float PaceProbe = .02f;

        private readonly ShotPath _path = new();
        private readonly Camera _camera;
        private readonly Transform _view;
        private Pose _from;
        private float _fromFov;
        private float _seed;
        private float _lastTime;
        private float _stepPhase;
        private float _bob;

        public ShotCamera(Camera camera)
        {
            _camera = camera;
            _view = camera.transform;
        }

        public Vector3 Anchor { get; private set; }
        public Quaternion Rotation => _view.rotation;

        public void Reseed() => _seed = Random.value * 100f;

        public void Begin(ShowShot shot)
        {
            _path.Build(shot.path);
            _from = new Pose(_view.position, _view.rotation);
            _fromFov = _camera.fieldOfView;
            _lastTime = 0f;
        }

        public void Apply(ShowShot shot, float time)
        {
            float dt = Mathf.Max(0f, time - _lastTime);
            _lastTime = time;
            float progress = Mathf.Clamp01(shot.ease.Evaluate(Mathf.Clamp01(time / shot.duration)));
            _path.Evaluate(progress, out Vector3 position, out Quaternion rotation);
            if (shot.lookAt != null) rotation = LookAt(shot.lookAt.position, position, rotation);

            Anchor = position;
            float fov = Mathf.Lerp(shot.fov.x, shot.fov.y, progress);
            if (shot.walkBob > 0f) WalkBob(shot, Pace(shot, time), dt, ref position, ref rotation);
            else _bob = 0f;
            if (shot.handheld > 0f) rotation *= Handheld(shot.handheld);
            if (shot.transition == ShotTransition.Blend && time < shot.transitionTime)
            {
                float blend = Smooth(time / shot.transitionTime);
                position = Vector3.Lerp(_from.position, position, blend);
                rotation = Quaternion.Slerp(_from.rotation, rotation, blend);
                fov = Mathf.Lerp(_fromFov, fov, blend);
            }

            _view.SetPositionAndRotation(position, rotation);
            _camera.fieldOfView = fov;
        }

        private Quaternion Handheld(float amount)
        {
            float now = Time.time;
            float pitch = Noise(_seed, now * .55f) + .3f * Noise(_seed + 3.1f, now * 2.2f);
            float yaw = Noise(_seed + 7.7f, now * .5f) + .3f * Noise(_seed + 9.3f, now * 1.9f);
            float roll = Noise(_seed + 12.4f, now * .4f);
            return Quaternion.Euler(pitch * amount, yaw * amount, roll * amount * .5f);
        }

        private void WalkBob(ShowShot shot, float pace, float dt, ref Vector3 position, ref Quaternion rotation)
        {
            _bob = Mathf.MoveTowards(_bob, shot.walkBob * pace, dt * BobBlend);
            _stepPhase += dt * shot.stepsPerSecond * Mathf.PI * Mathf.Lerp(.4f, 1f, pace);
            float tilt = _bob / BobReference;
            position += Vector3.up * (_bob * .5f * Mathf.Cos(2f * _stepPhase))
                        + rotation * Vector3.right * (_bob * .6f * Mathf.Sin(_stepPhase));
            rotation *= Quaternion.Euler(.35f * tilt * Mathf.Cos(2f * _stepPhase), 0f, .5f * tilt * Mathf.Sin(_stepPhase));
        }

        private static float Pace(ShowShot shot, float time)
        {
            float rate = Mathf.Clamp01(time / shot.duration);
            float from = Mathf.Max(0f, rate - PaceProbe);
            float to = Mathf.Min(1f, rate + PaceProbe);
            return Mathf.Clamp01((shot.ease.Evaluate(to) - shot.ease.Evaluate(from)) / (to - from));
        }

        private static Quaternion LookAt(Vector3 target, Vector3 position, Quaternion fallback)
        {
            Vector3 direction = target - position;
            return direction.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(direction, Vector3.up) : fallback;
        }

        private static float Noise(float seed, float time) => (Mathf.PerlinNoise(seed, time) - .5f) * 2f;

        private static float Smooth(float rate) => rate * rate * (3f - 2f * rate);
    }
}

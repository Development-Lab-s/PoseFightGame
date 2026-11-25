using System;
using System.Collections.Generic;
using UnityEngine;

namespace PoseFight.ArenaFX
{
    /// <summary>
    /// 경기장 육각 벽(간판 바로 위 턱)에 달린 스포트라이트들이 링을 내려 비추는 연출.
    /// 각 조명 = Spot Light + 빔(ArenaLightBeam) + 렌즈 플레어(별 모양) + 가로 스트릭 플레어.
    /// - 인스펙터 우클릭(⋮) 메뉴 "Rebuild Fixtures"로 다시 만든다 (개수/높이/색 바꾼 뒤 실행).
    /// - 플레어는 "PoseFight/Light Flare" 셰이더라 카메라가 조명 정면에 있을수록 밝게 보인다.
    /// </summary>
    public class WallSpotRig : MonoBehaviour
    {
        [Serializable]
        public class Fixture
        {
            public Transform head;
            public Light light;
            public ArenaLightBeam beam;
        }

        [Header("벽 배치 (바꾼 뒤 ⋮ > Rebuild Fixtures)")]
        [Tooltip("링 중앙(월드 기준)")]
        public Vector3 arenaCenter = new Vector3(-0.3f, 0f, 0.5f);
        [Range(3, 12)] public int wallSides = 6;
        [Tooltip("첫 번째 벽면이 바라보는 방향(도). 0 = +X 벽")]
        public float wallStartAngle = 0f;
        [Tooltip("링 중앙에서 조명까지 수평 거리(벽면까지의 수직거리, m)")]
        public float wallDistance = 113f;
        [Tooltip("조명 높이(m). 간판 위 턱 바로 아래")]
        public float fixtureHeight = 76.5f;
        [Range(1, 12)] public int perWall = 4;
        [Tooltip("벽면 폭 중 조명이 퍼지는 비율 (0~1)")]
        [Range(0f, 1f)] public float spread = 0.75f;

        [Header("조준")]
        [Tooltip("링 바닥 높이(m)")]
        public float targetHeight = 2.3f;
        [Tooltip("조명마다 링 안에서 조준점을 흩뜨리는 반경(m)")]
        public float targetScatter = 6f;
        public int seed = 7;

        [Header("Spot Light")]
        public Color color = new Color(1f, 0.96f, 0.9f);
        public float lightIntensity = 5000f;
        [Range(1f, 60f)] public float spotAngle = 5.5f;
        public LightShadows shadows = LightShadows.None;

        [Header("빔")]
        public Material beamMaterial;
        public float beamIntensity = 1.5f;
        public float beamStartRadius = 0.5f;
        [Tooltip("빔이 링에 닿기 전 얼마나 일찍 끝날지 (1 = 바닥까지)")]
        [Range(0.3f, 1f)] public float beamLengthRatio = 0.97f;

        [Header("플레어 (빛 이미지)")]
        public Material starFlareMaterial;
        public Material streakFlareMaterial;
        public float starSize = 9f;
        public Vector2 streakSize = new Vector2(44f, 11f);

        public List<Fixture> fixtures = new List<Fixture>();

        [ContextMenu("Rebuild Fixtures")]
        public void RebuildFixtures()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform ch = transform.GetChild(i);
                if (!ch.name.StartsWith("Wall Spot")) continue;
                if (Application.isPlaying) Destroy(ch.gameObject);
                else DestroyImmediate(ch.gameObject);
            }
            fixtures.Clear();

            var rng = new System.Random(seed);
            float halfEdge = wallDistance * Mathf.Tan(Mathf.PI / wallSides);
            int n = 0;
            for (int w = 0; w < wallSides; w++)
            {
                float th = (wallStartAngle + w * 360f / wallSides) * Mathf.Deg2Rad;
                var normal = new Vector3(Mathf.Cos(th), 0f, Mathf.Sin(th));
                var along = new Vector3(-normal.z, 0f, normal.x);

                for (int k = 0; k < perWall; k++)
                {
                    float t = perWall == 1 ? 0f : Mathf.Lerp(-spread, spread, k / (float)(perWall - 1));
                    Vector3 pos = arenaCenter + normal * wallDistance + along * (t * halfEdge);
                    pos.y = fixtureHeight;

                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    float r = Mathf.Sqrt((float)rng.NextDouble()) * targetScatter;
                    Vector3 target = arenaCenter + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                    target.y = targetHeight;

                    n++;
                    fixtures.Add(BuildFixture($"Wall Spot {n}", pos, target));
                }
            }
        }

        Fixture BuildFixture(string name, Vector3 worldPos, Vector3 worldTarget)
        {
            var head = new GameObject(name);
            head.transform.SetParent(transform, false);
            head.transform.position = worldPos;
            head.transform.rotation = Quaternion.LookRotation(worldTarget - worldPos, Vector3.up);
            float dist = Vector3.Distance(worldPos, worldTarget);

            var light = head.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = lightIntensity;
            light.spotAngle = spotAngle;
            light.innerSpotAngle = spotAngle * 0.6f;
            light.range = dist * 1.25f;
            light.shadows = shadows;

            var beamGo = new GameObject("Beam");
            beamGo.transform.SetParent(head.transform, false);
            beamGo.AddComponent<MeshFilter>();
            var mr = beamGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = beamMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var beam = beamGo.AddComponent<ArenaLightBeam>();
            beam.length = dist * beamLengthRatio;
            beam.startRadius = beamStartRadius;
            beam.endRadius = Mathf.Tan(spotAngle * 0.5f * Mathf.Deg2Rad) * beam.length;
            beam.radialSegments = 24;
            beam.lengthSegments = 8;
            beam.color = color;
            beam.intensity = beamIntensity;
            beam.Rebuild();
            beam.enabled = false; // OnEnable 다시 호출 → 색/밝기 즉시 반영
            beam.enabled = true;

            MakeFlare(head.transform, "Flare Star", starFlareMaterial, new Vector2(starSize, starSize));
            MakeFlare(head.transform, "Flare Streak", streakFlareMaterial, streakSize);

            return new Fixture { head = head.transform, light = light, beam = beam };
        }

        /// <summary>조명 헤드에 카메라를 바라보는 플레어 쿼드를 붙인다 (+Z = 조명 방향). 다른 조명 리그에서도 사용.</summary>
        public static void MakeFlare(Transform parent, string name, Material mat, Vector2 size)
        {
            if (mat == null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity; // +Z = 조명 방향 (셰이더가 정면 밝기 계산에 사용)
            go.transform.localScale = new Vector3(size.x, size.y, Mathf.Max(size.x, size.y));
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
    }
}

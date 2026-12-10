using _00_WorkFolder.SUH.ArenaFX.Scripts.Data;
using UnityEngine;
using Random = System.Random;

namespace _00_WorkFolder.SUH.ArenaFX.Scripts
{
    public sealed class WallSpotRig : MonoBehaviour
    {
        private const string HeadPrefix = "Wall Spot";

        [SerializeField] private WallSpotRigSO data;
        [SerializeField] private Vector3 arenaCenter = new(-.3f, 0f, .5f);
        [SerializeField] private int wallSides = 6;
        [SerializeField] private float wallStartAngle;
        [SerializeField] private float wallDistance = 113f;
        [SerializeField] private float fixtureHeight = 76.5f;
        [SerializeField] private int perWall = 4;
        [SerializeField] private float spread = .75f;
        [SerializeField] private float targetHeight = 2.3f;

        [ContextMenu("Rebuild Fixtures")]
        private void RebuildFixtures()
        {
            FixtureFactory.DestroyChildren(transform, HeadPrefix);
            Random random = new(data.seed);
            float halfEdge = wallDistance * Mathf.Tan(Mathf.PI / wallSides);
            for (int wall = 0; wall < wallSides; wall++)
            {
                float angle = (wallStartAngle + wall * 360f / wallSides) * Mathf.Deg2Rad;
                Vector3 normal = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 along = new(-normal.z, 0f, normal.x);
                for (int slot = 0; slot < perWall; slot++)
                {
                    float offset = perWall == 1 ? 0f : Mathf.Lerp(-spread, spread, slot / (float)(perWall - 1));
                    Vector3 position = arenaCenter + normal * wallDistance + along * (offset * halfEdge);
                    position.y = fixtureHeight;
                    BuildFixture($"{HeadPrefix} {wall * perWall + slot + 1}", position, Target(random));
                }
            }
        }

        private Vector3 Target(Random random)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float radius = Mathf.Sqrt((float)random.NextDouble()) * data.targetScatter;
            return new Vector3(arenaCenter.x + Mathf.Cos(angle) * radius, targetHeight, arenaCenter.z + Mathf.Sin(angle) * radius);
        }

        private void BuildFixture(string label, Vector3 position, Vector3 target)
        {
            GameObject head = new(label);
            head.transform.SetParent(transform, false);
            head.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position, Vector3.up));
            float distance = Vector3.Distance(position, target);
            float length = distance * data.beamLengthRatio;

            FixtureFactory.AddSpot(head, data.color, data.lightIntensity, distance * 1.25f, data.spotAngle, data.spotAngle * .6f, data.shadows);
            ArenaLightBeam beam = FixtureFactory.AddBeam(head.transform, data.beamMaterial);
            beam.Shape(length, data.beamStartRadius, Mathf.Tan(data.spotAngle * .5f * Mathf.Deg2Rad) * length, 24, 8);
            beam.Tint(data.color, data.beamIntensity);
            FixtureFactory.AddFlare(head.transform, "Flare Star", data.starFlareMaterial, Vector2.one * data.starSize);
            FixtureFactory.AddFlare(head.transform, "Flare Streak", data.streakFlareMaterial, data.streakSize);
        }
    }
}

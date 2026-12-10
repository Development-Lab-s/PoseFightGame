using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace _00_WorkFolder.SUH.ArenaFX.Scripts
{
    public static class FixtureFactory
    {
        public static Light AddSpot(GameObject head, Color color, float intensity, float range, float angle, float innerAngle, LightShadows shadows)
        {
            Light spot = head.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = color;
            spot.intensity = intensity;
            spot.range = range;
            spot.spotAngle = angle;
            spot.innerSpotAngle = innerAngle;
            spot.shadows = shadows;
            return spot;
        }

        public static ArenaLightBeam AddBeam(Transform head, Material material)
        {
            GameObject beam = new("Beam");
            beam.transform.SetParent(head, false);
            beam.AddComponent<MeshFilter>();
            MeshRenderer view = beam.AddComponent<MeshRenderer>();
            view.sharedMaterial = material;
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
            view.lightProbeUsage = LightProbeUsage.Off;
            view.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return beam.AddComponent<ArenaLightBeam>();
        }

        public static void AddFlare(Transform head, string name, Material material, Vector2 size)
        {
            GameObject flare = GameObject.CreatePrimitive(PrimitiveType.Quad);
            flare.name = name;
            Object.DestroyImmediate(flare.GetComponent<Collider>());
            flare.transform.SetParent(head, false);
            flare.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            flare.transform.localScale = new Vector3(size.x, size.y, Mathf.Max(size.x, size.y));
            MeshRenderer view = flare.GetComponent<MeshRenderer>();
            view.sharedMaterial = material;
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
        }

        public static void DestroyChildren(Transform parent, string prefix)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child.name.StartsWith(prefix, StringComparison.Ordinal)) Object.DestroyImmediate(child.gameObject);
            }
        }
    }
}

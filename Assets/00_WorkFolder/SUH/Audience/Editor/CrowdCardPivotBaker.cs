using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Writes each crowd card's pivot and original facing into UV2 of the card meshes, so the
/// PoseFight/CrowdCard shader can turn every card toward the camera around its own vertical axis.
/// UV2 = (pivot.x, pivot.y, pivot.z, facing angle around Y in radians), all in the mesh's object space.
/// Every card is 4 consecutive vertices. Facing is the quad's horizontal normal, flipped toward the ring.
/// Also sets the atlas importer so the cut-out silhouettes keep their coverage in distant mips.
/// Re-run "Tools/Audience/Bake Crowd Card Pivots" whenever the Stand_N_Cards meshes are regenerated.
/// </summary>
public static class CrowdCardPivotBaker
{
    const string CardsDir = "Assets/00_WorkFolder/SUH/Audience/Cards/";
    const string AtlasPath = CardsDir + "CrowdAtlas.png";
    static readonly Vector3 RingCenterWS = Vector3.zero;

    [MenuItem("Tools/Audience/Bake Crowd Card Pivots")]
    public static void Bake()
    {
        int meshes = 0, cards = 0;
        var done = new HashSet<Mesh>();
        foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { CardsDir.TrimEnd('/') }))
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid));
            if (mesh == null || !done.Add(mesh)) continue;
            cards += BakeMesh(mesh, FindTransformFor(mesh));
            meshes++;
        }
        FixAtlasImport();
        AssetDatabase.SaveAssets();
        Debug.Log("[CrowdCardPivotBaker] Baked pivots for " + cards + " cards in " + meshes + " meshes.");
    }

    static Transform FindTransformFor(Mesh mesh)
    {
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (mf.sharedMesh == mesh) return mf.transform;
        return null; // not in the open scene: assume object space == world space
    }

    static int BakeMesh(Mesh mesh, Transform t)
    {
        var v = mesh.vertices;
        if (v.Length % 4 != 0) { Debug.LogWarning("[CrowdCardPivotBaker] " + mesh.name + " is not made of quads, skipped."); return 0; }

        Vector3 ringOS = t != null ? t.InverseTransformPoint(RingCenterWS) : RingCenterWS;
        var pivots = new List<Vector4>(v.Length);
        for (int i = 0; i < v.Length; i += 4)
        {
            Vector3 center = (v[i] + v[i + 1] + v[i + 2] + v[i + 3]) * 0.25f;
            Vector3 edge = v[i + 1] - v[i];
            edge.y = 0f;
            Vector3 n = Vector3.Cross(edge, Vector3.up).normalized;
            Vector3 toRing = ringOS - center; toRing.y = 0f;
            if (Vector3.Dot(n, toRing) < 0f) n = -n;
            float angle = Mathf.Atan2(n.x, n.z);
            var p = new Vector4(center.x, center.y, center.z, angle);
            for (int k = 0; k < 4; k++) pivots.Add(p);
        }
        mesh.SetUVs(2, pivots);
        EditorUtility.SetDirty(mesh);
        return v.Length / 4;
    }

    static void FixAtlasImport()
    {
        var imp = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
        if (imp == null) return;
        imp.mipmapEnabled = true;
        imp.mipMapsPreserveCoverage = true;
        imp.alphaTestReferenceValue = 0.5f;
        imp.anisoLevel = 4;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.SaveAndReimport();
    }
}

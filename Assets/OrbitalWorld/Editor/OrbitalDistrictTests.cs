using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

public class OrbitalDistrictTests
{
    static IEnumerable<OrbitalSection> Districts()
    {
        foreach (var id in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/OrbitalWorld" }))
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id));
            if (prefab.TryGetComponent<OrbitalSection>(out var art) && art.GetComponentInChildren<OrbitalMachine>())
                yield return art;
        }
    }

    [Test]
    public void MovingPartsStayOutsideFlightAndCameraSpace()
    {
        var checkedMeshes = new HashSet<string>();
        foreach (var district in Districts())
        foreach (var machine in district.GetComponentsInChildren<OrbitalMachine>())
        {
            var t = machine.transform;
            var p = t.localPosition;
            var settings = new SerializedObject(machine);
            var motion = (OrbitalMachine.Motion)settings.FindProperty("motion").enumValueIndex;
            Assert.AreNotEqual(0, settings.FindProperty("speed").floatValue);
            var mesh = machine.GetComponent<MeshFilter>().sharedMesh;
            checkedMeshes.Add(mesh.name);
            // Measure actual radii, since a rotated AABB overestimates the reach of a crane.
            using var data = MeshUtility.AcquireReadOnlyMeshData(mesh);
            using var vertices = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp);
            data[0].GetVertices(vertices);
            float clearance = float.PositiveInfinity;
            foreach (var point in vertices)
            {
                var v = Vector3.Scale(point, t.localScale);
                float gap = motion switch
                {
                    OrbitalMachine.Motion.Transit => Mathf.Abs(p.y) - Mathf.Abs(v.y) - 3.5f,
                    OrbitalMachine.Motion.Spindle => Mathf.Abs(p.x) - new Vector2(v.x, v.z).magnitude - 5,
                    // Central collars enclose the entire 10 x 7 rectangle. Mills turn beside it.
                    _ => Mathf.Abs(p.x) < .001f ? new Vector2(v.x, v.y).magnitude - 6.2f :
                        Mathf.Abs(p.x) - new Vector2(v.x, v.y).magnitude - 5
                };
                clearance = Mathf.Min(clearance, gap);
            }
            Assert.Greater(clearance, 0, $"{district.name}/{machine.name}");
        }
        CollectionAssert.IsSubsetOf(new[] { "Crane", "Mill", "Radar", "Shuttle", "AmberClutch", "IceClutch" }, checkedMeshes);
    }

    [Test]
    public void GalleryLightingCoversTheActualTubularModules()
    {
        int galleries = 0;
        foreach (var district in Districts())
        {
            var cells = district.GetComponentsInChildren<MeshFilter>()
                .Where(m => m.sharedMesh.name.EndsWith("Bore")).Select(m => m.transform.localPosition.z).OrderBy(z => z).ToArray();
            Assert.AreEqual(cells.Length > 0, district.HasGallery, district.name);
            if (!district.HasGallery) continue;
            var lights = district.Lighting(0);
            Assert.AreEqual(cells.Length * 10, lights.y - lights.x, district.name);
            for (int i = 0; i < cells.Length; i++)
                Assert.AreEqual(lights.x + 5 + i * 10, cells[i], district.name);
            galleries++;
        }
        Assert.GreaterOrEqual(galleries, 3);
    }

    [Test]
    public void DistrictsHaveCompleteMeshesAndNoGameplay()
    {
        var districts = Districts().ToArray();
        Assert.GreaterOrEqual(districts.Length, 8);
        foreach (var art in districts)
        {
            Assert.IsEmpty(art.GetComponentsInChildren<Collider>(true));
            Assert.IsEmpty(art.GetComponentsInChildren<Rigidbody>(true));
            foreach (var piece in art.GetComponentsInChildren<MeshFilter>())
            {
                Assert.IsTrue(piece.sharedMesh, piece.name);
                var material = piece.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.AreEqual("OrbitalWorld/Alloy", material.shader.name);
                Assert.IsFalse(ShaderUtil.ShaderHasError(material.shader));
            }
        }
    }
}

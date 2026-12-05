using System.Linq;
using ProjectNexus.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ProjectNexus.EditorTools
{
    /// <summary>
    /// Dresses Sector A in the pack art. Only renderers change: the graybox colliders, and therefore movement,
    /// sight lines and the NavMesh, stay exactly as generated.
    /// </summary>
    internal static class ArenaSkin
    {
        private const float Half = ArenaBuilder.HalfSize;
        private const float CeilingHeight = 17f;

        public static void Apply(Transform geometry)
        {
            PackArt.WeatherKit();
            var skin = new GameObject("Skin").transform;
            Floor(geometry, skin);
            Walls(geometry, skin);
            Ceiling(skin);
            Cover(geometry, skin);
            Doors(skin);
            Reactor(skin);
            Metal();
            Lights(skin);
            Atmosphere(skin);
        }

        private static void Floor(Transform geometry, Transform skin)
        {
            Hide(geometry, "Floor");
            var plate = PackArt.Load(PackArt.Kit + "Floor_01.prefab");
            var grate = PackArt.Load(PackArt.Corridor + "Floor2.prefab");
            const int tiles = 20;
            const float size = Half * 2f / tiles;
            var plateSize = PackArt.Bounds(plate).size;
            for (var x = 0; x < tiles; x++)
            {
                for (var z = 0; z < tiles; z++)
                {
                    var corner = new Vector3(-Half + x * size, 0f, -Half + z * size);
                    // Worn grating marks the two lanes that cross at the reactor; flat plates fill the rest.
                    var lane = x == 6 || x == 13 || z == 6 || z == 13;
                    if (lane)
                        PackArt.Fill(grate, skin, new Bounds(corner + new Vector3(size / 2f, -0.055f, size / 2f), new Vector3(size, 0.12f, size)));
                    else
                        PackArt.Place(plate, skin, corner, Quaternion.identity,
                            new Vector3(size / Mathf.Max(0.01f, plateSize.x), 1f, size / Mathf.Max(0.01f, plateSize.z)));
                }
            }
        }

        private static void Walls(Transform geometry, Transform skin)
        {
            foreach (var name in new[] { "Wall_North", "Wall_South", "Wall_East", "Wall_West" })
                Hide(geometry, name);

            var panel = PackArt.Load(PackArt.Corridor + "Wall12.prefab");
            var kit = PackArt.Load(PackArt.Kit + "Wall_Simple_01.prefab");
            const int columns = 16;
            const float width = Half * 2f / columns;
            const float row = CeilingHeight / 5f;
            for (var level = 0; level < 5; level++)
            {
                // Rows of worn panels with a band of lit kit walls at the height of the old light strips.
                var lit = level == 1 || level == 3;
                var module = lit ? kit : panel;
                var stretch = new Vector3(1f, row / (lit ? 3f : 2f), width / 3f);
                for (var i = 0; i < columns; i++)
                {
                    var along = -Half + i * width;
                    var y = level * row;
                    var turn = Quaternion.Euler(0f, lit ? 180f : 0f, 0f);
                    PackArt.Place(module, skin, new Vector3(-Half - (lit ? 0.25f : 0.1f), y, along), turn, stretch);
                    PackArt.Place(module, skin, new Vector3(Half - (lit ? 0f : 0.02f), y, along), Quaternion.Euler(0f, 180f, 0f) * turn, stretch);
                    PackArt.Place(module, skin, new Vector3(along, y, Half - (lit ? 0f : 0.02f)), Quaternion.Euler(0f, 90f, 0f) * turn, stretch);
                    PackArt.Place(module, skin, new Vector3(along, y, -Half - (lit ? 0.25f : 0.1f)), Quaternion.Euler(0f, 270f, 0f) * turn, stretch);
                }
            }
        }

        private static void Ceiling(Transform skin)
        {
            var roof = PackArt.Load(PackArt.Kit + "Roof_02.prefab");
            const int tiles = 16;
            const float size = Half * 2f / tiles;
            for (var x = 0; x < tiles; x++)
            {
                for (var z = 0; z < tiles; z++)
                {
                    var instance = PackArt.Place(roof, skin, new Vector3(-Half + x * size, CeilingHeight, -Half + z * size),
                        Quaternion.Euler(0f, 0f, 180f), new Vector3(size / 3f, 1f, size / 3f));
                    // The key light stays outside the deck: the ceiling must not shadow the whole arena.
                    foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        // Every block of cover becomes stacked cargo of the same footprint and height.
        private static void Cover(Transform geometry, Transform skin)
        {
            var crate = PackArt.Load(PackArt.Corridor + "Box1.prefab");
            var blocks = geometry.GetComponentsInChildren<BoxCollider>()
                .Where(c => new[] { "Cover_", "Screen_", "Pillar_", "Crate_", "Platform_", "Stair_", "Reactor_Shield" }
                    .Any(c.name.StartsWith) && !c.name.EndsWith("_Glow"))
                .ToArray();
            foreach (var block in blocks)
            {
                block.GetComponent<MeshRenderer>().enabled = false;
                var size = block.size;
                var nx = Mathf.Max(1, Mathf.RoundToInt(size.x / 2.2f));
                var ny = Mathf.Max(1, Mathf.RoundToInt(size.y / 1.2f));
                var nz = Mathf.Max(1, Mathf.RoundToInt(size.z / 2.2f));
                var cell = new Vector3(size.x / nx, size.y / ny, size.z / nz);
                var holder = new GameObject(block.name).transform;
                holder.SetParent(skin, false);
                for (var x = 0; x < nx; x++)
                    for (var y = 0; y < ny; y++)
                        for (var z = 0; z < nz; z++)
                        {
                            var local = Vector3.Scale(cell, new Vector3(x + 0.5f, y + 0.5f, z + 0.5f)) - size / 2f;
                            PackArt.Fill(crate, holder, new Bounds(block.transform.position + local, cell));
                        }

                // Fitted unrotated, then turned with the block it covers.
                var angle = block.transform.eulerAngles.y;
                if (Mathf.Abs(Mathf.DeltaAngle(angle, 0f)) > 1f)
                {
                    foreach (Transform part in holder)
                        part.RotateAround(block.transform.position, Vector3.up, angle);
                }
            }
        }

        private static void Doors(Transform skin)
        {
            var door = PackArt.Load(PackArt.Corridor + "WallDoor.prefab");
            foreach (var x in new[] { -1f, 1f })
            {
                foreach (var z in new[] { -1f, 1f })
                {
                    PackArt.Fill(door, skin, new Bounds(new Vector3(x * 27f, 2.5f, z * (Half - 0.35f)), new Vector3(5.5f, 5f, 0.6f)));
                    var side = new GameObject("SideDoor").transform;
                    side.SetParent(skin, false);
                    PackArt.Fill(door, side, new Bounds(Vector3.zero, new Vector3(5.5f, 5f, 0.6f)));
                    side.SetPositionAndRotation(new Vector3(x * (Half - 0.35f), 2.5f, z * 27f), Quaternion.Euler(0f, 90f, 0f));
                }
            }
        }

        private static void Reactor(Transform skin)
        {
            var fan = PackArt.Load(PackArt.Kit + "Fan_01.prefab");
            foreach (var disc in new[] { (y: 0.31f, width: 8.6f), (y: 13.9f, width: 5.8f), (y: 15f, width: 5.8f) })
                PackArt.Fill(fan, skin, new Bounds(new Vector3(0f, disc.y, 0f), new Vector3(disc.width, 0.25f, disc.width)));

            var rubber = ProjectEffects.Rubber();
            var sheath = ProjectEffects.Sheath();
            for (var i = 0; i < 8; i++)
            {
                var rotation = Quaternion.Euler(0f, i * 45f + 12f, 0f);
                ProjectEffects.Cable(skin, $"Cable_Reactor_{i}", rotation * new Vector3(0f, 14f, 2.6f),
                    rotation * new Vector3(0f, 12.5f - i % 3, 31.6f), 2.5f + i % 3, 0.12f, i % 4 == 0 ? sheath : rubber);
            }
        }

        // Pipes, ledges, ribs and plinths keep their meshes and take a worn metal from the corridor pack.
        private static void Metal()
        {
            var source = PackArt.Load(PackArt.Corridor + "Wall12.prefab").GetComponentInChildren<Renderer>().sharedMaterial;
            var worn = PackArt.Variant(source, "MAT_Skin_Metal", m => m.SetColor("_BaseColor", new Color(0.32f, 0.35f, 0.4f)));
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>())
            {
                if (!renderer.enabled)
                    continue;

                var materials = renderer.sharedMaterials;
                var changed = false;
                for (var i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null || !(materials[i].name == "MAT_Floor" || materials[i].name == "MAT_Wall"
                            || materials[i].name == "MAT_Cover" || materials[i].name == "MAT_Trim"))
                        continue;

                    materials[i] = worn;
                    changed = true;
                }

                if (changed)
                    renderer.sharedMaterials = materials;
            }
        }

        private static void Lights(Transform skin)
        {
            var parent = new GameObject("SkinLights").transform;
            parent.SetParent(skin, false);
            var offsets = new[] { -22f, -7.5f, 7.5f, 22f };
            for (var side = 0; side < 4; side++)
            {
                var rotation = Quaternion.Euler(0f, side * 90f, 0f);
                for (var i = 0; i < offsets.Length; i++)
                {
                    // Alternating blue and orange washes down the walls and across the floor in front of them.
                    var warm = (i + side) % 2 == 1;
                    var position = rotation * new Vector3(offsets[i], 8.5f, Half - 4f);
                    var aim = rotation * new Vector3(offsets[i], 0f, Half - 2f);
                    var light = LightingUtil.Spot($"Wash_{side}_{i}", position, Quaternion.LookRotation(aim - position),
                        warm ? DemoBuilder.Orange : DemoBuilder.ElectricBlue, warm ? 420000f : 210000f, 18f, 120f);
                    light.transform.SetParent(parent, true);
                    light.GetComponent<HDAdditionalLightData>().volumetricDimmer = 1.3f;
                    if (i == 1)
                        light.shadows = LightShadows.Soft;
                }
            }

            foreach (var x in new[] { -15f, 15f })
            {
                foreach (var z in new[] { -15f, 15f })
                {
                    var fill = LightingUtil.Spot($"Deck_{x}_{z}", new Vector3(x, 12f, z), Quaternion.Euler(90f, 0f, 0f),
                        x * z > 0f ? new Color(1f, 0.72f, 0.48f) : new Color(0.62f, 0.76f, 1f), 230000f, 20f, 125f);
                    fill.transform.SetParent(parent, true);
                }
            }

            var probe = new GameObject("Probe_Arena").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(parent, false);
            probe.transform.position = new Vector3(0f, 3f, -12f);
            // Captured south of the reactor, with a box wide enough to cover the whole deck from there.
            var box = new Vector3(Half * 2f, CeilingHeight * 2f, Half * 2f + 24f);
            probe.size = box;
            probe.boxProjection = true;
            var data = probe.gameObject.AddComponent<HDAdditionalReflectionData>();
            data.mode = UnityEngine.Rendering.HighDefinition.ProbeSettings.Mode.Realtime;
            data.realtimeMode = UnityEngine.Rendering.HighDefinition.ProbeSettings.RealtimeMode.OnEnable;
            data.influenceVolume.shape = InfluenceShape.Box;
            data.influenceVolume.boxSize = box;
        }

        private static void Atmosphere(Transform skin)
        {
            var parent = new GameObject("Atmosphere").transform;
            parent.SetParent(skin, false);
            var wet = ProjectEffects.Wet();
            var grime = ProjectEffects.Grime();
            var random = new System.Random(41);
            for (var i = 0; i < 28; i++)
            {
                var position = new Vector3((float)random.NextDouble() * 56f - 28f, 0.15f, (float)random.NextDouble() * 56f - 28f);
                var size = 2.5f + (float)random.NextDouble() * 3.5f;
                ProjectEffects.Project(parent, i % 2 == 0 ? wet : grime, position, (float)random.NextDouble() * 360f,
                    new Vector2(size, size * 1.3f));
            }

            var smoke = ProjectEffects.SmokeMaterial();
            foreach (var position in new[]
                     {
                         new Vector3(-30f, 0.2f, 12f), new Vector3(30f, 0.2f, -13f), new Vector3(11f, 0.2f, 30f),
                         new Vector3(-12f, 0.2f, -30f), new Vector3(-18.2f, 0.2f, 1.8f), new Vector3(0f, 0.4f, 4.3f),
                     })
                ProjectEffects.Plume(parent, "Smoke", position, smoke, 6f, 1.5f);

            var sparks = ProjectEffects.SparkMaterial();
            foreach (var position in new[] { new Vector3(-31.2f, 6.8f, -9f), new Vector3(31.2f, 5.4f, 17f), new Vector3(2.4f, 13.6f, 0f) })
                ProjectEffects.Burst(parent, "Sparks", position, sparks);

            var rubber = ProjectEffects.Rubber();
            for (var side = 0; side < 4; side++)
            {
                var rotation = Quaternion.Euler(0f, side * 90f, 0f);
                for (var i = -2; i < 2; i++)
                    ProjectEffects.Cable(parent, $"Cable_Wall_{side}_{i + 2}", rotation * new Vector3(i * 15f + 2f, 8.6f, 31.3f),
                        rotation * new Vector3(i * 15f + 13f, 8.2f + i * 0.2f, 31.3f), 1.4f, 0.09f, rubber);
            }
        }

        private static void Hide(Transform geometry, string name) =>
            geometry.Find(name).GetComponent<MeshRenderer>().enabled = false;
    }
}

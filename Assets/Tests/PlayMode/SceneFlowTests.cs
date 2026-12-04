using System.Collections;
using NUnit.Framework;
using ProjectNexus.Core;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNexus.Tests.PlayMode
{
    public sealed class SceneFlowTests
    {
        [UnityTest]
        public IEnumerator Bootstrap_OpensMainMenu()
        {
            SceneManager.LoadScene(SceneNames.Bootstrap);
            yield return null;
            yield return null;
            yield return null;

            Assert.AreEqual(SceneNames.MainMenu, SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator Arena_LoadsWithBakedNavMesh_AcrossTheWholeArena()
        {
            SceneManager.LoadScene(SceneNames.Arena);
            yield return null;
            yield return null;

            var south = new Vector3(0f, 0f, -24f);
            foreach (var corner in new[] { new Vector3(-27f, 0f, 27f), new Vector3(27f, 0f, 27f),
                                           new Vector3(27f, 0f, -27f), new Vector3(-27f, 0f, -27f) })
            {
                Assert.IsTrue(NavMesh.SamplePosition(corner, out var hit, 1f, NavMesh.AllAreas), $"No NavMesh at {corner}");
                var path = new NavMeshPath();
                Assert.IsTrue(NavMesh.CalculatePath(hit.position, south, NavMesh.AllAreas, path));
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"Gate {corner} cannot reach the arena");
            }
        }
    }
}

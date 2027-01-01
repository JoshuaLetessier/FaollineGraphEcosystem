using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Faolline.Graph.GameFlow;

namespace Faolline.Graph.GameFlow.Tests.PlayMode
{
    /// <summary>
    /// Who is <see cref="GraphFlowDriver.Active"/>. A single-scene game drops one non-persistent driver and some
    /// ContextTrigger buttons: they fall back to Active, which used to stay null unless the driver persisted, so
    /// every click warned "no active GraphFlowDriver; ignored". A persistent driver keeps priority.
    /// </summary>
    public sealed class ActiveDriverPlayModeTests
    {
        private readonly List<GameObject> _objects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _objects) if (go) Object.Destroy(go);
            _objects.Clear();
        }

        private GraphFlowDriver NewDriver(string name, bool persistent)
        {
            var go = new GameObject(name);
            go.SetActive(false);                       // PersistAcrossScenes is read at Awake
            _objects.Add(go);
            var driver = go.AddComponent<GraphFlowDriver>();
            driver.BootOnStart = false;
            driver.PersistAcrossScenes = persistent;
            go.SetActive(true);                        // → Awake
            return driver;
        }

        [UnityTest]
        public IEnumerator NonPersistentDriver_BecomesActive_WhenThereIsNone_AndClearsOnDestroy()
        {
            Assert.IsNull(GraphFlowDriver.Active, "precondition: no driver left over");
            var driver = NewDriver("scene driver", persistent: false);
            Assert.AreSame(driver, GraphFlowDriver.Active, "the only driver is the active one");

            Object.Destroy(driver.gameObject);
            yield return null;
            Assert.IsNull(GraphFlowDriver.Active, "destroying it clears Active");
        }

        [UnityTest]
        public IEnumerator SecondNonPersistentDriver_DoesNotTakeActive()
        {
            var first = NewDriver("first", persistent: false);
            var second = NewDriver("second", persistent: false);
            yield return null;
            Assert.AreSame(first, GraphFlowDriver.Active, "the first awake keeps it");
            Assert.IsTrue(second != null, "a second non-persistent driver is not destroyed");
        }

        [UnityTest]
        public IEnumerator PersistentDriver_TakesActiveFromANonPersistentOne_AndSurvives()
        {
            var sceneDriver = NewDriver("scene driver", persistent: false);
            var persistent = NewDriver("persistent driver", persistent: true);
            yield return null;
            Assert.IsTrue(persistent != null, "the persistent driver is NOT mistaken for a duplicate and destroyed");
            Assert.AreSame(persistent, GraphFlowDriver.Active, "a persistent driver has priority");
            Assert.IsTrue(sceneDriver != null, "the scene driver stays alive");
        }

        [UnityTest]
        public IEnumerator DuplicatePersistentDriver_StillDestroysItself()
        {
            var original = NewDriver("original", persistent: true);
            var duplicate = NewDriver("duplicate", persistent: true);
            yield return null;
            Assert.AreSame(original, GraphFlowDriver.Active);
            Assert.IsTrue(duplicate == null, "a per-scene copy of the persistent driver destroys itself");
        }
    }
}

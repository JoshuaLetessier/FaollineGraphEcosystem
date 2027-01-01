using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using Faolline.GraphCore;
using Faolline.GraphGameFlow;
using Object = UnityEngine.Object;

namespace Faolline.GraphGameFlow.Tests
{
    /// <summary>
    /// The scene-registry subscription lives with the DRIVER: kept past the flow's End (so the registry stays
    /// accurate after it), never stacked by repeated Boot()s (the 0.16.1 reboot-leak guarantee), dropped by Stop().
    /// Counts this driver's own handlers on SceneManager's static events (the editor has many others).
    /// </summary>
    public class DriverSceneEventSubscriptionTests
    {
        private GameObject _go;
        private GraphFlowDriver _driver;
        private GameFlowGraph _graph;

        [SetUp]
        public void SetUp()
        {
            _graph = ScriptableObject.CreateInstance<GameFlowGraph>();
            _graph.EntryNodeId = "start";
            _graph.AddNode(new StartNodeData { Id = "start", NodeType = StartNodeData.NodeTypeId });  // ends at Boot

            _go = new GameObject("driver");
            _driver = _go.AddComponent<GraphFlowDriver>();
            _driver.BootOnStart = false;
            _driver.Graph = _graph;
        }

        [TearDown]
        public void TearDown()
        {
            _driver.Stop();
            Object.DestroyImmediate(_go);
            Object.DestroyImmediate(_graph);
        }

        private int Handlers(string eventName)
        {
            var field = typeof(SceneManager).GetField(eventName, BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(field, $"SceneManager.{eventName} backing field");
            var list = (field.GetValue(null) as Delegate)?.GetInvocationList() ?? Array.Empty<Delegate>();
            return list.Count(d => ReferenceEquals(d.Target, _driver));
        }

        [Test]
        public void FlowEnd_KeepsTheSceneEvents_AndRebootsNeverStackThem()
        {
            _driver.Boot();
            Assert.IsFalse(_driver.IsRunning, "precondition: the one-node flow ended at Boot()");
            Assert.AreEqual(1, Handlers("sceneLoaded"), "still listening after the flow's End");
            Assert.AreEqual(1, Handlers("sceneUnloaded"));

            _driver.Boot();
            _driver.Boot();
            Assert.AreEqual(1, Handlers("sceneLoaded"), "three boot/end cycles, still exactly one handler");
            Assert.AreEqual(1, Handlers("sceneUnloaded"));
        }

        [Test]
        public void Stop_DropsTheSceneEvents()
        {
            _driver.Boot();
            _driver.Stop();
            Assert.AreEqual(0, Handlers("sceneLoaded"));
            Assert.AreEqual(0, Handlers("sceneUnloaded"));
        }
    }
}

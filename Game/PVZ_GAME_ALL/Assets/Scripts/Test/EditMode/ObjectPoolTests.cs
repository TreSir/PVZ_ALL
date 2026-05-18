using NUnit.Framework;
using UnityEngine;
using ObjectPool;

namespace Tests.EditMode
{
    public class ObjectPoolTests
    {
        private PoolConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = new PoolConfig
            {
                initialSize = 2,
                maxSize = 10,
                autoExpand = true,
                autoReleaseOnSceneChange = false
            };
        }

        [Test]
        public void Preload_CreatesInitialObjects()
        {
            var go = new GameObject("TestPrefab");
            go.SetActive(false);
            var pool = new GameObjectPool(go, null, _config);
            pool.Preload(2);
            Assert.AreEqual(2, pool.Count);
            pool.Dispose();
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Get_ReturnsActiveObject()
        {
            var go = new GameObject("TestPrefab");
            go.SetActive(false);
            var pool = new GameObjectPool(go, null, _config);
            var instance = pool.Get();
            Assert.IsTrue(instance.activeSelf);
            Assert.AreEqual(1, pool.ActiveCount);
            pool.Release(instance);
            pool.Dispose();
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Release_ReturnsObjectToPool()
        {
            var go = new GameObject("TestPrefab");
            go.SetActive(false);
            var pool = new GameObjectPool(go, null, _config);
            var instance = pool.Get();
            pool.Release(instance);
            Assert.IsFalse(instance.activeSelf);
            Assert.AreEqual(0, pool.ActiveCount);
            pool.Dispose();
            Object.DestroyImmediate(go);
        }

        [Test]
        public void ReleaseAll_ReturnsAllObjects()
        {
            var go = new GameObject("TestPrefab");
            go.SetActive(false);
            var pool = new GameObjectPool(go, null, _config);
            pool.Get();
            pool.Get();
            pool.ReleaseAll();
            Assert.AreEqual(0, pool.ActiveCount);
            pool.Dispose();
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Capacity_Respected_WhenAutoExpandIsFalse()
        {
            _config.autoExpand = false;
            _config.maxSize = 1;
            var go = new GameObject("TestPrefab");
            go.SetActive(false);
            var pool = new GameObjectPool(go, null, _config);
            pool.Preload(1);
            pool.Get();
            Assert.Throws<System.InvalidOperationException>(() => pool.Get());
            pool.Dispose();
            Object.DestroyImmediate(go);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace DesiDrift.Core
{
    public class PoolManager : Singleton<PoolManager>
    {
        private readonly Dictionary<string, Queue<GameObject>> _pools = new Dictionary<string, Queue<GameObject>>();
        private readonly Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>();
        private Transform _poolRoot;

        protected override void Awake()
        {
            base.Awake();
            _poolRoot = new GameObject("PoolRoot").transform;
            _poolRoot.SetParent(transform);
        }

        public void CreatePool(string key, GameObject prefab, int initialSize)
        {
            if (_pools.ContainsKey(key)) return;
            _prefabs[key] = prefab;
            var queue = new Queue<GameObject>();
            for (int i = 0; i < initialSize; i++)
            {
                var obj = Instantiate(prefab, _poolRoot);
                obj.SetActive(false);
                queue.Enqueue(obj);
            }
            _pools[key] = queue;
        }

        public GameObject Get(string key, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (!_pools.TryGetValue(key, out var queue)) throw new System.Exception($"Pool not found: {key}. Call CreatePool first.");
            GameObject obj = queue.Count > 0 ? queue.Dequeue() : Instantiate(_prefabs[key], _poolRoot);
            obj.transform.SetParent(parent);
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            return obj;
        }

        public void Release(string key, GameObject obj)
        {
            if (obj == null) return;
            obj.SetActive(false);
            obj.transform.SetParent(_poolRoot);
            if (!_pools.TryGetValue(key, out var queue))
            {
                queue = new Queue<GameObject>();
                _pools[key] = queue;
            }
            queue.Enqueue(obj);
        }

        public void ClearPool(string key)
        {
            if (!_pools.TryGetValue(key, out var queue)) return;
            while (queue.Count > 0) Destroy(queue.Dequeue());
            _pools.Remove(key);
            _prefabs.Remove(key);
        }
    }

    public class ObjectPool<T> where T : Component
    {
        private readonly Queue<T> _items = new Queue<T>();
        private readonly T _prefab;
        private readonly Transform _parent;

        public ObjectPool(T prefab, Transform parent, int initialSize)
        {
            _prefab = prefab; _parent = parent;
            for (int i = 0; i < initialSize; i++) { var o = Object.Instantiate(prefab, parent); o.gameObject.SetActive(false); _items.Enqueue(o); }
        }

        public T Get(Vector3 pos, Quaternion rot)
        {
            var item = _items.Count > 0 ? _items.Dequeue() : Object.Instantiate(_prefab, _parent);
            item.transform.SetPositionAndRotation(pos, rot);
            item.gameObject.SetActive(true);
            return item;
        }

        public void Release(T item) { item.gameObject.SetActive(false); _items.Enqueue(item); }
    }
}

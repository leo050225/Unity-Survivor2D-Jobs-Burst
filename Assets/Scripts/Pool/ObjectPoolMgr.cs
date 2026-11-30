using System;
using System.Collections.Generic;
using UnityEngine;


namespace Pool
{
    /// <summary>
    /// 对象池生命周期接口
    /// </summary>
    public interface IPoolable
    {
        void OnSpawn();
        void OnDespawn();
    }

    [Serializable]
    /// <summary>
    /// 对象池预加载配置项
    /// </summary>
    public struct PoolPreloadConfig
    {
        public GameObject Prefab;
        public int PreloadCount;
    }

    /// <summary>
    /// 通用单例对象池管理器（基于 EntityId 维护预制体与实例的 O(1) 映射，避免归还时重复传入 Prefab）
    /// </summary>
    public class ObjectPoolMgr : MonoBehaviour
    {
        public static ObjectPoolMgr Instance{get; private set;}

        [Header("预加载配置列表")]
        [SerializeField]private List<PoolPreloadConfig> preloadConfigs = new List<PoolPreloadConfig>();

        // Prefab EntityId -> 闲置实例队列
        private readonly Dictionary<EntityId, Queue<GameObject>> _poolDic = new Dictionary<EntityId, Queue<GameObject>>();

        // 实例 EntityId -> 所属 Prefab EntityId（用于 Despawn 时 O(1) 定位归属池）
        private readonly Dictionary<EntityId,EntityId> _instanceToPrefabID = new Dictionary<EntityId, EntityId>();

        private void Awake()
        {
            if(Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            PreloadAll();
        }

        /// <summary>
        /// 按配置表预实例化所有池对象，摊平战斗首次生成尖峰
        /// </summary>
        private void PreloadAll()
        {
            for(int i = 0; i<preloadConfigs.Count; i++)
            {
                var config = preloadConfigs[i];
                if(config.Prefab == null || config.PreloadCount <= 0) continue;
                
                EntityId prefabId = config.Prefab.GetEntityId();
                if(!_poolDic.TryGetValue(prefabId, out var queue))
                {
                    queue = new Queue<GameObject>(config.PreloadCount);
                    _poolDic.Add(prefabId, queue);
                }

                for(int j = 0; j<config.PreloadCount; j++)
                {
                    GameObject instance = Instantiate(config.Prefab, transform);
                    instance.gameObject.SetActive(false);
                    queue.Enqueue(instance);
                    _instanceToPrefabID[instance.GetEntityId()] = prefabId;
                }
            }
        }

        /// <summary>
        /// 从对象池取出实例（池空时自动扩容实例化）
        /// </summary>
        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if(prefab == null) return null;

            EntityId prefabID = prefab.GetEntityId();
            if(!_poolDic.TryGetValue(prefabID, out var que))
            {
                que = new Queue<GameObject>();
                _poolDic.Add(prefabID, que);
            }

            GameObject item;
            if(que.Count > 0)
            {
                item = que.Dequeue();
            }
            else
            {
                item = Instantiate(prefab, position, rotation, transform);
                _instanceToPrefabID[item.GetEntityId()] = prefabID;
            }

            item.transform.SetPositionAndRotation(position, rotation);
            item.SetActive(true);

            if(item.TryGetComponent<IPoolable>(out var poolable))
            {
                poolable.OnSpawn();
            }

            return item;
        }

        /// <summary>
        /// 泛型取出接口（直接返回目标组件）
        /// </summary>
        public T Spawn<T>(T prefab, Vector3 posision, Quaternion rotation) where T : Component
        {
            if(prefab == null) return null;

            GameObject go = Spawn(prefab.gameObject, posision, rotation);
            return go != null ? go.GetComponent<T>() : null;
        }


        /// <summary>
        /// 将实例归还至对应对象池（非本池托管对象直接安全销毁）
        /// </summary>
        public void Despawn(GameObject instance)
        {
            if(instance == null) return;

            EntityId instanceId = instance.GetEntityId();
            if(!_instanceToPrefabID.TryGetValue(instanceId, out EntityId prefabId))
            {
                Destroy(instance.gameObject);
                return;
            }

            // 防止同一实例被重复归还入队，导致后续被多次同时取出
            if (!instance.activeSelf) return;

            if(instance.TryGetComponent<IPoolable>(out var poolable))
            {
                poolable.OnDespawn();
            }

            instance.SetActive(false);

            if(_poolDic.TryGetValue(prefabId, out var queue))
            {
                queue.Enqueue(instance);
            }
        }
        
        /// <summary>
        /// 泛型归还接口
        /// </summary>
        public void Despawn<T>(T instance) where T : Component
        {
            if(instance != null)
            {
                Despawn(instance.gameObject);
            }
        }
    }
}

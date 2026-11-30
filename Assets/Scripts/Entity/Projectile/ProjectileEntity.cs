using Data;
using Pool;
using Unity.Mathematics;
using UnityEngine;

namespace Projectile
{
    /// <summary>
    /// 投掷物表现层外壳 不含逻辑 Update
    /// </summary>
    public sealed class ProjectileEntity : MonoBehaviour, IPoolable
    {
        [Header("投掷物基础数据")]
        [SerializeField] private ProjectileData baseData;

        [Header("组件引用")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        public ProjectileData Data => baseData;
        public ProjectileType Type => baseData.Type;
        public Transform CachedTransform => transform;
        
        private void Awake()
        {
            if(spriteRenderer != null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
        }

        public void OnSpawn(){}

        public void OnDespawn(){}

        public void Init(Vector3 spawnPos, float2 direction)
        {
            CachedTransform.position = spawnPos;
            UpdateRotation(direction);
        }

        public void UpdateTransform(float2 position, float2 direction)
        {
            CachedTransform.position = new Vector3(position.x, position.y, 0f);
            UpdateRotation(direction);
        }

        public void UpdateRotation(float2 direction)
        {
            if(math.lengthsq(direction) > 0.00001f)
            {
                float angle = math.atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                // 贴图默认朝上，减 90° 对齐飞行方向
                CachedTransform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
            }
        }
    }
}
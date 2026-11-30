using Pool;
using UnityEngine;

namespace Gem
{   
    /// <summary>
    /// 经验水晶表现层外壳 不含逻辑 Update
    /// </summary>
    public class GemEntity : MonoBehaviour, IPoolable
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] tierSprite;

        public Transform CacheTransform{get; private set;}

        private void Awake()
        {
            CacheTransform = transform;

            if(spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
        }

        public void UpdatePos(Vector3 worldPos)
        {
            CacheTransform.position = worldPos;
        }
        
        /// <summary>
        /// 按水晶品阶切换对应贴图
        /// </summary>
        public void SetTier(int tier)
        {
            if (spriteRenderer == null || tierSprite == null || tierSprite.Length == 0) return;

            int index = Mathf.Clamp(tier - 1, 0, tierSprite.Length - 1);
            if (tierSprite[index] != null)
            {
                spriteRenderer.sprite = tierSprite[index];
            }
        }
        
        public void OnSpawn(){}

        public void OnDespawn()
        {
            CacheTransform.localScale = Vector3.one;
        }
    }
}
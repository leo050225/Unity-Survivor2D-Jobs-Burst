using Pool;
using UnityEngine;

namespace Monster
{
    /// <summary>
    /// 怪物表现层外壳 不含逻辑 Update
    /// </summary>
    public class MonsterEntity : MonoBehaviour, IPoolable
    {
        [Header("引用物件")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;

        // 预先转为 Hash，避免每帧对数百只可见怪物产生字符串哈希开销
        private static readonly int HorizontalHash = Animator.StringToHash("horizontal");
        private static readonly int VerticalHash = Animator.StringToHash("vertical");
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");

        private const float FlashDuration = 0.1f;

        private float _flashTimer = 0f;
        // 使用 MaterialPropertyBlock 控制受击白闪，避免实例化材质产生 GC 与打断合批
        private MaterialPropertyBlock _propBlock;

        public Transform CachedTransform => transform;

        private void Awake()
        {
            if(spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if(animator == null)
            {
                animator = GetComponent<Animator>();
            }

            _propBlock = new MaterialPropertyBlock();
        }

        public void SetMoveAnim(float horizontal, float vertical)
        {
            if(animator == null) return;

            animator.SetFloat(HorizontalHash, Mathf.Abs(horizontal));
            animator.SetFloat(VerticalHash, Mathf.Abs(vertical));
        }

        public void OnSpawn()
        {
            if(spriteRenderer != null)
            {
                spriteRenderer.color = Color.white;
                spriteRenderer.flipX = false;
                // 确保从对象池取出时不会残留上次回收前的受击白闪
                SetFlash(0f);
            }

            SetMoveAnim(0f,0f);
        }

        public void OnDespawn()
        {
            _flashTimer = 0f;
            SetFlash(0f);
            SetMoveAnim(0f, 0f);
        }

        /// <summary>
        /// 按水平方向翻转朝向
        /// </summary>
        public void SetFacing(float dirX)
        {
            if(spriteRenderer != null && Mathf.Abs(dirX) > 0.01f)
            {
                spriteRenderer.flipX = dirX < 0f;
            }
        }

        public void TriggerHitFlash()
        {
            _flashTimer = FlashDuration;
            SetFlash(1f);
        }

        public void UpdateFlash(float dt)
        {
            if(_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if(_flashTimer <= 0f)
                {
                    SetFlash(0f);
                }
            }
        }

        public void SetFlash(float amount)
        {
            if(spriteRenderer == null || _propBlock == null) return;
            spriteRenderer.GetPropertyBlock(_propBlock);
            _propBlock.SetFloat(FlashAmountId, amount);
            spriteRenderer.SetPropertyBlock(_propBlock);
        }
    }
}
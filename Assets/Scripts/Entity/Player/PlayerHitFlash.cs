using UnityEngine;

namespace Player
{
    /// <summary>
    /// 玩家受击白闪表现组件 基于MaterialPropertyBlock实现材质修改
    /// </summary>
    public class PlayerHitFlash : MonoBehaviour
    {
        [SerializeField] private PlayerStats playerStats;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private float flashDuration = 0.12f;

        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");

        private MaterialPropertyBlock _propBlock;
        private float _flashTimer;

        private void Awake()
        {
            if(playerStats == null)
            {
                playerStats = GetComponent<PlayerStats>();
            }

            if(spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            _propBlock = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            if(playerStats == null) return;
            playerStats.OnPlayerDamaged += TriggerFlash;
        }

        private void OnDisable()
        {
            if(playerStats != null)
            {
                playerStats.OnPlayerDamaged -= TriggerFlash;
            }

            _flashTimer = 0f;
            SetFlash(0f);
        }

        private void Update()
        {
            if (_flashTimer <= 0f) return;

            _flashTimer -= Time.deltaTime;
            if (_flashTimer <= 0f)
            {
                SetFlash(0f);
            }
        }

        private void TriggerFlash()
        {   
            _flashTimer = flashDuration;
            SetFlash(1f);
        }

        private void SetFlash(float amount)
        {
            if(spriteRenderer == null || _propBlock == null) return;

            spriteRenderer.GetPropertyBlock(_propBlock);
            _propBlock.SetFloat(FlashAmountId, amount);
            spriteRenderer.SetPropertyBlock(_propBlock);
        }
    }
}
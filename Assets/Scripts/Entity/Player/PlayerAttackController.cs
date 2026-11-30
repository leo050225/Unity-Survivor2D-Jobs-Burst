using System;
using Core;
using Data;
using Unity.Mathematics;
using UnityEngine;


namespace Player
{   
    /// <summary>
    /// 玩家自动攻击控制器（负责远程鼠标指向射击与近战挥砍节奏调度
    /// </summary>
    public class PlayerAttackController : MonoBehaviour
    {
        public static PlayerAttackController Instance;

        [Header("管线与组件引用")]
        [SerializeField] private CombatPipelineMgr pipelineMgr;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform meleePivotTransform;
        [SerializeField] private PlayerMove playerMove;
        [SerializeField] private PlayerStats playerStats;

        [Header("投掷物配置")]
        [SerializeField] private float shootInterval = 0.8f;

        [Header("近战配置")]
        [SerializeField] private float baseMeleeInterval = 1.2f;
        [SerializeField] private float meleeRadius = 1.8f;
        [SerializeField] private float meleeForwardOffset = 1.2f;
        [SerializeField] private float meleeKnockbackPower = 8.0f;
        [SerializeField] private float meleeKnockbakcDuration = 0.2f;

        [Header("攻速倍率（1.0 = 100%）")]
        [SerializeField] private float attackSpeedMultiplier = 1.0f;

        [Header("速度继承配置")]
        [SerializeField, Range(0f, 1.5f)] private float velocityInherutance = 1f;

        private float _shootTimer = 0f;
        private float _meleeTimer = 0f;

        public float AttackSpeedMultiplier => attackSpeedMultiplier;

        private void Awake()
        {
            if(Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            if(pipelineMgr == null)
            {
                pipelineMgr = CombatPipelineMgr.Instance;
            }

            if(mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            if(playerMove == null)
            {
                playerMove = GetComponent<PlayerMove>();
            }
            
            if(playerStats == null)
            {
                playerStats = GetComponent<PlayerStats>();
            }
        }

        private void Update()
        {
            if(Time.timeScale <= 0f) return;
            float dt = Time.deltaTime;
            float clampedSpeedMul = Mathf.Max(0.1f, attackSpeedMultiplier);

            _shootTimer -= dt;
            if(_shootTimer <= 0f)
            {
                _shootTimer = shootInterval / clampedSpeedMul;
                FireProjectectileToMouse();
            }

            _meleeTimer -= dt;
            if(_meleeTimer <= 0f)
            {
                _meleeTimer = baseMeleeInterval / clampedSpeedMul;
                TriggerMeleeSlash();
                if(animator != null)
                {
                    animator.SetTrigger("Slash");
                }
            }
        }

        /// <summary>
        /// 升级接口：累加攻速倍率
        /// </summary>
        public void AddAttackSpeed(float addMultiplier)
        {
            if(addMultiplier <= 0f) return;
            attackSpeedMultiplier = Mathf.Max(0.1f, attackSpeedMultiplier + addMultiplier);
        }

        public void SetAttackSpeed(float multiplier)
        {
            attackSpeedMultiplier = Mathf.Max(0.1f, multiplier);
        }

        private void FireProjectectileToMouse()
        {
            if(pipelineMgr == null || mainCamera == null) return;

            Vector3 mouseScreenPos = Input.mousePosition;
            mouseScreenPos.z -= mainCamera.transform.position.z;
            Vector2 mouseWorldPos = mainCamera.ScreenToWorldPoint(mouseScreenPos);

            float2 origin = new float2(transform.position.x, transform.position.y);
            float2 target = new float2(mouseWorldPos.x, mouseWorldPos.y);

            float2 diff = target - origin;
            float sqrLen = math.lengthsq(diff);
            float2 aimDir = sqrLen > 0.0001f ? diff * math.rsqrt(sqrLen) : new float2(1f, 0f);

            // 仅叠加玩家速度在瞄准方向上的正向投影（后退时取 0 防止子弹减速，横移时不偏离准星）
            float2 playerVel = playerMove != null 
                ? new float2(playerMove.CurrentVelocity.x, playerMove.CurrentVelocity.y)
                : float2.zero;
            float extraSpeed = math.max(0f, math.dot(playerVel, aimDir)) * velocityInherutance;

            pipelineMgr.TrySpawnProjectile(origin, target, ProjectileType.PlayerBullet, extraSpeed);
        }

        private void TriggerMeleeSlash()
        {
            Vector2 facingDir = playerMove != null ? playerMove.LastFacingDir : Vector2.right;
            bool isFacingRight = facingDir.x > 0.01f;
            float sign = isFacingRight ? 1f : -1f;

            if(meleePivotTransform != null)
            {
                meleePivotTransform.localScale = new Vector3(isFacingRight ? 1f : -1f,1f,1f);
                meleePivotTransform.position = transform.position + new Vector3(sign * meleeForwardOffset, 0f, 0f);
            }
        }

        /// <summary>
        /// 近战动画关键帧回调：向核心管线入队范围挥砍判定
        /// </summary>
        public void OnSlashHitFrame()
        {
            if(pipelineMgr == null || playerStats == null) return;

            Vector2 facingDir = playerMove != null ? playerMove.LastFacingDir : Vector2.left;
            float sign = facingDir.x > 0.01f ? 1f : -1f;

            float2 playerPos = new float2(transform.position.x, transform.position.y);
            float2 attackPos = playerPos + new float2(sign * meleeForwardOffset, 0f);

            pipelineMgr.ExecuteMeleeSlashDamage(
                attackPos,
                meleeRadius,
                playerStats.Damage,
                meleeKnockbackPower,
                meleeKnockbakcDuration
            );
        }
    }
}
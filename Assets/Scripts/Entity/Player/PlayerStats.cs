using System;
using Data;
using Unity.Mathematics;
using UnityEngine;

namespace Player
{   
    /// <summary>
    /// 玩家战斗属性与受击无敌帧管理（通过 C# Action 单向通知低频业务层，不依赖 PureMVC）
    /// </summary>
    public class PlayerStats : MonoBehaviour
    {
        public static PlayerStats Instance;

        [Header("玩家基础属性")]
        [SerializeField] private PlayerData baseData = new PlayerData(){
            MaxHp = 100,
            MoveSpeed = 5.0f,
            Damage = 10,
            CollisionRadius = 0.3f,
            PickupRadius = 2.5f,
            InnvulnerabilityTime = 0.5f,
        };

        public float MaxHp => baseData.MaxHp;
        public float CurrHp => baseData.CurrentHp;
        public float MoveSpeed => baseData.MoveSpeed;
        public float Speed => baseData.MoveSpeed;
        public float Damage => baseData.Damage;
        public float PickupRadius => baseData.PickupRadius;
        public float CollisionRadius => baseData.CollisionRadius;
        public bool IsDead => CurrHp <= 0f;

        private float _invulnerabilityTimer = 0f;
        
        // 低频状态事件（供 HUD 与表现层组件订阅）
        public event Action<float,float> OnHpChange; // (CurrHp, MaxHp) 
        public event Action OnPlayerDied;
        public event Action OnPlayerDamaged;

        private void Awake()
        {
            if(Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Init();
        }

        private void Update()
        {
            if(_invulnerabilityTimer > 0f)
            {
                _invulnerabilityTimer -= Time.deltaTime;
                if(_invulnerabilityTimer <= 0f)
                {
                    baseData.IsInvulnerable = false;
                }
            }
        }

        private void Init()
        {
            baseData.CurrentHp = baseData.MaxHp;
            baseData.IsInvulnerable = false;
            baseData.KnockbackVelocity = float2.zero;
            baseData.IsDead = baseData.CurrentHp <= 0;
        }

        /// <summary>
        /// 升级接口：提升基础攻击力
        /// </summary>
        public void AddDamage(float amount)
        {
            if(amount <= 0f) return;
            baseData.Damage += amount;
        }

        /// <summary>
        /// 升级接口：提升生命上限并回满生命值
        /// </summary>
        public void UpgradeMaxHpAndFullHeal(float amount)
        {
            if(IsDead || amount <= 0f) return;

            baseData.MaxHp += amount;
            baseData.CurrentHp = baseData.MaxHp;
            OnHpChange?.Invoke(CurrHp, MaxHp);
        }

        /// <summary>
        /// 升级接口：提升移动速度
        /// </summary>
        public void AddMoveSpeed(float amount)
        {
            if(amount <= 0f) return;
            baseData.MoveSpeed +=amount;
        }

        /// <summary>
        /// 恢复生命值
        /// </summary>
        public void Heal(float amount)
        {
            if(IsDead || amount <= 0f || CurrHp >= MaxHp) return;

            baseData.CurrentHp = Mathf.Min(baseData.CurrentHp + amount, MaxHp);

            OnHpChange?.Invoke(CurrHp, MaxHp);
        }

        /// <summary>
        /// 结算受击扣血并触发无敌帧
        /// </summary>
        public void TakeDamge(float damge)
        {
            if(IsDead || damge <= 0f || _invulnerabilityTimer > 0f)return;

            baseData.CurrentHp -= damge;
            OnPlayerDamaged?.Invoke();

            if(CurrHp <= 0f)
            {
                baseData.CurrentHp = 0f;
                OnHpChange?.Invoke(CurrHp, MaxHp);
                Dead();
                return;
            }

            _invulnerabilityTimer = baseData.InnvulnerabilityTime;
            baseData.IsInvulnerable = true;
            OnHpChange?.Invoke(CurrHp, MaxHp);
        }

        /// <summary>
        /// 设置移动速度（仅在高于当前值时生效）
        /// </summary>
        public void SetMoveSpeed(float newSpeed)
        {
            baseData.MoveSpeed = Speed > newSpeed ? Speed : newSpeed;
        }

        /// <summary>
        /// 设置经验拾取半径（仅在高于当前值时生效）
        /// </summary>
        public void SetPickupRadius(float newRadius)
        {
            baseData.PickupRadius = PickupRadius > newRadius ? PickupRadius : newRadius;
        }

        /// <summary>
        /// 触发玩家死亡流程
        /// </summary>
        public void Dead()
        {
            baseData.IsDead = true;
            OnPlayerDied?.Invoke();
            enabled = false;
        }
    }
}
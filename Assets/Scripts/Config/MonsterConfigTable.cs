using System;
using System.Collections.Generic;
using Data;
using Unity.Mathematics;
using UnityEngine;

namespace Config
{
    /// <summary>
    /// 怪物基础属性配置结构
    /// </summary>
    [Serializable]
    public struct MonsterBaseConfig
    {
        public MonsterType type;
        public float BaseHp;
        public float BaseSpeed;
        public float BaseAtk;
        public float CollisionRadius;
        public float AtkCooldown;
        public float AtkRange;
    }

    /// <summary>
    /// 怪物基础属性静态配置表
    /// </summary>
    public static class MonsterConfigTable
    {
        private static readonly Dictionary<MonsterType, MonsterBaseConfig> _config =
            new Dictionary<MonsterType, MonsterBaseConfig>();

        static MonsterConfigTable()
        {
            Register(new MonsterBaseConfig
            {
               type = MonsterType.Torch_Purple,
               BaseHp = 3f,
               BaseSpeed = 3f,
               BaseAtk = 3f,
               CollisionRadius = 0.3f,
               AtkCooldown = 0f,
               AtkRange = 0f 
            });

            Register(new MonsterBaseConfig
            {
                type = MonsterType.Archer_Red,
                BaseHp = 2f,
                BaseSpeed = 2f,
                BaseAtk = 1f,
                CollisionRadius = 0.35f,
                AtkCooldown = 2f,
                AtkRange = 5f    
            });

            Register(new MonsterBaseConfig
            {
                type = MonsterType.TNT_Yellow,
                BaseHp = 1f,
                BaseSpeed = 1f,
                BaseAtk = 2f,
                CollisionRadius = 0.38f,
                AtkCooldown = 3.5f,
                AtkRange = 4.0f
            });
        }

        /// <summary>
        /// 注册或覆写单条怪物配置
        /// </summary>
        public static void Register(MonsterBaseConfig config)
        {
            _config[config.type] = config;
        }

        /// <summary>
        /// 按类型获取怪物基础配置
        /// </summary>
        public static MonsterBaseConfig Get(MonsterType type)
        {
            if(_config.TryGetValue(type, out var cfg))
            {
                return cfg;
            }

            Debug.LogError($"[MonsterConfigTable] 缺少怪物类型配置: {type}");
            return default;
        }

        /// <summary>
        /// 按基础配置构建运行时 MonsterData 模板（默认标记为未激活/死亡）
        /// </summary>
        public static MonsterData GetData(MonsterType type)
        {
            if(_config.TryGetValue(type, out var cfg))
            {
                return new MonsterData
                {
                    Type = type,
                    MaxHp = cfg.BaseHp,
                    CurrentHp = cfg.BaseHp,
                    MoveSpeed = cfg.BaseSpeed,
                    Damage = cfg.BaseAtk,
                    CollisionRadius = cfg.CollisionRadius,
                    AtkCooldownTimer = cfg.AtkCooldown,
                    KnockbackVelocity = float2.zero,
                    KnockbackTimer = 0f,
                    IsDead = true,
                };
            }
            
            Debug.LogError($"[MonsterConfigTable] 无法构建数据，缺少怪物类型配置: {type}");
            return default;
        }

        /// <summary>
        /// 批量加载外部配置数据
        /// </summary>
        public static void LoadFromExternalData(IEnumerable<MonsterBaseConfig> configs)
        {
            if (configs == null) return;

            _config.Clear();
            foreach(var cfg in configs)
            {
                _config[cfg.type] = cfg;
            }
        }
    }
}
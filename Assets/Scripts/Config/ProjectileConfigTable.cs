using System;
using System.Collections.Generic;
using Data;
using Unity.Mathematics;
using UnityEngine;

namespace Config
{
    /// <summary>
    /// 投掷物基础属性配置结构
    /// </summary>
    [Serializable]
    public struct ProjectileBaseConfig
    {
        public ProjectileType type;
        public float Speed;
        public float DamgeMul; // // 伤害倍率（基于发射者基础攻击力缩放）
        public float Radius;
        public float RemainingLife;
        public float KnockbackValue;
        public float KnockbackTime;
        public int Penetration;
    }
    
    /// <summary>
    /// 投掷物静态配置表
    /// </summary>
    public static class ProjectileConfigTable
    {
        private static readonly Dictionary<ProjectileType, ProjectileBaseConfig> _config =
            new Dictionary<ProjectileType, ProjectileBaseConfig>();

        static ProjectileConfigTable()
        {
            Register(new ProjectileBaseConfig
            {
                type = ProjectileType.PlayerBullet,
                Speed = 6f,
                DamgeMul = 0.5f,
                Radius = 0.25f,
                RemainingLife = 4f,
                KnockbackValue = 0f,
                KnockbackTime = 0f,
                Penetration = 10
            });

            Register(new ProjectileBaseConfig
            {
                type = ProjectileType.EnemyArrow,
                Speed = 6f,
                DamgeMul = 1f,
                Radius = 0.2f,
                RemainingLife = 4f,
                KnockbackValue = 0f,
                KnockbackTime = 0f,
                Penetration = 1
            });
        
            Register(new ProjectileBaseConfig
            {
                type = ProjectileType.EnemyTNT, 
                Speed = 4.5f,
                DamgeMul = 1f,
                Radius = 0.35f,
                RemainingLife = 3.5f,
                KnockbackValue = 0f,
                KnockbackTime = 0f,
                Penetration = 1
            });
        }

        /// <summary>
        /// 注册或覆写单条投掷物配置
        /// </summary>
        public static void Register(ProjectileBaseConfig config)
        {
            _config[config.type] = config;
        }

        /// <summary>
        /// 按类型获取投掷物基础配置
        /// </summary>
        public static ProjectileBaseConfig Get(ProjectileType type)
        {
            if(_config.TryGetValue(type, out var cfg))
            {
                return cfg;
            }
            Debug.LogError($"[ProjectileConfigTable] 缺少投掷物类型配置: {type}");
            return default;
        }

        /// <summary>
        /// 按基础配置构建运行时 ProjectileData 模板
        /// </summary>
        public static ProjectileData GetData(ProjectileType type)
        {
            if(_config.TryGetValue(type, out var cfg))
            {
                return new ProjectileData
                {
                    Type = type,
                    Position = float2.zero,
                    Direction = float2.zero,
                    Speed = cfg.Speed,
                    Damage = cfg.DamgeMul,
                    Radius = cfg.Radius,
                    RemainingLife = cfg.RemainingLife,
                    KnockbackValue = cfg.KnockbackValue,
                    KnockbackTime = cfg.KnockbackTime,
                    Penetration = cfg.Penetration,
                    isActive = false
                };
            }
            Debug.LogError($"[ProjectileConfigTable] 无法构建数据，缺少投掷物类型配置: {type}");
            return default;
        }

        /// <summary>
        /// 批量加载外部配置数据
        /// </summary>
        public static void LoadFromExternalData(IEnumerable<ProjectileBaseConfig> configs)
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
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Config
{
    /// <summary>
    /// 升级属性选项枚举
    /// </summary>
    public enum LevelUpOptionType : byte
    {
        Attack = 0,
        AttackSpeed = 1,
        MaxHpAndHeal = 2,
        MoveSpeed = 3,
    }

    
    /// <summary>
    /// 单个升级选项配置结构
    /// </summary>
    [Serializable]
    public struct LevelUpOptionConfig
    {
        public LevelUpOptionType Type;
        public string Title;
        public string Description;
        public float Value;
    }

    /// <summary>
    /// 升级属性选项静态配置表
    /// </summary>
    public static class LevelUpConfigTable
    {
        private static readonly Dictionary<LevelUpOptionType, LevelUpOptionConfig> _configMap = 
            new Dictionary<LevelUpOptionType, LevelUpOptionConfig>();

        // 维护 UI 展示的固定顺序
        private static readonly List<LevelUpOptionConfig> _orderedList = 
            new List<LevelUpOptionConfig>(4);

        static LevelUpConfigTable()
        {
            Register(new LevelUpOptionConfig
            {
               Type = LevelUpOptionType.Attack,
               Title = "攻击强化",
               Description = "攻击力 +5",
               Value = 5f,
            });

            Register(new LevelUpOptionConfig
            {
               Type = LevelUpOptionType.AttackSpeed,
               Title = "攻速强化",
               Description = "攻击速度 +15%",
               Value = 0.15f,
            });

            Register(new LevelUpOptionConfig
            {
               Type = LevelUpOptionType.MaxHpAndHeal,
               Title = "生命强化",
               Description = "生命上限 +20 并回满生命",
               Value = 20f, 
            });

            Register(new LevelUpOptionConfig
            {
                Type = LevelUpOptionType.MoveSpeed,
                Title = "移速强化",
                Description = "移动速度 +0.5",
                Value = 0.5f,
            });
        }

        /// <summary>
        /// 注册或覆写单个升级选项配置
        /// </summary>
        public static void Register(LevelUpOptionConfig config)
        {
            bool exists = _configMap.ContainsKey(config.Type);
            _configMap[config.Type] = config;

            if(exists)
            {
                // 原地覆写以保持原有 UI 展示顺序
                for(int i = 0; i<_orderedList.Count; i++)
                {
                    if(_orderedList[i].Type == config.Type)
                    {
                        _orderedList[i] = config;
                        break;
                    }
                }
            }
            else
            {
                _orderedList.Add(config);
            }
        }

        /// <summary>
        /// 按类型获取对应配置
        /// </summary>
        public static LevelUpOptionConfig Get(LevelUpOptionType type)
        {
            if(_configMap.TryGetValue(type, out var cfg))
            {
                return cfg;   
            }
            
            Debug.LogError($"[LevelUpConfigTable] 缺少升级选项配置: {type}");
            return default;
        }

        /// <summary>
        /// 获取按固定顺序排列的只读配置列表
        /// </summary>
        public static IReadOnlyList<LevelUpOptionConfig> GetAll() => _orderedList;

        /// <summary>
        /// 批量加载外部配置数据
        /// </summary>
        public static void LoadFromExternalData(IEnumerable<LevelUpOptionConfig> configs)
        {
            if (configs == null) return;

            _configMap.Clear();
            _orderedList.Clear();
            foreach(var cfg in configs)
            {
                Register(cfg);
            }
        }
    }
}
using System;
using System.Collections.Generic;

namespace Config
{
    /// <summary>
    /// 经验水晶阶梯配置结构
    /// </summary>
    [Serializable]
    public struct GemBaseConfig
    {
        public float ExpValue;
        public int Tier;
    }

    /// <summary>
    /// 经验水晶静态配置表
    /// </summary>
    public static class GemConfigTable
    {
        private static readonly Dictionary<int, GemBaseConfig> _config = new Dictionary<int, GemBaseConfig>();

        static GemConfigTable()
        {
            Register(new GemBaseConfig
            {
               Tier = 1,
               ExpValue = 20, 
            });

            Register(new GemBaseConfig
            {
                Tier = 2,
                ExpValue = 100,
            });
        }

        /// <summary>
        /// 注册或覆写单个阶梯的水晶配置
        /// </summary>
        public static void Register(GemBaseConfig config)
        {
            _config[config.Tier] = config;
        }

        /// <summary>
        /// 按品阶获取对应经验水晶配置
        /// </summary>
        public static GemBaseConfig Get(int tier)
        {
            if(_config.TryGetValue(tier, out var cfg))
            {
                return cfg;
            }
            return default;
        }

        /// <summary>
        /// 批量加载外部配置数据
        /// </summary>
        public static void LoadFromExternalData(IEnumerable<GemBaseConfig> configs)
        {
            if (configs == null) return;

            _config.Clear();
            foreach (var cfg in configs)
            {
                _config[cfg.Tier] = cfg;
            }
        }
    }
}
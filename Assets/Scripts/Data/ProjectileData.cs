using System;
using Unity.Mathematics;

namespace Data
{
    /// <summary>
    /// 投掷物类型枚举
    /// </summary>
    public enum ProjectileType : byte
    {
        PlayerBullet = 0,
        EnemyArrow = 1,
        EnemyTNT = 2
    }
    
    /// <summary>
    /// 投掷物运行时数据结构
    /// </summary>
    [Serializable]
    public struct ProjectileData
    {
        public float2 Position;
        public float2 Direction;

        public float Speed;
        public float Damage;
        public float Radius;
        public float RemainingLife;
        public float KnockbackValue;
        public float KnockbackTime;

        public int Penetration;
        
        public bool isActive;
        public ProjectileType Type;
    }
}
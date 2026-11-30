using System;
using Unity.Mathematics;

namespace Data
{
    /// <summary>
    /// 怪物类型枚举
    /// </summary>
    [Serializable]
    public enum MonsterType : byte
    {
        Torch_Purple = 0,   // 近战追击
        Archer_Red = 1,     // 远程弓手
        TNT_Yellow = 2,     // 远程投弹手
    }

    /// <summary>
    /// 怪物运行时数据结构
    /// </summary>
    [Serializable]
    public struct MonsterData
    {
        public float2 KnockbackVelocity;
        
        public float MaxHp;
        public float CurrentHp;
        public float MoveSpeed;
        public float Damage;
        public float CollisionRadius;

        public float KnockbackTimer;
        public float AtkCooldownTimer;
        public float AtkCooldown;
        public float AtkRange;

        public bool IsDead;
        public MonsterType Type;
    }
}

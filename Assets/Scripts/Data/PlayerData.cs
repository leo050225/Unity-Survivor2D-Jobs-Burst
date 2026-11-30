using System;
using Unity.Mathematics;

namespace Data
{
    /// <summary>
    /// 玩家运行时基础数据结构
    /// </summary>
    [Serializable]
    public struct PlayerData
    {
        public float2 KnockbackVelocity;
        
        public float MaxHp;
        public float CurrentHp;
        public float MoveSpeed;
        public float Damage;
        public float CollisionRadius;
        public float PickupRadius;
        public float InnvulnerabilityTime;

        public bool IsInvulnerable;
        public bool IsDead;
    }
}
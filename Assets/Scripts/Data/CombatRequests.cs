using Config;
using Unity.Mathematics;


namespace Data
{   
    /// <summary>
    /// 敌方远程开火请求
    /// </summary>
    public struct ShootRequest
    {
        public ProjectileType Type;
        public float2 Origin;
        public float2 Target;
        public float Damage;
    }

    /// <summary>
    /// 玩家受击扣血请求
    /// </summary>
    public struct PlayerDamageRequest
    {
        public float Damage;
    }
    
    /// <summary>
    /// 怪物死亡掉落经验水晶请求
    /// </summary>
    public struct DropRequest
    {
        public float2 Position;
        public float ExpValue;
        public int Tier;
        public int MonsterIndex; 
    }

    /// <summary>
    /// 玩家近战挥砍范围判定请求
    /// </summary>
    public struct MeleeSlashRequest
    {
        public float2 CenterPos;
        public float Radius;
        public float Damage;
        public float KnockbackPower;
        public float KnockbackDuration;
    }

    /// <summary>
    /// 怪物受击结算请求（含击退冲量与持续时间）
    /// </summary>
    public struct MonsterHitRequest
    {
        public float2 KnockbackVelocity;
        public float KnockbackTimer;
        public float Damage;
        public int MonsterIndex;
    }

    /// <summary>
    /// 外部刷怪请求
    /// </summary>
    public struct SpawnMonsterRequest
    {
        public MonsterData Data;
        public float2 SpawnPos;
    }

    /// <summary>
    /// 玩家发射投掷物请求
    /// </summary>
    public struct SpawnProjectileRequest
    {
        public ProjectileBaseConfig ConFig;
        public float2 Origin;
        public float2 Target;
        public float ExtraSpeed;
    }
}
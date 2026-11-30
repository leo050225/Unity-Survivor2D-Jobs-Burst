using Data;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Jobs
{
    /// <summary>
    /// 远程怪攻击决策 Job
    /// </summary>
    [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Standard)]
    public struct MonsterRangedAIJob : IJobParallelFor
    {
        [ReadOnly]public float DeltaTime;
        [ReadOnly]public float2 PlayerPos;
        [ReadOnly]public NativeArray<float2> MonstersCurrPos;

        public NativeArray<MonsterData> Monsters;
        
        public NativeQueue<ShootRequest>.ParallelWriter ShootRequests;

        public void Execute(int index)
        {
            MonsterData m = Monsters[index];
            bool isRanged = m.Type == MonsterType.Archer_Red || m.Type == MonsterType.TNT_Yellow;
            if(m.IsDead || !isRanged) return;

            float distSq = math.distancesq(MonstersCurrPos[index], PlayerPos);

            if(m.AtkCooldownTimer > 0f)
            {
                m.AtkCooldownTimer -= DeltaTime;
            }

            if(m.AtkCooldownTimer <= 0f && distSq > 0.0001f && distSq <= m.AtkRange * m.AtkRange)
            {
                m.AtkCooldownTimer = m.AtkCooldown;

                ShootRequests.Enqueue(new ShootRequest
                {
                    Type = m.Type == MonsterType.Archer_Red ? ProjectileType.EnemyArrow : ProjectileType.EnemyTNT,
                    Origin = MonstersCurrPos[index],
                    Target = PlayerPos,
                    Damage = m.Damage
                });
            }

            Monsters[index] = m;
        }    
    }
}
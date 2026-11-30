using Data;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Jobs
{
    /// <summary>
    /// 怪物贴身碰撞玩家判定 Job
    /// </summary>
    [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Standard)]
    public struct MonsterHitPlayerJob : IJobParallelFor
    {
        [ReadOnly]public float2 PlayerPosition;
        [ReadOnly]public float PlayerCollisionRadius;
        [ReadOnly]public NativeArray<float2> MonstersCurrPos;
        [ReadOnly]public NativeArray<MonsterData> Monsters;

        public NativeQueue<PlayerDamageRequest>.ParallelWriter PlayerDamgeRequests;

        public void Execute(int index)
        {
            MonsterData m = Monsters[index];
            if(m.IsDead) return;

            // 位移硬约束会将怪物挡在两半径之和外侧，额外留出 0.15 接触判定裕量确保贴身伤害可靠触发
            float attackReach = m.CollisionRadius + PlayerCollisionRadius + 0.15f;

            if(math.distancesq(MonstersCurrPos[index], PlayerPosition) <= attackReach * attackReach)
            {
                PlayerDamgeRequests.Enqueue(new PlayerDamageRequest{Damage = m.Damage});
            }
        }
    }
}
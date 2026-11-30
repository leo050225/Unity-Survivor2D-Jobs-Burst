using Data;
using Tools;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Jobs
{
    /// <summary>
    /// 投掷物位移、生命周期衰减与九宫格命中判定 Job
    /// </summary>
    [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Standard)]
    public struct ProjectileSimulationJob : IJobParallelFor
    {
        [ReadOnly]public float DeltaTime;
        [ReadOnly]public float2 PlayerPos;
        [ReadOnly]public float PlayerRadius;
        [ReadOnly]public NativeArray<MonsterData> Monsters;
        [ReadOnly]public NativeArray<float2> MonstersCurrPos;
        [ReadOnly]public NativeParallelMultiHashMap<uint, int> SpatialMap;

        public NativeArray<ProjectileData> Projectiles;

        public NativeQueue<MonsterHitRequest>.ParallelWriter MonsterHitRequest;
        public NativeQueue<PlayerDamageRequest>.ParallelWriter PlayerDamageRequests;

        public void Execute(int index)
        {
            ProjectileData p = Projectiles[index];
            if(!p.isActive) return;
            
            p.RemainingLife -= DeltaTime;
            if(p.RemainingLife <= 0f)
            {
                p.isActive = false;
                Projectiles[index] = p;
                return;
            }

            p.Position += p.Direction *(p.Speed * DeltaTime);

            if(p.Type == ProjectileType.PlayerBullet)
            {
                int2 cell = SpatialHashUtils.GetCellCoord(p.Position);
                int lastHitIndex = -1;

                for(int x = -1; x<=1; x++)
                {
                    for(int y = -1; y<=1; y++)
                    {
                        uint hash = SpatialHashUtils.HashCoord(cell.x + x, cell.y + y);

                        if(!SpatialMap.TryGetFirstValue(hash, out int otherIdx, out var iterator)) continue;
                        
                        do
                        {
                            if(lastHitIndex == otherIdx) continue;

                            MonsterData m = Monsters[otherIdx];
                            if(m.IsDead) continue;

                            float combinR = p.Radius + m.CollisionRadius;
                            if(math.distancesq(p.Position, MonstersCurrPos[otherIdx]) <= combinR * combinR)
                            {
                                lastHitIndex = otherIdx;

                                MonsterHitRequest.Enqueue(new MonsterHitRequest
                                {
                                    MonsterIndex = otherIdx,
                                    Damage = p.Damage,
                                    KnockbackVelocity = p.Direction * p.KnockbackValue,
                                    KnockbackTimer = p.KnockbackTime,
                                });

                                --p.Penetration;
                                if(p.Penetration <= 0)
                                {
                                    p.isActive = false;
                                    Projectiles[index] = p;
                                    return;
                                }
                            }
                        }while(SpatialMap.TryGetNextValue(out otherIdx, ref iterator));
                    }
                }
            }
            else if(p.Type == ProjectileType.EnemyArrow || p.Type == ProjectileType.EnemyTNT)
            {
                float combinR = p.Radius + PlayerRadius;

                if(math.distancesq(p.Position, PlayerPos) <= combinR * combinR)
                {
                    PlayerDamageRequests.Enqueue(new PlayerDamageRequest{Damage = p.Damage});
                    p.isActive = false;
                    Projectiles[index] = p;
                    return;
                }
            }
            
            Projectiles[index] = p;
        }
    }
}
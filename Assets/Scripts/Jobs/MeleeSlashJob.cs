using Data;
using Tools;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;


namespace Jobs
{
    /// <summary>
    /// 玩家近战挥砍范围判定 Job 基于空间哈希九宫格筛选命中目标并施加径向击退
    /// </summary>
    [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Standard)]
    public struct MeleeSlashJob : IJob
    {
        public NativeQueue<MeleeSlashRequest> request;

        [ReadOnly] public NativeArray<float2> MonsterPos;
        [ReadOnly] public NativeArray<MonsterData> Monsters;
        [ReadOnly] public NativeParallelMultiHashMap<uint,int> SpatiaMap;

        public NativeQueue<MonsterHitRequest> monsterHitRequests;

        public void Execute()
        {
            while(request.TryDequeue(out var req))
            {
                float2 centerPos = req.CenterPos;
                int2 cell = SpatialHashUtils.GetCellCoord(centerPos);

                for(int x = -1; x<=1; x++)
                {
                    for(int y = -1; y<=1; y++)
                    {
                        uint hash = SpatialHashUtils.HashCoord(cell.x + x, cell.y + y);
                        if (!SpatiaMap.TryGetFirstValue(hash, out int otherIdx, out var iterator)) continue;
                        do
                        {
                            MonsterData m = Monsters[otherIdx];
                            if(m.IsDead) continue;

                            float2 mPos = MonsterPos[otherIdx];
                            float combinedR = req.Radius + m.CollisionRadius;

                            if(math.distancesq(centerPos, mPos) <= combinedR * combinedR)
                            {
                                float2 diff = mPos - centerPos;
                                float sqrDist = math.lengthsq(diff);
                                float2 knoeckDir = sqrDist > 0.0001f ? diff * math.rsqrt(sqrDist) : new float2(0f, 1f);

                                monsterHitRequests.Enqueue(new MonsterHitRequest
                                {
                                    MonsterIndex = otherIdx,
                                    Damage = req.Damage,
                                    KnockbackVelocity = knoeckDir * req.KnockbackPower,
                                    KnockbackTimer = req.KnockbackDuration
                                });
                            }
                        }while(SpatiaMap.TryGetNextValue(out otherIdx, ref iterator));
                    }
                }
            }
        }
    }
}
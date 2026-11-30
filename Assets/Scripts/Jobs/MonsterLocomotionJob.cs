using Data;
using Tools;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Jobs
{
    /// <summary>
    /// 怪物位移、群体排斥力与受击击退衰减 Job
    /// </summary>
    [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Standard)]
    public struct MonsterLocomotionJob : IJobParallelFor
    {
        [ReadOnly]public float DeltaTime;
        [ReadOnly]public float2 PlayerPos;
        [ReadOnly] public float PlayerRadius;
        [ReadOnly]public NativeArray<float2> MonstersCurrPos;
        [ReadOnly]public NativeParallelMultiHashMap<uint,int> SpatialMap;
        
        // 解除 IJobParallelFor 的同 index 访问限制：允许只读邻居 Monsters[otherIndex]，仅写自身 Monsters[index]
        [NativeDisableParallelForRestriction]
        public NativeArray<MonsterData> Monsters;
        
        [WriteOnly]public NativeArray<float2> NextPositions;
        
        public void Execute(int index)
        {
            MonsterData m = Monsters[index];
            float2 mCurrPos = MonstersCurrPos[index];

            if(m.IsDead)
            {
                NextPositions[index] = mCurrPos;
                return;
            }

            float2 toPlayer = PlayerPos - mCurrPos;
            float2 dir = float2.zero;
            float distSq = math.lengthsq(toPlayer);
            float dist = 0f;

            if(distSq > 0.0001f)
            {
                float invDist = math.rsqrt(distSq);
                dist = distSq * invDist;
                dir = toPlayer * invDist;
            }  

            // 九宫格内累加邻近怪物的分离排斥力，避免实体互相重叠
            float2 separation = float2.zero;
            int2 cell = SpatialHashUtils.GetCellCoord(mCurrPos);
            int count = 0;

            for(int x = -1; x<=1; ++x)
            {
                for(int y = -1; y<=1; ++y)
                {
                    uint neighborHash = SpatialHashUtils.HashCoord(cell.x + x, cell.y + y);

                    if(!SpatialMap.TryGetFirstValue(neighborHash, out int otherIndex, out var iterator)) continue;
                    
                    do
                    {
                        if(otherIndex != index)
                        {
                            if(Monsters[otherIndex].IsDead) continue;

                            float2 diff = mCurrPos - MonstersCurrPos[otherIndex];
                            float neighborDistSq = math.lengthsq(diff);
                            float minDist = m.CollisionRadius * 2f;
                            
                            if(neighborDistSq > 0.0001f && neighborDistSq < minDist * minDist)
                            {
                                float invD = math.rsqrt(neighborDistSq);
                                float penetration = minDist - (neighborDistSq * invD);
                                separation += diff * (invD * penetration);
                                ++count;
                            }
                        }
                    }while(SpatialMap.TryGetNextValue(out otherIndex, ref iterator));
                }
            }

            if(count > 0)
            {
                separation /= count;
            }

            float minPlayerDist = PlayerRadius + m.CollisionRadius;
            float2 moveStep = float2.zero;
            
            if(m.KnockbackTimer > 0f)
            {
                // 受击击退状态：以 saturate 钳制阻尼插值系数，防止长帧导致速度反向过冲
                moveStep += m.KnockbackVelocity * DeltaTime;
                m.KnockbackTimer -= DeltaTime;
                m.KnockbackVelocity = math.lerp(m.KnockbackVelocity, float2.zero, math.saturate(DeltaTime * 8.0f));
            }
            else
            {
                bool isRanged = m.Type == MonsterType.Archer_Red || m.Type == MonsterType.TNT_Yellow;

                if(!isRanged)
                {
                    // 近战怪贴到玩家外圈后仅保留怪物间排斥力，自然散开形成包围圈
                    if(dist > minPlayerDist)
                    {
                        moveStep += (dir * m.MoveSpeed + separation * 2.5f) * DeltaTime;
                    }
                    else
                    {
                        // 远程怪进入射程后停步，仅靠排斥力微调站位
                        moveStep += separation * 2.5f * DeltaTime;
                    }                    
                }
                else if(dist > m.AtkRange)
                {
                    moveStep += (dir * m.MoveSpeed + separation * 2.5f) * DeltaTime;
                }
                else
                {
                    // 射程內的遠程怪：僅靠排斥力分散，維持站位
                    moveStep += separation * 1.5f * DeltaTime;
                }
            }

            // 防穿透硬约束：限制怪物不可挤入玩家碰撞半径内
            float2 nextPos = mCurrPos + moveStep;
            float2 fromPlayer = nextPos - PlayerPos;
            float nextDistSq = math.lengthsq(fromPlayer);

            if(nextDistSq < minPlayerDist * minPlayerDist)
            {
                float2 pushDir = nextDistSq > 0.0001f ? fromPlayer * math.rsqrt(nextDistSq) : new float2(1f, 0f);
                nextPos = PlayerPos + pushDir * minPlayerDist;
            }

            Monsters[index] = m;
            NextPositions[index] = nextPos;
        }
    }
}
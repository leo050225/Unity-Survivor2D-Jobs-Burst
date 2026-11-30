using Data;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Jobs
{
    /// <summary>
    /// 经验水晶拾取判定与磁吸加速位移 Job
    /// </summary>
    [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Standard)]
    public struct GemSimulationJob : IJobParallelFor
    {
        [ReadOnly] public float DeltaTime;
        [ReadOnly] public float2 PlayerPosition;
        [ReadOnly] public float PickRadius;

        public NativeArray<GemData> Gems;

        public NativeQueue<int>.ParallelWriter MagnetizedQueue;
        public NativeQueue<int>.ParallelWriter CollectedQueue;

        public void Execute(int index)
        {
            GemData gem = Gems[index];
            if(!gem.IsActive) return;

            float2 toPlayer = PlayerPosition - gem.Position;
            float distSq = math.lengthsq(toPlayer);

            // 未磁吸状态：仅做半径平方过滤，零位移计算开销
            if(!gem.IsMagnetized)
            {
                if(distSq <= PickRadius * PickRadius)
                {
                    gem.IsMagnetized = true;
                    gem.Velocity = float2.zero;
                    Gems[index] = gem;
                    MagnetizedQueue.Enqueue(index);
                }
                return;
            }

            // 先拦截近距离吸收，既完成拾取又避免后续 math.rsqrt(0) 产生 NaN
            const float collextRadiusSq = 0.45f * 0.45f;
            if(distSq <= collextRadiusSq)
            {
                CollectGem(index, ref gem);
                return;
            }

            float2 dir = toPlayer * math.rsqrt(distSq);

            // 累加标量速率并通过方向插值保留轻微甩尾手感
            float currSpeed = math.lengthsq(gem.Velocity);
            float nextSpeed = math.min(currSpeed + 35f * DeltaTime, 25f);
            gem.Velocity = math.lerp(gem.Velocity, dir * nextSpeed, math.saturate(DeltaTime * 18.0f));

            float2 step = gem.Velocity * DeltaTime;

            // 防高速穿透：单帧步长超过剩余距离时直接判定吸收
            if(math.lengthsq(step) >= distSq)
            {
                CollectGem(index, ref gem);
                return;
            }

            gem.Position += step;
            Gems[index] = gem;
        }

        private void CollectGem(int index, ref GemData gem)
        {
            gem.Position = PlayerPosition;
            gem.IsActive = false;
            gem.IsMagnetized = false;
            gem.Velocity = float2.zero;
            Gems[index] = gem;
            CollectedQueue.Enqueue(index);
        }
    }
}
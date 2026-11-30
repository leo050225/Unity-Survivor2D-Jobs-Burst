using Data;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Jobs
{
    public enum VisibilityState : byte
    {
        Inside = 0,     // 位于内层边界内，需要显示外壳
        Hysteresis = 1, // 位于内外边界之间的迟滞缓冲区，保持原状态防抖动
        FarOutSide = 2, // 超出外层边界或已死亡，回收外壳
    }

    /// <summary>
    /// 相机视锥双边界迟滞检测 Job 表现层对象池借还
    /// </summary>
    [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Standard)]
    public struct MonsterVisibilityJob : IJobParallelFor
    {
        [ReadOnly] public float2 camPos;
        [ReadOnly] public float innerBoundX;
        [ReadOnly] public float innerBoundY;
        [ReadOnly] public float outerBoundX;
        [ReadOnly] public float outerBoundY;

        [ReadOnly] public NativeArray<float2> MonstersPos;
        [ReadOnly] public NativeArray<MonsterData> Monsters;

        [WriteOnly] public NativeArray<VisibilityState> VisibilityRes;

        public void Execute(int index)
        {
            if(Monsters[index].IsDead)
            {
                VisibilityRes[index] = VisibilityState.FarOutSide;
                return;
            }

            float2 pos = MonstersPos[index];
            float dx = math.abs(camPos.x - pos.x);
            float dy = math.abs(camPos.y - pos.y);
            
            if(dx < innerBoundX && dy < innerBoundY)
            {
                VisibilityRes[index] = VisibilityState.Inside;
            }
            else if(dx > outerBoundX || dy > outerBoundY)
            {
                VisibilityRes[index] = VisibilityState.FarOutSide;
            }
            else
            {
                VisibilityRes[index] = VisibilityState.Hysteresis;
            }
        }
    }
}
using Data;
using Tools;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Jobs
{
    /// <summary>
    /// 空间哈希网格构建 Job
    /// </summary>
    [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Standard)]
    public struct BuildSpatialHashJob : IJobParallelFor
    {
        [ReadOnly]public NativeArray<float2> MonstersCurrPos;
        [ReadOnly]public NativeArray<MonsterData> Monsters;

        public NativeParallelMultiHashMap<uint,int>.ParallelWriter SpatialMap;

        public void Execute(int index)
        {
            if(Monsters[index].IsDead) return;
            
            uint hash = SpatialHashUtils.Hash(MonstersCurrPos[index]);
            SpatialMap.Add(hash, index);
        }
    }
}
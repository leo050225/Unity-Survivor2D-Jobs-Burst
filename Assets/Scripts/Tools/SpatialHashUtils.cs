using System.Runtime.CompilerServices;
using Unity.Mathematics;

namespace Tools
{
    /// <summary>
    /// 均匀空间网格哈希工具 供 Burst Job高频分桶与九宫格邻域查询使用
    /// </summary>
    public static class SpatialHashUtils
    {
        public const float CellSize = 2.0f;
        public const float InvCellSize = 1.0f / CellSize;

        private const uint HashFactorX = 73856093u;
        private const uint HashFactorY = 19349663u;
        
        /// <summary>
        /// 将世界坐标直接映射为网格哈希值（Burst/JIT 下强制内联以消除高频调用开销
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint Hash(float2 position)
        {
            int2 coord = GetCellCoord(position);
            return HashCoord(coord.x, coord.y);
        }

        /// <summary>
        /// 将世界坐标换算为离散网格坐标
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 GetCellCoord(float2 position)
        {
            return new int2(
                (int)math.floor(position.x * InvCellSize),
                (int)math.floor(position.y * InvCellSize)
            );
        }
        
        /// <summary>
        /// 将离散网格坐标计算为无符号哈希键
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint HashCoord(int x, int y)
        {
            // 允许无符号乘法自然回绕，避免溢出检查影响性能
            unchecked
            {
                return ((uint)x * HashFactorX) ^ ((uint)y * HashFactorY);
            }
        }
    }
}
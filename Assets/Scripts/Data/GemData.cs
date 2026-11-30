using Unity.Mathematics;

namespace Data
{
    /// <summary>
    /// 经验水晶运行时数据结构
    /// </summary>
    public struct GemData
    {
        public float2 Position;
        public float2 Velocity;

        public float ExpValue;
        
        public int Tier; // 1: 蓝（常规掉落）, 2: 橙（单格聚合高阶水晶）
        public int Id;

        public bool IsMagnetized;
        public bool IsActive;
    }
}
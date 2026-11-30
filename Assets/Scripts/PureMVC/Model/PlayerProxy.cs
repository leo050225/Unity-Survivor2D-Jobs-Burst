using Player;
using PureMVC.Patterns.Proxy;

namespace PureMVC_APP.Model
{
    /// <summary>
    /// 玩家局内低频状态数据代理
    /// </summary>
    public class PlayerProxy : Proxy
    {
        public new const string NAME = "PlayerProxy";

        public int CurrentLevel {get; private set;} = 1;
        public int TotalKills {get; private set;} = 0;
        public float SurvivalTime{get; private set;} = 0f;
        // 队列化记录待选升级次数，支持拾取高阶水晶时单帧连升多级
        public int PendingLevelUps { get; private set; } = 0;
        public bool IsPaused { get; private set; } = false;

        public PlayerStats BoundStats {get; private set;}
        public PlayerAttackController BoundAttackController {get; private set;}

        public PlayerProxy(string proxyName, object data = null) : base(proxyName, data){}
        
        /// <summary>
        /// 绑定本局战斗实体组件
        /// </summary>
        public void BindCombatEntities(PlayerStats stats, PlayerAttackController controller)
        {
            BoundStats = stats;
            BoundAttackController = controller;
        }

        /// <summary>
        /// 解绑战斗实体引用，防止切换场景后持有已销毁对象的悬空引用
        /// </summary>
        public void UnbindCombatEntities()
        {
            BoundStats = null;
            BoundAttackController = null;
        }

        public void SetLevel(int level)
        {
            CurrentLevel = level;
        }

        public void AddPendingLevelUp()
        {
            PendingLevelUps++;
        }

        public void ConsumePendingLevelUp()
        {
            if(PendingLevelUps > 0)
            {
                PendingLevelUps--;
            }
        }

        /// <summary>
        /// 战斗结束时写入最终结算数据
        /// </summary>
        public void CommitBattleResult(int finalLevel, int totallKills, float survivalTime)
        {
            CurrentLevel = finalLevel;
            TotalKills = totallKills;
            SurvivalTime = survivalTime;
        }

        public void SetPaused(bool isPaused)
        {
            IsPaused = isPaused;
        }

        /// <summary>
        /// 重置单局状态数据
        /// </summary>
        public void InitData()
        {
            CurrentLevel = 1;
            TotalKills = 0;
            SurvivalTime = 0f;
            PendingLevelUps = 0;
            IsPaused = false;
        }
    }
}


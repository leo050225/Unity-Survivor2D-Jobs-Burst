using Core;
using Player;

namespace PureMVC_APP.View
{
    /// <summary>
    /// 战斗场景初始化上下文 结构体打包显式注入
    /// </summary>
    public struct BattleInitContext
    {
        public readonly BattleHUD_UI hudView;
        public readonly LevelUp_UI levelUp_UI;
        public readonly Pause_UI pause_UI;
        public readonly Death_UI death_UI;
        public readonly PlayerStats playerStats;
        public readonly PlayerAttackController controller;
        public readonly PlayerProgressionMgr playerProgressionMgr;
        public readonly TimeCombatDirector timeCombatDirector;

        public BattleInitContext(
            BattleHUD_UI battle,
            LevelUp_UI levelUp,
            Pause_UI pause_UI,
            Death_UI death_UI,
            PlayerStats stats,
            PlayerAttackController contro,
            PlayerProgressionMgr progressionMgr,
            TimeCombatDirector timeCombat
        )
        {
            hudView = battle;
            levelUp_UI = levelUp;
            this.pause_UI = pause_UI;
            this.death_UI = death_UI;
            playerStats = stats;
            controller = contro;
            playerProgressionMgr = progressionMgr;
            timeCombatDirector = timeCombat;
        }
    }
}
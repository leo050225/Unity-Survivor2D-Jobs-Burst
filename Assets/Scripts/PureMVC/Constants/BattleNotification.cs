namespace PureMVC_APP.Constsnts
{
    /// <summary>
    /// 局内战斗 PureMVC 通知常量定义（仅承载低频流程与 UI 状态流转）
    /// </summary>
    public class BattleNotification
    {
        // 系统与流程控制
        public const string INIT_BATTLE = "BattleNotification.InitBattle";
        public const string BATTLE_START = "BattleNotification.BattleStart";
        public const string BATTLE_OVER = "BattleNotification.BattleOver";

        // 玩家低频状态事件
        public const string PLAYER_LEVEL_UP = "BattleNotification.PlayerLevelUpdate";
        public const string PLAYER_DIE = "BattleNotification.PlayerDIE";


        // 升级三选一流程
        public const string OPEN_LEVEL_UP_UI = "BattleNotification.OpenLevelUpUi";
        public const string CLOSE_LEVEL_UP_UI = "BattleNotification.ClostLevelUpUi";
        public const string SELECT_LEVEL_UP_OPTION = "SelectLevelUpOption";

        // 暂停菜单控制
        public const string TOGGLE_PAUSE = "BattleNotification.TogglePause";
        public const string OPEN_PAUSE_UI = "BattleNotification.OpenPauseUi";
        public const string CLOSE_PAUSE_UI = "BattleNotification.ClosePauseUi";
        public const string RESUME_GAME = "BattleNotification.ResumeGame";
        public const string RETURN_TO_HOME = "BattleNotification.RetuenToHome";

        // 死亡结算流程
        public const string OPEN_DEATH_UI = "BattleNotification.OpenDeathUi";
        public const string RESTART_BATTLE = "BattleNotification.RestartBattle";
    }
}
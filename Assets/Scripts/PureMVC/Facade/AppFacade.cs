using PureMVC.Patterns.Facade;
using PureMVC_APP.Constsnts;
using PureMVC_APP.Controller;

namespace PureMVC_APP
{   
    /// <summary>
    /// 全局 PureMVC 单例中枢
    /// </summary>
    public class AppFacade : Facade
    {
        public static AppFacade Instance => GetInstance(() => new AppFacade()) as AppFacade;

        protected override void InitializeController()
        {
            base.InitializeController();

            // 主界面与全局设置流程
            RegisterCommand(StartNotification.INIT_HOME, () => new InitHomeCommand());
            RegisterCommand(StartNotification.START_GAME, () => new StartGameCommand());
            RegisterCommand(StartNotification.QUIT_GAME, () => new QuitGameCommand());

            // 局内战斗初始化与升级选卡流程
            RegisterCommand(BattleNotification.INIT_BATTLE, () => new InitBattleCommand());
            RegisterCommand(BattleNotification.PLAYER_LEVEL_UP, () => new PlayerLevelUpCommand());
            RegisterCommand(BattleNotification.SELECT_LEVEL_UP_OPTION, () => new SelectLevelUpOptionCommand());

            // 局内暂停菜单控制
            RegisterCommand(BattleNotification.TOGGLE_PAUSE, () => new TogglePauseCommand());
            RegisterCommand(BattleNotification.RESUME_GAME, () => new ResumeGameCommand());
            RegisterCommand(BattleNotification.RETURN_TO_HOME, () => new ReturnToHomeCommand());

            // 玩家死亡与重新开始流程
            RegisterCommand(BattleNotification.PLAYER_DIE, () => new PlayerDieCommand());
            RegisterCommand(BattleNotification.RESTART_BATTLE, () => new RestartBattleCommand());
        }

        /// <summary>
        /// 启动主界面流程并注入场景初始化上下文
        /// </summary>
        public void StartGame(object context)
        {
            SendNotification(StartNotification.INIT_HOME, context);
        }

        /// <summary>
        /// 启动局内战斗流程并注入战斗初始化上下文
        /// </summary>
        public void StartBattle(object context)
        {
            SendNotification(BattleNotification.INIT_BATTLE, context);
        }
    }
}
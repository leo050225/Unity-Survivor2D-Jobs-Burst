using PureMVC.Patterns.Command;
using PureMVC.Interfaces;
using PureMVC_APP.Model;
using PureMVC_APP.View;
using PureMVC_APP.Constsnts;
using UnityEngine;

namespace PureMVC_APP.Controller
{
    /// <summary>
    /// 战斗场景初始化指令（接收显式注入的上下文，装配 Proxy 与各 UI Mediator）
    /// </summary>
    public class InitBattleCommand : SimpleCommand
    {
        public override void Execute(INotification notification)
        {   
            if(notification.Body is not BattleInitContext context) return;

            // 确保时间流速
            Time.timeScale = 1f;

            // 1. 初始化并绑定玩家数据代理
            var playerProxy = Facade.RetrieveProxy(PlayerProxy.NAME) as PlayerProxy;
            if(playerProxy == null)
            {
                playerProxy = new PlayerProxy(PlayerProxy.NAME);
                Facade.RegisterProxy(playerProxy);
            }
            playerProxy.InitData();
            playerProxy.BindCombatEntities(context.playerStats, context.controller);

            // 2. 注册战斗 HUD 视图中介
            if(context.hudView != null)
            {
                var hudMediator = Facade.RetrieveMediator(BattleHUDMediator.NAME) as BattleHUDMediator;
                if(hudMediator == null)
                {
                    hudMediator = new BattleHUDMediator(BattleHUDMediator.NAME, context.hudView);
                    Facade.RegisterMediator(hudMediator);
                }
                hudMediator.BindEntity(context.playerStats, context.playerProgressionMgr, context.timeCombatDirector);
            }
            
            // 3. 注册升级三选一面板中介
            if(context.levelUp_UI != null)
            {
                context.levelUp_UI.Hide();

                var levelUpMediator = Facade.RetrieveMediator(LevelUpMediator.NAME);
                if(levelUpMediator == null)
                {
                    levelUpMediator = new LevelUpMediator(LevelUpMediator.NAME, context.levelUp_UI);
                    Facade.RegisterMediator(levelUpMediator);
                }
            }

            // 4. 注册暂停菜单中介
            if (context.pause_UI != null)
            {
                context.pause_UI.Hide();

                var pauseMediator = Facade.RetrieveMediator(PauseMediator.NAME);
                if (pauseMediator == null)
                {
                    pauseMediator = new PauseMediator(PauseMediator.NAME, context.pause_UI);
                    Facade.RegisterMediator(pauseMediator);
                }
            }

            // 5. 注册死亡结算面板中介
            if (context.death_UI != null)
            {
                context.death_UI.Hide();

                var deathMediator = Facade.RetrieveMediator(DeathMediator.NAME);
                if (deathMediator == null)
                {
                    deathMediator = new DeathMediator(DeathMediator.NAME, context.death_UI);
                    Facade.RegisterMediator(deathMediator);
                }
            }

            SendNotification(BattleNotification.BATTLE_START);
        }
    }
}
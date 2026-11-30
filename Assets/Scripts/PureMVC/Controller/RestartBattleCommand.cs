using PureMVC.Interfaces;
using PureMVC.Patterns.Command;
using PureMVC_APP.Model;
using PureMVC_APP.View;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PureMVC_APP.Controller
{
    /// <summary>
    /// 死亡后重新开始当前战斗场景指令
    /// </summary>
    public class RestartBattleCommand : SimpleCommand
    {
        public override void Execute(INotification notification)
        {
            if (Facade.RetrieveMediator(DeathMediator.NAME) is DeathMediator deathMediator &&
                deathMediator.ViewComponent is Death_UI deathUI)
            {
                deathUI.SetButtonInteractable(false);
            }

            var playerProxy = Facade.RetrieveProxy(PlayerProxy.NAME) as PlayerProxy;
            playerProxy?.SetPaused(false);

            Time.timeScale = 1f;

            // 重载当前战斗场景，自动触发 BattleEntry.OnDestroy 清理旧 Mediator 并重新初始化
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
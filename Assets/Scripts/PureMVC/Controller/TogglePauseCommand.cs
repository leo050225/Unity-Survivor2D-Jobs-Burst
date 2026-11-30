using PureMVC.Interfaces;
using PureMVC.Patterns.Command;
using PureMVC_APP.Constsnts;
using PureMVC_APP.Model;
using UnityEngine;

namespace PureMVC_APP.Controller
{   
    /// <summary>
    /// 切换战斗暂停状态指令
    /// </summary>
    public class TogglePauseCommand : SimpleCommand
    {
        public override void Execute(INotification notification)
        {
            var playerProxy = Facade.RetrieveProxy(PlayerProxy.NAME) as PlayerProxy;
            if(playerProxy == null) return;

            // 升级选卡或角色死亡期间禁止唤起暂停菜单，避免弹窗与时间流速冲突
            if(playerProxy.PendingLevelUps > 0) return;
            if(playerProxy.BoundStats != null && playerProxy.BoundStats.IsDead) return;
        
            if(playerProxy.IsPaused)
            {
                SendNotification(BattleNotification.RESUME_GAME);
            }
            else
            {
                playerProxy.SetPaused(true);
                Time.timeScale = 0f;
                SendNotification(BattleNotification.OPEN_PAUSE_UI);
            }
        }
    }
}
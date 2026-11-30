using PureMVC.Interfaces;
using PureMVC.Patterns.Command;
using PureMVC_APP.Constsnts;
using PureMVC_APP.Model;
using UnityEngine;

namespace PureMVC_APP.Controller
{
    /// <summary>
    /// 玩家升级指令（累加待选升级次数、冻结时间流速并唤起升级选卡面板）
    /// </summary>
    public class PlayerLevelUpCommand : SimpleCommand
    {
        public override void Execute(INotification notification)
        {
            if(notification.Body is not int newLevel) return;

            var playerProxy = Facade.RetrieveProxy(PlayerProxy.NAME) as PlayerProxy;
            if(playerProxy != null)
            {
                playerProxy.SetLevel(newLevel);
                playerProxy.AddPendingLevelUp();
            }

            Time.timeScale = 0f;
            SendNotification(BattleNotification.OPEN_LEVEL_UP_UI);
        }
    }
}
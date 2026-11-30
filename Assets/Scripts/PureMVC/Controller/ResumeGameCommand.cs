using PureMVC.Interfaces;
using PureMVC.Patterns.Command;
using PureMVC_APP.Constsnts;
using PureMVC_APP.Model;
using UnityEngine;

namespace PureMVC_APP.Controller
{
    /// <summary>
    /// 恢复战斗运行指令
    /// </summary>
    public class ResumeGameCommand : SimpleCommand
    {
        public override void Execute(INotification notification)
        {
            var playerProxy = Facade.RetrieveProxy(PlayerProxy.NAME) as PlayerProxy;
            playerProxy?.SetPaused(false);

            SendNotification(BattleNotification.CLOSE_PAUSE_UI);

            // 仅在没有待处理升级选卡时恢复时间流速，防止误解冻升级暂停状态
            if (playerProxy == null || playerProxy.PendingLevelUps == 0)
            {
                Time.timeScale = 1f;
            }
        }
    }
}
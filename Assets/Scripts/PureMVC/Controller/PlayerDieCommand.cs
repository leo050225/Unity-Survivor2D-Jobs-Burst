using PureMVC.Interfaces;
using PureMVC.Patterns.Command;
using PureMVC_APP.Constsnts;
using PureMVC_APP.Model;
using UnityEngine;

namespace PureMVC_APP.Controller
{
    /// <summary>
    /// 玩家死亡流程指令（关闭其他弹窗、冻结时间并唤起死亡面板）
    /// </summary>
    public class PlayerDieCommand : SimpleCommand
    {
        public override void Execute(INotification notification)
        {
            float survivalTime = notification.Body is float time ? time : 0f;
            
            var playerProxy = Facade.RetrieveProxy(PlayerProxy.NAME) as PlayerProxy;
            if (playerProxy != null)
            {
                playerProxy.SetPaused(false);
                playerProxy.CommitBattleResult(playerProxy.CurrentLevel, playerProxy.TotalKills, survivalTime);
            }

            // 防止死亡瞬间恰好与暂停或升级面板重叠
            SendNotification(BattleNotification.CLOSE_PAUSE_UI);
            SendNotification(BattleNotification.CLOSE_LEVEL_UP_UI);

            Time.timeScale = 0f;
            SendNotification(BattleNotification.OPEN_DEATH_UI, survivalTime);
        }
    }
}
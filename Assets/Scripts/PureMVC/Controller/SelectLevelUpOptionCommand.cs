using Config;
using PureMVC.Interfaces;
using PureMVC.Patterns.Command;
using PureMVC_APP.Constsnts;
using PureMVC_APP.Model;
using UnityEngine;

namespace PureMVC_APP.Controller
{
    /// <summary>
    /// 结算升级选卡属性加成指令（支持连续跨级队列式选卡，全部选完后才恢复时间流速）
    /// </summary>
    public class SelectLevelUpOptionCommand : SimpleCommand
    {
        public override void Execute(INotification notification)
        {
            if(notification.Body is not LevelUpOptionType optionType) return;

            var playerProxy = Facade.RetrieveProxy(PlayerProxy.NAME) as PlayerProxy;
            if(playerProxy == null) return;

            LevelUpOptionConfig cfg = LevelUpConfigTable.Get(optionType);

            switch(optionType)
            {
                case LevelUpOptionType.Attack:
                    playerProxy.BoundStats?.AddDamage(cfg.Value);
                    break;
                case LevelUpOptionType.AttackSpeed:
                    playerProxy.BoundAttackController.AddAttackSpeed(cfg.Value);
                    break;
                case LevelUpOptionType.MaxHpAndHeal:
                    playerProxy.BoundStats.UpgradeMaxHpAndFullHeal(cfg.Value);
                    break;
                case LevelUpOptionType.MoveSpeed:
                    playerProxy.BoundStats.AddMoveSpeed(cfg.Value);
                    break;
                default:
                    Debug.LogWarning($"[SelectLevelUpOptionCommand] 未处理的升级选项类型: {optionType}");
                    break;
            }

            playerProxy.ConsumePendingLevelUp();

            if(playerProxy.PendingLevelUps > 0)
            {
                SendNotification(BattleNotification.OPEN_LEVEL_UP_UI);
            }
            else
            {
                SendNotification(BattleNotification.CLOSE_LEVEL_UP_UI);
                Time.timeScale = 1f;
            }
        }
    }
}
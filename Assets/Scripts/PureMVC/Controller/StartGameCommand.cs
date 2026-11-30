using PureMVC.Interfaces;
using PureMVC.Patterns.Command;
using PureMVC_APP.View;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PureMVC_APP.Controller
{
    /// <summary>
    /// 开始游戏指令（锁定主界面按钮防连点，恢复时间流速并切换至战斗场景）
    /// </summary>
    public class StartGameCommand : SimpleCommand
    {
        private const string BATTLE_SCENE_NAME = "BattleScene";

        public override void Execute(INotification notification)
        {
            if(Facade.RetrieveMediator(HomeUIMediator.NAME) is HomeUIMediator homeUIMediator &&
                homeUIMediator.ViewComponent is Home_UI homeview)
            {
                homeview.SetButtonInteractable(false);
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(BATTLE_SCENE_NAME);
        }
    }
}
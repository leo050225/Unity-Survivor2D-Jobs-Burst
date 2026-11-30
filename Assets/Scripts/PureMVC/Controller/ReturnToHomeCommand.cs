using PureMVC.Interfaces;
using PureMVC.Patterns.Command;
using PureMVC_APP.Model;
using PureMVC_APP.View;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PureMVC_APP.Controller
{
    /// <summary>
    /// 局内返回主界面指令
    /// </summary>
    public class ReturnToHomeCommand : SimpleCommand
    {
        private const string HOME_SCENE_NAME = "HomeScene";

        public override void Execute(INotification notification)
        {
            if(Facade.RetrieveMediator(PauseMediator.NAME) is PauseMediator pauseMediator &&
                pauseMediator.ViewComponent is Pause_UI pause_UI)
            {
                pause_UI.SetButtonInteractable(false);
            }

            if (Facade.RetrieveMediator(DeathMediator.NAME) is DeathMediator deathMediator &&
                deathMediator.ViewComponent is Death_UI death_UI)
            {
                death_UI.SetButtonInteractable(false);
            }

            var playerProxy = Facade.RetrieveProxy(PlayerProxy.NAME) as PlayerProxy;
            playerProxy?.SetPaused(false);

            Time.timeScale = 1f;
            SceneManager.LoadScene(HOME_SCENE_NAME);
        }
    }
}
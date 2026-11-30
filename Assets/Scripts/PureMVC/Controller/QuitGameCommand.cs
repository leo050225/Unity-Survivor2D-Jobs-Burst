using PureMVC.Interfaces;
using PureMVC.Patterns.Command;
using UnityEngine;

namespace PureMVC_APP.Controller
{
    /// <summary>
    /// 退出游戏指令
    /// </summary>
    public class QuitGameCommand : SimpleCommand
    {
        public override void Execute(INotification notification)
        {
# if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit(); 
#endif
        }
    }
}
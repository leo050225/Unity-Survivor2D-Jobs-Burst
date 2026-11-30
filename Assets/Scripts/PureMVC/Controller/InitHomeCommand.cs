using PureMVC.Interfaces;
using PureMVC.Patterns.Command;
using PureMVC_APP.View;

namespace PureMVC_APP.Controller
{
    /// <summary>
    /// 主界面初始化指令
    /// </summary>
    public class InitHomeCommand : SimpleCommand
    {
        public override void Execute(INotification notification)
        {
            if(notification.Body is not HomeInitContext context) return;

            if(Facade.HasMediator(HomeUIMediator.NAME))
            {
                Facade.RemoveMediator(HomeUIMediator.NAME);
            }

            if(context.home_UI != null)
            {
                Facade.RegisterMediator(new HomeUIMediator(HomeUIMediator.NAME, context.home_UI));
            }
        }
    }
}
using System;
using PureMVC.Patterns.Mediator;
using PureMVC_APP.Constsnts;

namespace PureMVC_APP.View
{
    /// <summary>
    /// 主界面视图中介
    /// </summary>
    public class HomeUIMediator : Mediator
    {
        public new const string NAME = "HomeUIMediator";

        private Home_UI _home_View;

        public HomeUIMediator(string mediatorName, object viewComponent = null) 
            : base(mediatorName, viewComponent)
        {
            _home_View = viewComponent as Home_UI;
        }

        public override string[] ListNotificationInterests()
        {
            return Array.Empty<String>();
        }

        public override void OnRegister()
        {
            base.OnRegister();
            BindView();
        }

        public override void OnRemove()
        {
            base.OnRemove();
            UnbindView();
            _home_View = null;
        }

        private void BindView()
        {
            if (_home_View == null) return;

            UnbindView();

            _home_View.OnStartClicked += HandleStartClicked;
            _home_View.OnSettingClicked += HandleSettingsClick;
            _home_View.OnQuitClisked += HandleQuitClick;
        }

        private void UnbindView()
        {
            if(_home_View == null) return;

            _home_View.OnStartClicked -= HandleStartClicked;
            _home_View.OnSettingClicked -= HandleSettingsClick;
            _home_View.OnQuitClisked -= HandleQuitClick;
        }

        private void HandleStartClicked() => SendNotification(StartNotification.START_GAME);
        private void HandleSettingsClick() => SendNotification(StartNotification.OPEN_SETTINGS);
        private void HandleQuitClick() => SendNotification(StartNotification.QUIT_GAME);
    }
}
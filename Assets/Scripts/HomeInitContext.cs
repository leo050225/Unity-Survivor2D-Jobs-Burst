namespace PureMVC_APP.View
{
    /// <summary>
    /// 主界面初始化上下文 结构体打包显式注入
    /// </summary> 
    public struct HomeInitContext
    {
        public readonly Home_UI home_UI;

        public HomeInitContext(Home_UI home)
        {
            home_UI = home;
        }
    }
}
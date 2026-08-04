
using System;
using System.Web.Http;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;

namespace ShowPanleApi
{
    // 注意: 有关启用 IIS6 或 IIS7 经典模式的说明，
    // 请访问 http://go.microsoft.com/?LinkId=9394801

    public class WebApiApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            //RouteTable.Routes.RouteExistingFiles = true;
            //Application.Add("userUnitId", "xxx");
            AreaRegistration.RegisterAllAreas();

            WebApiConfig.Register(GlobalConfiguration.Configuration);
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
            GlobalConfiguration.Configuration.Formatters.XmlFormatter.SupportedMediaTypes.Clear();
            InitApi();

        }
        void Application_Error(object sender, EventArgs e)
        {

        }

        private void InitApi()
        {
            //Log.Instance.LogDirectory = "D:\\ShowPanleApiLog\\";
            //Log.Instance.FileNamePrefix = "log";
            //Log.Instance.CurrentMsgType = MsgLevel.Infor;
            //Log.Instance.logFileSplit = LogFileSplit.Daily;
            //Log.Instance.MaxFileSize = 5;
            //Log.Instance.LogWrite("InitApi() finish", MsgLevel.Infor);
        }


        /// <summary>
        /// 当服务器完全关闭的时候
        /// </summary>
        private void engineClose()
        {
            //Log.Instance.LogWrite("服务器已关闭", MsgLevel.Infor);
        }
        /// <summary>
        /// 当服务器非正常原因断开的时候
        /// </summary>
        /// <param name="str"></param>
        private void engineLost(string str)
        {
            //Log.Instance.LogWrite("服务器异常断开，信息:" + str, MsgLevel.Infor);

        }
    }
}
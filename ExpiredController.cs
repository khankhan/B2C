using NLog;
using System;
using System.Web.Mvc;

namespace EAMHarness.Web.Controllers
{
    [OutputCache(NoStore = true, Duration = 0, VaryByParam = "*")]

    public class ExpiredController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        public ExpiredController()
        {
            RequirePortalId = false;
            WebTemplateCore.ShowSignOutLink = false;

            try
            {

                string appID = UserInstance.appID;
                if (!string.IsNullOrEmpty(appID))
                {
                    ApplicationSessionManager.Instance.appID = Resources.AppConf.ResourceManager.GetString(appID + "ID");
                    ApplicationSessionManager.Instance.appName = Resources.AppConf.ResourceManager.GetString(appID + "Name");
                    ApplicationSessionManager.Instance.appTanent = Resources.AppConf.ResourceManager.GetString(appID + "Tanent");
                    ApplicationSessionManager.Instance.appWelcomeMsg = Resources.AppConf.ResourceManager.GetString(appID + "Welcome");
                    ApplicationSessionManager.Instance.appAEM = Resources.AppConf.ResourceManager.GetString(appID + "AEM");
                    ApplicationSessionManager.Instance.appURL = Resources.AppConf.ResourceManager.GetString(appID + "URL");
                }

                this.WebTemplateCore.HeaderTitle = ApplicationSessionManager.Instance.appName;
                this.WebTemplateCore.ApplicationTitle.Text = ApplicationSessionManager.Instance.appName;

            }
            catch (Exception e)
            {
                Logger.Error($"ExpiredController.ExpiredController Exception: {e}");
            }
        }

        // GET: Expired_Expire
        public ActionResult Index()
        {
            return View();
        }
    }
}
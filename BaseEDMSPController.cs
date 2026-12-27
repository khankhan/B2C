using EAMHarness.Web;
using NLog;
using PBEDMSP.Web.EDMSP_API;
using System;
using System.Globalization;
using System.Net;
using System.Threading;
using System.Web;
using System.Web.Mvc;

namespace PBEDMSP.Web.Controllers
{

    //[EnableCors("AllowSpecificOrigin")]
    public class BaseEDMSPController : Controller
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        [HttpPost]
        public ActionResult Change(string culture)
        {

            // Validate input
            culture = CultureHelper.GetImplementedCulture(culture);


            // Save culture in a cookie
            HttpCookie cookie = Request.Cookies["lang"];
            if (cookie != null)
                cookie.Value = culture; // update cookie value
            else
            {
                cookie = new HttpCookie("lang");
                cookie.Value = culture;
                cookie.Expires = DateTime.Now.AddYears(1);
            }
            Response.Cookies.Add(cookie);
            // Modify current thread's cultures   
            var ci = new CultureInfo(culture);

            Thread.CurrentThread.CurrentCulture = ci;
            Thread.CurrentThread.CurrentUICulture = ci;

            cookie = new HttpCookie("lang") { Value = culture };
            Response.Cookies.Add(cookie);

            return Content("");
        }

        // GET: Base
        protected override void ExecuteCore()
        {
            string cultureName;
            // Attempt to read the culture cookie from Request
            HttpCookie cultureCookie = Request.Cookies["lang"];
            if (cultureCookie != null)
                cultureName = cultureCookie.Value;
            else
                cultureName = Request.UserLanguages?[0]; // obtain it from HTTP header AcceptLanguages

            // Validate culture name
            cultureName = CultureHelper.GetImplementedCulture(cultureName); // This is safe


            // Modify current thread's cultures


            Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
            Thread.CurrentThread.CurrentUICulture = Thread.CurrentThread.CurrentCulture;

            base.ExecuteCore();
        }

        public string getAppID()
        {
            HttpCookie appIDCookie = Request.Cookies["ASP.NET_SessionIds"];
            string retValue = string.Empty;
            if (appIDCookie != null && appIDCookie.Value != null)
                retValue = appIDCookie.Value;

            return retValue;
        }

        public void setTemplate(string appID)
        {
            string htmlCode = string.Empty;
            try
            {
                if (!string.IsNullOrEmpty(appID))
                {
                    ApplicationSessionManager.Instance.appID = appID;
                }
                else
                {
                    ApplicationSessionManager.Instance.appID = getAppID();
                }

                string appName = ApplicationSessionManager.Instance.appID.ToUpper();
                ApplicationSessionManager.Instance.appID = Resources.AppConf.ResourceManager.GetString(appName + "ID");
                ApplicationSessionManager.Instance.appName = Resources.AppConf.ResourceManager.GetString(appName + "Name");
                ApplicationSessionManager.Instance.appTanent = Resources.AppConf.ResourceManager.GetString(appName + "Tanent");
                ApplicationSessionManager.Instance.appWelcomeMsg = Resources.AppConf.ResourceManager.GetString(appName + "Welcome");
                ApplicationSessionManager.Instance.appAEM = Resources.AppConf.ResourceManager.GetString(appName + "AEM");
                ApplicationSessionManager.Instance.appURL = Resources.AppConf.ResourceManager.GetString(appName + "URL");
                    


                using (WebClient client = new WebClient())
                {
                    htmlCode = client.DownloadString(Resources.AppConf.ResourceManager.GetString(appName + "WEB"));
                    ApplicationSessionManager.Instance.TemplateHTML = htmlCode;

                }

                int i = 0;
                try
                {
                    i = htmlCode.IndexOf("[content_goes_here]");
                    if (i <= 0)
                    {
                        i = htmlCode.IndexOf("[dynamic content goes here]");
                    }
                }
                catch
                {
                    i = htmlCode.IndexOf("[dynamic content goes here]");
                }


                string header = htmlCode.Substring(0, i);
                ViewBag.Header = header;

                string footer = htmlCode.Substring(i);

                ViewBag.Footer = footer;

                ApplicationSessionManager.Instance.TemplateHTMLFooter = footer;
                ApplicationSessionManager.Instance.TemplateHTMLHeader = header;

            }
            catch (Exception ex)
            {
                // Log the exception
                Logger.Error(ex, "Error in setTemplate");
            }
        }

    } // Class End
}
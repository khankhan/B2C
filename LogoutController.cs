using EAMHarness.Web.App_Start;
using EAMHarness.Web.Common;
using NLog;
using System;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace EAMHarness.Web.Controllers
{
    [OutputCache(NoStore = true, Duration = 0, VaryByParam = "*")]
    public class LogoutController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private static readonly string clientId = AppConfig.Instance.GetClientId();
        private static readonly string logoutEndpoint = AppConfig.Instance.GetLogoutEndpoint();
        private static string postLogoutRedirectUri = AppConfig.Instance.GetPostLogoutRedirectUri();
        public LogoutController()
        {
            RequirePortalId = false;

            WebTemplateCore.ShowSignOutLink = false;
        }

        // GET: Logout
        [HttpGet]
        public async Task<ActionResult> Index()
        {
            Logger.Info("LogoutController.Index called");
            string logoutuser = this.Request.QueryString["user"];
            Logger.Info($"LogoutController.Index called with user: {logoutuser}");
            Session["SkipFrontChannelLogout"] = true;
            HttpCookie cookie = Request.Cookies["lang"];
            Logger.Info($"LogoutController.Index called with lang cookie: {cookie?.Value}");
            Session.Clear();
            Session.Abandon();
            if (cookie != null)
                System.Threading.Thread.CurrentThread.CurrentUICulture = new CultureInfo(cookie?.Value ?? Constants.ENG);
            try
            {
                await SetTemplate(getAppID());
                this.WebTemplateCore.HeaderTitle = ApplicationSessionManager.Instance.appName;
                this.WebTemplateCore.ApplicationTitle.Text = ApplicationSessionManager.Instance.appName;
                ViewBag.Header = ApplicationSessionManager.Instance.TemplateHTMLHeader;
                ViewBag.Footer = ApplicationSessionManager.Instance.TemplateHTMLFooter;
            }
            catch (Exception e)
            {
                Logger.Error($"LogoutController.Index Exception: {e}");
                throw e;
            }
            // Redirect to index page which has language selection
            string logout_request = $"{logoutEndpoint}&clientId={clientId}&post_logout_redirect_uri={HttpUtility.UrlEncode(postLogoutRedirectUri)}&ui_locales={cookie?.Value??Constants.LANGENG.ToLower()}";

            if ((!String.IsNullOrEmpty(logoutuser)) && logoutuser.ToUpper().Equals("YES"))
            {
                RemoveCookiesExceptLang();
                return Redirect(logout_request);
            }
            else
                return View();
        }

        [HttpPost]
        [ActionName("Index")]
        public ActionResult Index_Post()
        {
            return RedirectToAction("Index", "Home");
        }
        public string getAppID()
        {
            HttpCookie appIDCookie = Request.Cookies["ASP.NET_SessionIds"];
            string retValue = string.Empty;
            if (appIDCookie != null && appIDCookie.Value != null)
                retValue = appIDCookie.Value;

            return retValue;
        }

        public async Task SetTemplate(string appID) // Fix return type to Task instead of Task<void>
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
                if (string.IsNullOrEmpty(appName))
                    ApplicationSessionManager.Instance.appID = appName = "CECI";
                ApplicationSessionManager.Instance.appID = Resources.AppConf.ResourceManager.GetString(appName + "ID");
                ApplicationSessionManager.Instance.appName = Resources.AppConf.ResourceManager.GetString(appName + "Name");
                ApplicationSessionManager.Instance.appTanent = Resources.AppConf.ResourceManager.GetString(appName + "Tanent");
                ApplicationSessionManager.Instance.appWelcomeMsg = Resources.AppConf.ResourceManager.GetString(appName + "Welcome");
                ApplicationSessionManager.Instance.appAEM = Resources.AppConf.ResourceManager.GetString(appName + "AEM");
                ApplicationSessionManager.Instance.appURL = Resources.AppConf.ResourceManager.GetString(appName + "URL");

                using (HttpClient client = new HttpClient())
                {
                    var htmlData = await client.GetByteArrayAsync(Resources.AppConf.ResourceManager.GetString(appName + "WEB"));
                    htmlCode = Encoding.UTF8.GetString(htmlData);
                }

                int i = 0;
                try
                {
                    htmlCode = htmlCode.Replace("FranÃ§ais", "Français");
                    i = htmlCode.IndexOf("[content_goes_here]");
                    if (i <= 0)
                    {
                        i = htmlCode.IndexOf("[dynamic content goes here]");
                    }
                }
                catch
                {
                    i = htmlCode.IndexOf("[content_goes_here]");
                }

                string header = htmlCode.Substring(0, i);
                ViewBag.Header = header.Replace("[content_goes_here]", "");

                string footer = htmlCode.Substring(i);

                ViewBag.Footer = footer.Replace("[content_goes_here[", "");
                ViewBag.Footer = ViewBag.Footer.Replace("[content_goes_here]", string.Empty).Replace("dÃ©lÃ©guÃ©s", "délégués").Replace("Ã©", "é").Replace("lâ€™aide", "l'aide").Replace("Ã", "à").Replace("Ã®", " î");

                ViewBag.Header = header.Replace("<p>[", string.Empty);
                ViewBag.Header = header.Replace("[content_goes_here]", string.Empty);

                ViewBag.Footer = footer;
                ViewBag.Footer = footer.Replace("[content_goes_here]", string.Empty);
                ViewBag.Footer = ViewBag.Footer.Replace("[content_goes_here]", string.Empty).Replace("dÃ©lÃ©guÃ©s", "délégués").Replace("Ã©", "é").Replace("lâ€™aide", "l'aide").Replace("Ã", "à").Replace("Ã®", " î");
                ViewBag.Footer = ViewBag.End = ViewBag.Footer.Replace("<p>[</p>", string.Empty);
                ViewBag.Footer = ViewBag.Footer.Replace("à®", "î");
                ViewBag.Footer = ViewBag.Footer.Replace("à€", "À");

                ApplicationSessionManager.Instance.TemplateHTMLFooter = footer.Replace("[content_goes_here]", "");
                ApplicationSessionManager.Instance.TemplateHTMLHeader = header;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"LogoutController.setTemplate Exception: {ex}", ex);
                throw new Exception("Error while setting template", ex);
            }
        }

        // Remove all cookies except 'lang'
        private void RemoveCookiesExceptLang()
        {
            foreach (string cookieKey in Request.Cookies.AllKeys)
            {
                if (!string.Equals(cookieKey, "lang", StringComparison.OrdinalIgnoreCase))
                {
                    // Clear cookie for current domain
                    var expiredCookie = new HttpCookie(cookieKey)
                    {
                        Expires = DateTime.Now.AddDays(-1),
                        Path = "/",
                        Domain = Request.Url.Host // Current domain
                    };
                    Response.Cookies.Add(expiredCookie);
                    Logger.Info($"Removed cookie : {cookieKey}, value: {expiredCookie.Value}, domain: {expiredCookie.Domain}, path: {expiredCookie.Path}, expiration: {expiredCookie.Expires} ");
                    // Also clear for parent domain (if subdomain)
                    if (Request.Url.Host.Contains("."))
                    {
                        var parentDomain = "." + string.Join(".", Request.Url.Host.Split('.').Skip(1));
                        var expiredParentCookie = new HttpCookie(cookieKey)
                        {
                            Expires = DateTime.Now.AddDays(-1),
                            Path = "/",
                            Domain = parentDomain
                        };
                        Response.Cookies.Add(expiredParentCookie);
                        Logger.Info($"Removed cookie including parent domain : {cookieKey}, value: {expiredParentCookie.Value}, domain: {expiredParentCookie.Domain}, path: {expiredParentCookie.Path}, expiration: {expiredParentCookie.Expires}");
                    }
                }
            }
        }
    } // class end
}
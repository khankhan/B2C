using EAMHarness.Web.App_Start;
using EAMHarness.Web.Common;
using Microsoft.AspNetCore.Cors;
using NLog;
using PBEDMSP.Web.Common;
using PBEDMSP.Web.EDMSP_API;
using PBEDMSP.Web.Filter;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace EAMHarness.Web.Controllers
{
    [EnableCors("AllowSpecificOrigin")]
    [SessionAuthorizedFilter]
    [OutputCache(NoStore = true, Duration = 0, VaryByParam = "*")]

    public class ProtectedZoneController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        public static string Locale { get; set; } = "en";
        private static readonly Client client = Client.Instance;
        private readonly string iss = AppConfig.Instance.GetIssuer();
        public string lang = string.Empty;

        public ProtectedZoneController()
        {
            this.RequirePortalId = false;

            WebTemplateCore.ShowSignOutLink = true;

            //Set session TimeOut
            //WebTemplateCore.SessionTimeout.Enabled = true;
            //WebTemplateCore.SessionTimeout.Inactivity = 3000;
            //WebTemplateCore.SessionTimeout.ReactionTime = 1000;
            //WebTemplateCore.SessionTimeout.Sessionalive = 44000;
            //WebTemplateCore.SessionTimeout.Logouturl = "./Logout";
            //WebTemplateCore.SessionTimeout.RefreshCallbackUrl = "#";
            //WebTemplateCore.SessionTimeout.RefreshOnClick = true;
            //WebTemplateCore.SessionTimeout.RefreshLimit = 120000;
            //WebTemplateCore.SessionTimeout.Method = "POST";
            //WebTemplateCore.SessionTimeout.AdditionalData = "";

            WebTemplateCore.LeavingSecureSiteWarning.Enabled = true;
            WebTemplateCore.LeavingSecureSiteWarning.Message = "Warning";
            WebTemplateCore.LeavingSecureSiteWarning.RedirectURL = "./";

            Logger.Info("ProtectedZoneController initialized");
        }

        public HttpResponseMessage Options()

        {

            return new HttpResponseMessage { StatusCode = HttpStatusCode.OK };

        }

        [HttpGet]
        public ActionResult Logout()
        {
            return RedirectToAction("Index", "Home");
        }

        // GET: ProtectedZone

        [ActionName("universal-landing")]
        public ActionResult universallanding()
        {
            return View();
        }

        [ActionName("elapro")]
        public ActionResult ElapRO()
        {
            return View();
        }

        [ActionName("elap")]
        public ActionResult Elap()
        {
            Dictionary<string, string> test = ServerCache.Instance.GeProjectConfig;
            return View();
        }
        public ActionResult Registration()
        {
            return View();
        }

        //  [EnableCors("AllowSpecificOrigin")]
        [HttpGet]
        public async Task<ActionResult> Index()
        {
            Logger.Info("ProtectedZone Index action called");
            try
            {
                HttpCookie cookies;
                try
                {
                    cookies = Request.Cookies["lang"];
                    if (cookies != null)
                    {
                        Logger.Debug("Language set from cookie: {0}", cookies.Value);
                    }
                }
                catch (Exception e)
                {
                    Logger.Warn(e, "Error reading language cookie");
                }

                ServerCache oServerCache = new ServerCache();

                try
                {
                    ViewData["server_name"] = iss;
                    Logger.Debug("Server name set: {0}", iss);

                    if (Session["error"] != null)
                    {
                        ViewData["error"] = Session["error"];
                        Logger.Warn("Session error found: {0}", Session["error"]);
                        Session["error"] = null;
                    }

                    string appID = "";
                    cookies = Request.Cookies["lang"];
                    string urlLang = Request.QueryString["lang"];

                    if (cookies == null)
                    {
                        Logger.Debug("No language cookie found, creating new one with default 'en'");
                        cookies = new HttpCookie("lang");
                        cookies.Value = Constants.ENG;
                        cookies.Expires = DateTime.Now.AddDays(1);
                        Response.Cookies.Add(cookies);
                    }

                    if (!string.IsNullOrEmpty(urlLang))
                    {
                        urlLang = urlLang.ToUpper();
                        Logger.Debug("URL language parameter found: {0}", urlLang);

                        if (LocaleUtils.AreLocalesEqual(urlLang, Constants.LANGENG))
                        {
                            cookies.Value = Constants.ENG;
                            Logger.Debug("Setting language to English");
                        }
                        else if (LocaleUtils.AreLocalesEqual(urlLang, Constants.LANGFRA))
                        {
                            cookies.Value = Constants.FRA;
                            Logger.Debug("Setting language to French");
                        }
                    }

                    if (cookies != null && cookies.Value != null)
                    {
                        Thread.CurrentThread.CurrentUICulture = new CultureInfo(cookies.Value);
                        Thread.CurrentThread.CurrentCulture = new CultureInfo(cookies.Value);
                        lang = cookies.Value;
                        Logger.Debug("Culture set to: {0}", cookies.Value);
                    }
                    else
                    {
                        Logger.Debug("No language set, defaulting to English");
                        System.Threading.Thread.CurrentThread.CurrentUICulture = new CultureInfo(Constants.ENG);
                    }

                    if (!string.IsNullOrEmpty(appID))
                    {
                        UserInstance.appID = appID;
                        Logger.Debug("AppID set to: {0}", appID);
                    }
                    else
                    {
                        HttpCookie appIDCookie = Request.Cookies["ASP.NET_SessionIds"];
                        if (appIDCookie != null && appIDCookie.Value != null)
                        {
                            UserInstance.appID = appIDCookie.Value;
                            Logger.Debug("AppID set from session cookie: {0}", appIDCookie.Value);
                        }
                        else
                        {
                            UserInstance.appID = appID = "CECI"; //default APP id
                            appID = "CECI";
                            Logger.Debug("No AppID found, using default: CECI");
                        }

                        using (HttpClient client = new HttpClient())
                        {
                            string appName = UserInstance.appID.ToUpper();
                            Logger.Debug("Loading template for app: {0}", appName);

                            var htmlData = await client.GetByteArrayAsync(new Uri(Resources.AppConf.ResourceManager.GetString(appName + "WEB")));
                            string htmlCode = Encoding.UTF8.GetString(htmlData);

                            int i = 0;
                            try
                            {
                                i = htmlCode.IndexOf("[content_goes_here]");
                                if (i <= 0)
                                {
                                    i = htmlCode.IndexOf("[dynamic content goes here]");
                                }
                                Logger.Debug("Template content marker found at position: {0}", i);
                            }
                            catch (Exception ex)
                            {
                                Logger.Error(ex, "Error finding content marker in template");
                                i = htmlCode.IndexOf("[dynamic content goes here]");
                            }

                            htmlCode = htmlCode.Replace("FranÃ§ais", "Français");
                            string header = htmlCode.Substring(0, i - 5);
                            ViewBag.Header = header;
                            ViewBag.Header = header.Replace("<p>[", string.Empty);
                            ViewBag.Header = header.Replace("[content_goes_here]", string.Empty);

                            string footer = htmlCode.Substring(i - 5);
                            ViewBag.Footer = footer.Replace("[content_goes_here]", string.Empty);
                        }
                    }

                    if (!string.IsNullOrEmpty(UserInstance.appID))
                    {
                        string appName = UserInstance.appID.ToUpper();
                        Logger.Debug("Processing application settings for: {0}", appName);

                        if (!string.IsNullOrEmpty(appName))
                        {
                            String appTanent = "NA";
                            ApplicationSessionManager.Instance.appID = Resources.AppConf.ResourceManager.GetString(appName + "ID");
                            ApplicationSessionManager.Instance.appName = Resources.AppConf.ResourceManager.GetString(appName + "Name");
                            ApplicationSessionManager.Instance.appTanent = Resources.AppConf.ResourceManager.GetString(appName + "Tanent");
                            ApplicationSessionManager.Instance.appWelcomeMsg = Resources.AppConf.ResourceManager.GetString(appName + "Welcome");
                            ApplicationSessionManager.Instance.appAEM = Resources.AppConf.ResourceManager.GetString(appName + "AEM");
                            ApplicationSessionManager.Instance.appTanent = Resources.AppConf.ResourceManager.GetString(appName + "URL");
                            appTanent = ApplicationSessionManager.Instance.appURL = Resources.AppConf.ResourceManager.GetString(appName + "URL");

                            Logger.Debug("Application settings loaded - ID: {0}, Name: {1}, Tenant: {2}", 
                                ApplicationSessionManager.Instance.appID,
                                ApplicationSessionManager.Instance.appName,
                                ApplicationSessionManager.Instance.appTanent);

                            if (!string.IsNullOrEmpty(appID))
                            {
                                cookies = new HttpCookie("ASP.NET_SessionIds", appID);
                                HttpCookie cookieapp = new HttpCookie("ASP.NET_SessionIdsapp", appTanent);

                                ViewBag.appTanent = appTanent;
                                ViewBag.appTanentURL = appName + "URL";

                                cookies.Expires = DateTime.Now.AddMinutes(120d);
                                Response.SetCookie(cookies);
                                Response.SetCookie(cookieapp);

                                cookieapp.Expires = DateTime.Now.AddMinutes(120d);

                                Logger.Debug("Session cookies set for app: {0}, tenant: {1}", appID, appTanent);

                                using (HttpClient client = new HttpClient())
                                {
                                    var htmlData = client.GetByteArrayAsync(new Uri(Resources.AppConf.ResourceManager.GetString(appName + "WEB"))).Result;
                                    string htmlCode = Encoding.UTF8.GetString(htmlData);
                                    int i = 0;
                                    try
                                    {
                                        htmlCode = htmlCode.Replace("FranÃ§ais", "Français");
                                        i = htmlCode.IndexOf("[content_goes_here]");
                                        if (i <= 0)
                                        {
                                            i = htmlCode.IndexOf("[dynamic content goes here]");
                                        }
                                        Logger.Debug("Template content marker found at position: {0}", i);
                                    }
                                    catch (Exception ex)
                                    {
                                        Logger.Error(ex, "Error finding content marker in template");
                                        i = htmlCode.IndexOf("[dynamic content goes here]");
                                    }

                                    string header = htmlCode.Substring(0, i - 5);
                                    ViewBag.Header = header;
                                    ViewBag.Start = header;

                                    string footer = htmlCode.Substring(i - 5);
                                    ViewBag.Footer = footer;
                                    ViewBag.Footer = ViewBag.Footer.Replace("[content_goes_here]", string.Empty);
                                    ViewBag.Footer = ViewBag.Footer.Replace("<p>[</p>", string.Empty);
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Error in ProtectedZone Index action");
                    throw;
                }

                Logger.Info("ProtectedZone Index action completed successfully");
                return View();
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Fatal error in ProtectedZone Index action");
                throw;
            }
        }

        [HttpPost]
        public ActionResult ResetSession(string reset)
        {
            Logger.Info("Session reset requested for ID: {0}", reset);
            try
            {
                var result = new
                {
                    ID = reset
                };
                Logger.Info("Session reset completed successfully");
                return Json(result);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error resetting session");
                throw;
            }
        }

        [HttpPost]
        [ActionName("Index")]
        public ActionResult Index_Post()
        {
            Logger.Info("ProtectedZone Index POST action called");
            try
            {
                HttpCookie cookies = Request.Cookies["lang"];
                if (cookies != null && cookies.Value != null)
                {
                    Thread.CurrentThread.CurrentUICulture = new CultureInfo(cookies.Value);
                    Logger.Debug("Culture set from cookie: {0}", cookies.Value);
                }
                else
                {
                    Logger.Debug("No language cookie found, redirecting to English protected zone");
                    return RedirectToRoute(nameof(Constants.EAMProtectedZone), new { lang = Constants.LANGENG, controller = "ProtectedZone" });
                }

                Logger.Info("ProtectedZone Index POST action completed successfully");
                return View();
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error in ProtectedZone Index POST action");
                throw;
            }
        }
    }
}

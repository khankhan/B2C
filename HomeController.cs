using EAMHarness.Web.App_Start;
using EAMHarness.Web.Common;
using Microsoft.AspNetCore.Cors;
using NLog;
using PBEDMSP.Web.Common;
using PBEDMSP.Web.EDMSP_API;
using System;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace EAMHarness.Web.Controllers
{
    [EnableCors("AllowSpecificOrigin")]
    [OutputCache(NoStore = true, Duration = 0, VaryByParam = "*")]
    public class HomeController : BaseController
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private static readonly Client client = Client.Instance;
        private readonly string iss = AppConfig.Instance.GetIssuer();
        public string lang = string.Empty;

        public HomeController()
        {
            RequirePortalId = false;
            WebTemplateCore.ShowSignOutLink = false;
            Logger.Info("HomeController initialized");
        }

        [HttpGet]
        public async Task<ActionResult> EdmapAsync()
        {
            Logger.Info("Edmap action called");
            try
            {
                HttpCookie cookie = Request.Cookies["lang"];

                if (cookie != null)
                {
                    Logger.Debug("Setting culture from cookie: {0}", cookie.Value);
                    System.Threading.Thread.CurrentThread.CurrentUICulture = new CultureInfo(cookie.Value);
                }
                else
                {
                    Logger.Debug("No culture cookie found, defaulting to en-CA");
                    System.Threading.Thread.CurrentThread.CurrentUICulture = new CultureInfo("en-CA");
                }

                using (HttpClient httpClient = new HttpClient())
                {
                    Logger.Debug("Downloading template data");
                    var htmlData = await httpClient.GetByteArrayAsync(new Uri(Resources.PB.cicetemp));
                    string htmlCode = Encoding.UTF8.GetString(htmlData);

                    int i = htmlCode.IndexOf("[dynamic content goes here]");
                    string header = htmlCode.Substring(0, i);
                    header = header.Replace("dynamic content goes here", Resources.PB.Hello);

                    ViewBag.Header = header;

                    string footer = htmlCode.Substring(i);

                    ViewBag.Footer = footer;
                }

                Logger.Info("Edmap action completed successfully");
                return View();
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error in Edmap action");
                throw;
            }
        }

        [HttpGet]
        public ActionResult accountVerify()
        {
            Logger.Info("Account verification page accessed");
            return View();
        }

        [HttpGet]
        public async Task<ActionResult> Index()
        {
            Logger.Info("Index action called");
            HttpCookie cookies;
            string templateURL = string.Empty;
            try
            {
                ViewData["server_name"] = iss;
                Logger.Debug("Server name set: {0}", iss);

                if (Session["error"] != null)
                {
                    ViewData["error"] = Session["error"];
                    Logger.Error("Session error found: {0}", Session["error"]);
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
                    cookies.Path = "/";
                    cookies.Expires = DateTime.Now.AddDays(1);
                    Response.Cookies.Add(cookies);
                }

                if (!string.IsNullOrEmpty(urlLang))
                {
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
                    cookies.Path = "/";
                    Response.SetCookie(cookies);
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

                ServerCache oServerCache = new ServerCache();

                if (!string.IsNullOrEmpty(appID))
                {
                    UserInstance.appID = appID;
                }
                else
                {
                    HttpCookie appIDCookie = Request.Cookies["ASP.NET_SessionIds"];
                    if (appIDCookie != null && appIDCookie.Value != null)
                    {
                        UserInstance.appID = appIDCookie.Value;
                    }
                    else
                    {
                        UserInstance.appID = appID = "CECI"; //default APP id
                        appID = "CECI";
                    }

                    using (HttpClient client = new HttpClient())
                    {
                        string appName = UserInstance.appID.ToUpper();
                        templateURL = Resources.AppConf.ResourceManager.GetString(appName + "WEB");
                        Logger.Debug("templateURL: {0}", templateURL);
                        var htmlData = await client.GetByteArrayAsync(new Uri(templateURL));
                        string htmlCode = Encoding.UTF8.GetString(htmlData);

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

                        htmlCode = htmlCode.Replace("FranÃ§ais", "Français");
                        string header = htmlCode.Substring(0, i - 5);
                        ViewBag.Header = header;
                        ViewBag.Header = header.Replace("<p>[", string.Empty);
                        ViewBag.Header = header.Replace("[content_goes_here]", string.Empty);

                        string footer = htmlCode.Substring(i - 5);
                        ViewBag.Footer = footer.Replace("[content_goes_here]", string.Empty);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error in Index action, templateURL: {0}", templateURL);

                throw;
            }

            Logger.Info("Index action completed successfully");
            return View();
        }

        [HttpPost]
        public ActionResult ResetSession(string reset)
        {
            Logger.Info("Session reset requested");
            try
            {
                return Json(new
                {
                    statusCode = 200,
                    status = "Good",
                    ID = reset
                });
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
            Logger.Info("Index POST action called");
            try
            {
                HttpCookie cookies = Request.Cookies["lang"];
                if (cookies != null && cookies.Value != null)
                    lang = cookies.Value;
                else
                    lang = Constants.ENG;

                if (LocaleUtils.AreLocalesEqual(lang, Constants.FRA))
                    return RedirectToRoute(nameof(Constants.EAMProtectedZone), new { lang = Constants.LANGFRA, controller = "ProtectedZone" });
                else
                    return RedirectToRoute(nameof(Constants.EAMProtectedZone), new { lang = Constants.LANGENG, controller = "ProtectedZone" });
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Error in Index POST action");
                throw;
            }
        }
    }
}

using EAMHarness.Web.Common;
using PBEDMSP.Web.Common;
using System.Globalization;
using System.Threading;
using System.Web.Mvc;

namespace EAMHarness.Web.Controllers

{
    [OutputCache(NoStore = true, Duration = 0, VaryByParam = "*")]
    public class LoginController : Controller
    {
        public ActionResult Index()
        {
         Thread.CurrentThread.CurrentUICulture = new CultureInfo(Request.Cookies["lang"]?.Value ?? Constants.ENG);
            return Redirect(Client.Instance.GetAuthnReqUrl());
        }
    }
}
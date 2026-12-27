using System.Web.Mvc;

namespace B2C.Web.Controllers
{
    [OutputCache(NoStore = true, Duration = 0, VaryByParam = "*")]

    public class ErrorController : Controller
    {
        // GET: Error
        public ActionResult Index()
        {
            return View();
        }
    }
}
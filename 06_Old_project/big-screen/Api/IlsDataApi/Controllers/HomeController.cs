using System.Web.Mvc;

namespace ShowPanleApi.Controllers
{

    public class UserInfo
    {
        public bool bRes { get; set; }
        public string UserName { get; set; }
        public string Password { get; set; }
        public string Ticket { get; set; }
    }
    public class HomeController : Controller
    {

        public ActionResult Index()
        {

            return View();
        }
        public ActionResult LoginSucc()
        {

            return View("LoginSucc");
        }



    }
}

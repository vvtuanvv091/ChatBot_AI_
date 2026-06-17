using ChatBot_AI.Data;
using Microsoft.AspNetCore.Mvc;

namespace ChatBot_AI.Controllers
{
    public class ChatController : Controller
    {
        private readonly StudentAiassistantDbContext _dbcontext;
        public ChatController (StudentAiassistantDbContext dbcontext)
        {
            _dbcontext = dbcontext;
        }

        public IActionResult Index()
        {
            return View();
        }
    }
}

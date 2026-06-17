using ChatBot_AI.Data;
using ChatBot_AI.DTO;
using ChatBot_AI.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.Identity.Client;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using static System.Runtime.InteropServices.JavaScript.JSType;
namespace ChatBot_AI.Controllers
{
    public class AccountController : Controller
    {
        private readonly StudentAiassistantDbContext _dbcontext;
        public AccountController(StudentAiassistantDbContext st_AI)
        {
            _dbcontext = st_AI;
        }
        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");
            return View();
        }
        //[HttpPost]
        //public async Task<IActionResult>Login(User usermodel)
        //{
        //    if(!ModelState.IsValid)
        //    {
        //        return View(usermodel);

        //    }
        //    var passwordHash = HashPassword(usermodel.PasswordHash);
        //    var users = await _dbcontext.Users.FirstOrDefaultAsync(u => u.UserName == usermodel.UserName && u.PasswordHash == passwordHash);
        //    if(users ==null)
        //    {
        //        ModelState.AddModelError("","Teeb đăng nhập haoawjc mật khẩu o đúng");
        //        return View(usermodel);
        //    }
        //    var dangnhap = new List<Claim>
        //    {
        //        new Claim(ClaimTypes.NameIdentifier,users.Id.ToString()),
        //        new Claim(ClaimTypes.Name,users.UserName),
        //        new Claim(ClaimTypes.Email,users.Email??""),
        //        new Claim(ClaimTypes.Role,users.Role??"student"),
        //        new Claim("Fullname",users.FullName??""),
        //        new Claim("Avatar",users.Avatar??""),

        //    };
        //    var indentity = new ClaimsIdentity(dangnhap, CookieAuthenticationDefaults.AuthenticationScheme);
        //    var principal = new ClaimsPrincipal(indentity);
        //    //var authProps = new AuthenticationProperties
        //    //{
        //    //    IsPersistent = usermodel.RememberMe,
        //    //    ExpiresUtc = usermodel.RememberMe
        //    //        ? DateTimeOffset.UtcNow.AddDays(7)
        //    //        : DateTimeOffset.UtcNow.AddHours(8)
        //    // };
        //    await HttpContext.SignInAsync(
        //    CookieAuthenticationDefaults.AuthenticationScheme,
        //    principal);

        //    // Update LastLoginAt
        //    users.LastLoginAt = DateTime.UtcNow;
        //    await _dbcontext.SaveChangesAsync();

        //    return RedirectToAction("Index", "Home");

        //}
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                IdentityConstants.ApplicationScheme
            );

            return RedirectToAction("Login");
        }
        [HttpPost]
        public async Task<IActionResult> Login(string UserName, string PasswordHash)
        {
            if (string.IsNullOrEmpty(UserName) || string.IsNullOrEmpty(PasswordHash))
            {
                ModelState.AddModelError("", "Vui lòng nhập đầy đủ thông tin");
                return View();
            }

            

            var users = await _dbcontext.Users
                .FirstOrDefaultAsync(u => u.UserName == UserName && u.PasswordHash == PasswordHash);

            if (users == null)
            {
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng");
                return View();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, users.Id.ToString()),
                new Claim(ClaimTypes.Name, users.UserName),
                new Claim(ClaimTypes.Email, users.Email ?? ""),
                new Claim(ClaimTypes.Role, users.Role ?? "Student"),
                new Claim("Fullname", users.FullName ?? ""),
                new Claim("Avatar", users.Avatar ?? "")
            };
            var identity = new ClaimsIdentity(
                claims,
                IdentityConstants.ApplicationScheme
            );

            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                IdentityConstants.ApplicationScheme,
                principal
            );
            users.LastLoginAt = DateTime.UtcNow;
            await _dbcontext.SaveChangesAsync();

            return RedirectToAction("Index", "Home");
        }
        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Register(RegisterDto dto,User usermodel)
        {
            if (string.IsNullOrWhiteSpace(dto.Username) || dto.Username.Length < 3)
                return Json(new { success = false, message = "Tên đăng nhập phải có ít nhất 3 ký tự." });

            if (string.IsNullOrWhiteSpace(dto.Email))
                return Json(new { success = false, message = "Email không hợp lệ." });

            if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 6)
                return Json(new { success = false, message = "Mật khẩu phải có ít nhất 6 ký tự." });        
            bool usernameExists = await _dbcontext.Users
                .AnyAsync(u => u.UserName.ToLower() == dto.Username.Trim().ToLower());
            if (usernameExists)
            {
                return Json(new { success = false, message = "Tên đăng nhập đã tồn tại." });
            }
            var newcustomUser = new User
            {
                Id = Guid.NewGuid(),
                UserName = dto.Username.Trim(),
                Email = dto.Email.Trim().ToLower(),
                PasswordHash = dto.Password,
                FullName = dto.Username.Trim(),
                Avatar =null,
                Role=null,
                CreatedAt = DateTime.UtcNow,
                LastLoginAt = DateTime.UtcNow
            };
            _dbcontext.Users.Add(newcustomUser);
            await _dbcontext.SaveChangesAsync();
            return RedirectToAction("Index", "Home");


        }
        public IActionResult Index()
        {
            return View();
        }

        private string HashPassword(string? input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
            return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        }
    }
}

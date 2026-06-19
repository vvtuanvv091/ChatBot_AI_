using ChatBot_AI.Data;
using ChatBot_AI.HUB;
using ChatBot_AI.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

//// Identity DB (ApplicationDbContext)
//builder.Services.AddDbContext<ApplicationDbContext>(options =>
//    options.UseNq(connectionString));   // ← đổi SqlServer → Npgsql

// App DB (StudentAiassistantDbContext)
builder.Services.AddDbContext<StudentAiassistantDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Cấu hình cookie — tồn tại 7 ngày, tự gia hạn mỗi lần dùng
// Đăng ký + cấu hình cookie auth — tồn tại 7 ngày, tự gia hạn mỗi lần dùng
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddCookie(IdentityConstants.ApplicationScheme, options =>
    {
        options.Cookie.HttpOnly = true;   // JS không đọc được → chống XSS
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;   // reset 7 ngày mỗi lần có request
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/Login";
    });
builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();
builder.Services.AddScoped<IChat_Services, ChatService>(); // ← fix: ChatService không phải IChat_Services

builder.Services.AddRazorPages();
var app = builder.Build();

app.UseHttpsRedirection();
app.UseStaticFiles();          // ← thêm, cần cho CSS/JS/SignalR client
app.UseRouting();

app.UseAuthentication();    
app.UseAuthorization();        

app.MapHub<ChatHub>("/hubs/chat");
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}")
    .WithStaticAssets();

//app.MapRazorPages()
//   .WithStaticAssets();

app.Run();
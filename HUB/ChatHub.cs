using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
namespace ChatBot_AI.HUB
{
    [Authorize]
    public class ChatHub:Hub
    {
        // Client gọi hàm này để vào "phòng" của session đó
        // Mục đích: chỉ tab đang mở session X mới nhận token của session X
        public async Task JoinSession(string sessionId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"session_{sessionId}");
        }
        public async Task LeaveSession(string sessionId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"session_{sessionId}");
        }
    }
}

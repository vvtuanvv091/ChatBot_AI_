using ChatBot_AI.DTO;
using ChatBot_AI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ChatBot_AI.Controllers
{
    // Controller này CHỈ trả JSON cho frontend gọi qua fetch().
    // Không nên có action trả View() ở đây — việc render trang web
    // được tách riêng sang HomeController (xem HomeController.cs).
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ChatController : Controller
    {
        private readonly IChat_Services _chatService;

        public ChatController(IChat_Services chatService)
        {
            _chatService = chatService;
        }
        public IActionResult Index()
        {
            return View();
        }
        // Lấy userId từ cookie/JWT đã được middleware decode sẵn
        private string GetUserId() =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("Không tìm thấy userId");

        // ── GET /api/chat/sessions ────────────────────────────────
        [HttpGet("sessions")]
        public async Task<IActionResult> GetSessions()
        {
            try
            {
                var result = await _chatService.GetMessageSessionDtoAynsc(GetUserId());
                return Ok(result);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // ── GET /api/chat/sessions/{sessionId}/messages ───────────
        [HttpGet("sessions/{sessionId}/messages")]
        public async Task<IActionResult> GetHistory(string sessionId)
        {
            try
            {
                var result = await _chatService.GetMessageDtosAsync(sessionId, GetUserId());
                return Ok(result);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // ── POST /api/chat/send ───────────────────────────────────
        [HttpPost("send")]
        public async Task<IActionResult> SendMessage([FromBody] SendMessageRequestDto request)
        {
            if (string.IsNullOrWhiteSpace(request.Message))
                return BadRequest(new { message = "Tin nhắn không được rỗng" });

            try
            {
                var sessionId = await _chatService.SendMessageAsync(GetUserId(), request);
                return Ok(new SendMessageResponseDto { SessionId = sessionId });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // ── DELETE /api/chat/sessions/{sessionId} ─────────────────
        [HttpDelete("sessions/{sessionId}")]
        public async Task<IActionResult> DeleteSession(string sessionId)
        {
            try
            {
                await _chatService.DeleteSessionAsync(sessionId, GetUserId());
                return NoContent();
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}
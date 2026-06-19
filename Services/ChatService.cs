using ChatBot_AI.Data;
using ChatBot_AI.DTO;
using ChatBot_AI.HUB;
using ChatBot_AI.Models;
using ChatBot_AI.Services;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ChatBot_AI.Services
{
    public class ChatService : IChat_Services
    {
        private readonly StudentAiassistantDbContext _dbcontext;
        private readonly IHubContext<ChatHub> _hub;
        private readonly HttpClient _httpClient;
        private readonly string _cohereApiKey;
        private const string ModelName = "command-r-08-2024";
        private const string CohereEndpoint = "https://api.cohere.com/v2/chat";

        public ChatService(StudentAiassistantDbContext dbcontext, IHubContext<ChatHub> hub, IConfiguration config)
        {
            _dbcontext = dbcontext;
            _hub = hub;
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromMinutes(5);
            _cohereApiKey = config["Cohere:ApiKey"]!;
        }

        // ─── 1. Danh sách session ────────────────────────────────────────────────
        public Task<List<ChatMessageSessionDto>> GetMessageSessionDtoAynsc(string userId)
        {
            return _dbcontext.ChatSessions
                .Where(s => s.UserId == new Guid(userId))
                .OrderByDescending(s => s.UpdatedAt)
                .Select(s => new ChatMessageSessionDto
                {
                    SessionId = s.Id.ToString(),
                    Title = s.Title,
                    DocumentId = s.DocumentId != null ? s.DocumentId.ToString() : null,
                    CreatedAt = s.CreatedAt ?? DateTime.UtcNow,
                    UpdatedAt = s.UpdatedAt ?? DateTime.UtcNow,
                })
                .ToListAsync();
        }

        // ─── 2. Lịch sử chat ────────────────────────────────────────────────────
        public async Task<List<ChatMessageDto>> GetMessageDtosAsync(string sessionId, string userId)
        {
            var owns = await _dbcontext.ChatSessions
                .AnyAsync(s => s.Id.ToString() == sessionId && s.UserId == new Guid(userId));

            if (!owns)
                throw new UnauthorizedAccessException("Không có quyền truy cập session này");

            return await _dbcontext.ChatMessages
                .Where(m => m.SessionId.ToString() == sessionId)
                .OrderBy(m => m.CreatedAt)
                .Select(m => new ChatMessageDto
                {
                    MessageId = m.Id.ToString(),
                    Sender = m.Sender,
                    Message = m.Message,
                    Model = m.Model,
                    Token = m.Token ?? 0,
                    CreatedAt = m.CreatedAt ?? DateTime.UtcNow,
                })
                .ToListAsync();
        }

        // ─── Helper ─────────────────────────────────────────────────────────────
        private static int EstimateTokens(string text) =>
            (int)Math.Ceiling(text.Length / 4.0);

        // ─── 3. Gửi message + stream Cohere qua SignalR ─────────────────────────
        public async Task<string> SendMessageAsync(string userId, SendMessageRequestDto request)
        {
            // 3a. Tìm hoặc tạo session
            Models.ChatSession session;

            if (string.IsNullOrEmpty(request.SessionId))
            {
                session = new Models.ChatSession
                {
                    Id = Guid.NewGuid(),
                    UserId = new Guid(userId),
                    Title = request.Message.Length > 50
                                    ? request.Message[..50] + "..."
                                    : request.Message,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _dbcontext.ChatSessions.Add(session);
                await _dbcontext.SaveChangesAsync();
            }
            else
            {
                session = await _dbcontext.ChatSessions
                    .FirstOrDefaultAsync(s => s.Id.ToString() == request.SessionId
                                           && s.UserId == new Guid(userId))
                    ?? throw new UnauthorizedAccessException("Session không hợp lệ");
            }

            // 3b. Lưu message user
            _dbcontext.ChatMessages.Add(new Models.ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = session.Id,
                Sender = "user",
                Message = request.Message,
                Token = EstimateTokens(request.Message),
                CreatedAt = DateTime.UtcNow
            });
            await _dbcontext.SaveChangesAsync();

            // 3c. Build chat history theo format Cohere v2
            // Cohere v2 dùng messages array: [{ role: "user"|"assistant", content: "..." }]
            var history = await _dbcontext.ChatMessages
                .Where(m => m.SessionId == session.Id)
                .OrderBy(m => m.CreatedAt)
                .ToListAsync();

            var cohereMessages = new List<object>
            {
                new
                {
                    role = "system",
                    content = "Bạn là một trợ lý AI. Luôn luôn trả lời bằng tiếng Việt, " +
                               "trừ khi người dùng yêu cầu rõ ràng trả lời bằng ngôn ngữ khác. " +
                               "Không trộn tiếng Anh vào câu trả lời nếu không cần thiết."
                }
            };

            cohereMessages.AddRange(history.Select(m => (object)new
            {
                role = m.Sender == "user" ? "user" : "assistant",
                content = m.Message
            }));

            // 3d. Build request body — stream: true
            var requestBody = new
            {
                model = ModelName,
                messages = cohereMessages,
                stream = true
            };

            var jsonBody = JsonSerializer.Serialize(requestBody);

            // ✅ KHÔNG dùng using cho httpRequest — để response stream sống đủ lâu
            var httpRequest = new HttpRequestMessage(HttpMethod.Post, CohereEndpoint);
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _cohereApiKey);
            httpRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
            httpRequest.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            // ✅ Tăng timeout cho HttpClient (đặt trong constructor)
            _httpClient.Timeout = TimeSpan.FromMinutes(5);

            using var response = await _httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead);

            response.EnsureSuccessStatusCode();

            // 3e. Gửi request, đọc stream SSE

            response.EnsureSuccessStatusCode();

            var fullResponse = new StringBuilder();
            var tokenCount = 0;
            var groupName = $"session_{session.Id}";

            // ✅ JOIN GROUP TRƯỚC KHI STREAM — fix race condition
            if (!string.IsNullOrEmpty(request.ConnectionId))
            {
                await _hub.Groups.AddToGroupAsync(request.ConnectionId, groupName);
            }

            // 3b. Lưu message user
            await using var stream = await response.Content.ReadAsStreamAsync();
            using var reader = new StreamReader(stream);

            // Cohere SSE format:
            // data: {"type":"content-delta","delta":{"message":{"content":{"text":"hello"}}}}
            // data: {"type":"message-end","delta":{"finish_reason":"COMPLETE","usage":{...}}}
            while (!reader.EndOfStream)
            {
                var line = await reader.ReadLineAsync();

                // SSE lines bắt đầu bằng "data: "
                if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data:"))
                    continue;

                var jsonData = line["data:".Length..].Trim();

                // Bỏ qua [DONE] nếu có
                if (jsonData == "[DONE]") break;

                JsonDocument doc;
                try { doc = JsonDocument.Parse(jsonData); }
                catch { continue; }

                using (doc)
                {
                    var root = doc.RootElement;

                    if (!root.TryGetProperty("type", out var typeEl)) continue;
                    var eventType = typeEl.GetString();

                    if (eventType == "content-delta")
                    {
                        // Lấy text từ delta.message.content.text
                        if (root.TryGetProperty("delta", out var delta) &&
                            delta.TryGetProperty("message", out var msg) &&
                            msg.TryGetProperty("content", out var content) &&
                            content.TryGetProperty("text", out var textEl))
                        {
                            var text = textEl.GetString();
                            if (string.IsNullOrEmpty(text)) continue;

                            fullResponse.Append(text);
                            tokenCount += EstimateTokens(text);

                            // Push token → client qua SignalR
                            await _hub.Clients.Group(groupName)
                                .SendAsync("ReceiveToken", text);
                        }
                    }
                    else if (eventType == "message-end")
                    {
                        // Có thể lấy usage thật từ đây nếu muốn
                        // delta.usage.billed_units.output_tokens
                        break;
                    }
                }
            }

            // 3f. Lưu response AI vào DB
            _dbcontext.ChatMessages.Add(new Models.ChatMessage
            {
                Id = Guid.NewGuid(),
                SessionId = session.Id,
                Sender = "assistant",
                Message = fullResponse.ToString(),
                Model = ModelName,
                Token = tokenCount,
                CreatedAt = DateTime.UtcNow
            });

            session.UpdatedAt = DateTime.UtcNow;
            await _dbcontext.SaveChangesAsync();

            // 3g. Báo client stream xong
            await _hub.Clients.Group(groupName)
                .SendAsync("StreamComplete", session.Id.ToString());

            return session.Id.ToString();
        }

        // ─── 4. Xoá session ─────────────────────────────────────────────────────
        public async Task DeleteSessionAsync(string sessionId, string userId)
        {
            var session = await _dbcontext.ChatSessions
                .FirstOrDefaultAsync(s => s.Id.ToString() == sessionId
                                       && s.UserId == new Guid(userId))
                ?? throw new UnauthorizedAccessException("Không có quyền xoá");

            var messages = await _dbcontext.ChatMessages
                .Where(m => m.SessionId == session.Id)
                .ToListAsync();

            _dbcontext.ChatMessages.RemoveRange(messages);
            _dbcontext.ChatSessions.Remove(session);
            await _dbcontext.SaveChangesAsync();
        }
    }
}
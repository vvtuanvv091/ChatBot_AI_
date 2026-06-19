using ChatBot_AI.DTO;

namespace ChatBot_AI.Services
{
    public interface IChat_Services
    {
        public Task<List<ChatMessageSessionDto>> GetMessageSessionDtoAynsc(string userId );
        public Task<List<ChatMessageDto>> GetMessageDtosAsync(string sessionId, string userId);
        public Task<String> SendMessageAsync(string userId, SendMessageRequestDto request);
        public Task DeleteSessionAsync(string sessionId, string userId);
    }
}

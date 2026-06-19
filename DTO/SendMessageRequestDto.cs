namespace ChatBot_AI.DTO
{
    public class SendMessageRequestDto
    {
        public string? SessionId { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? DocumentId { get; set; }
        public string? ConnectionId { get; set; }  
    }
}

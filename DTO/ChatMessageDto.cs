namespace ChatBot_AI.DTO
{
    public class ChatMessageDto
    {
        public string MessageId { get; set; } = string.Empty;
        public string Sender { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? Model { get; set; }
        public int Token { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}

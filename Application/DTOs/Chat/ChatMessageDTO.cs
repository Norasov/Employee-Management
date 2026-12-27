namespace Application.DTOs.Chat;

public class ChatMessageDTO
{
    public string Role { get; set; } = null!;   // "user" или "assistant"
    public string Content { get; set; } = null!;
}

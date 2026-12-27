using Application.DTOs.Chat;
using Application.HttpStatusCodes;

namespace Application.Interfaces.Services;

public interface IChatService
{
    Task<ServiceStatusCodes<ChatReplyDTO>> AskAsync(ChatRequestDTO chatDTO, bool isAdmin, CancellationToken cancellationToken);
}

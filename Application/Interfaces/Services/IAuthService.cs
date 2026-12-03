using Application.DTOs.Auth;
using Application.HttpStatusCodes;

namespace Application.Interfaces.Services;

public interface IAuthService
{
    Task<ServiceStatusCodes<bool>> RegisterAsync(RegisterDTO registerDTO);
    Task<ServiceStatusCodes<bool>> LoginAsync(LoginDTO loginDTO);
    Task<ServiceStatusCodes<bool>> LogoutAsync();
}

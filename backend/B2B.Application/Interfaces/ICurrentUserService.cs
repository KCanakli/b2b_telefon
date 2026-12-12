namespace B2B.Application.Interfaces;

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    string? Role { get; }
    Guid? DealerId { get; }
    bool IsAuthenticated { get; }
    bool IsAdmin { get; }
    bool IsDealer { get; }
}

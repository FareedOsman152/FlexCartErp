using MediatR;

namespace auth_service.Features.Register;

public record RegisterCommand(
    string FullName,
    string Email,
    string Password
) : IRequest<RegisterResponse>;

public record RegisterResponse(
    Guid UserId,
    string FullName,
    string Email
);

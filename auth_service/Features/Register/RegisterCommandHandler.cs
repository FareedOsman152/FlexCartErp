using Infra.Entities;
using Infra.Persistence;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace auth_service.Features.Register;

public class RegisterCommandHandler
    : IRequestHandler<RegisterCommand, RegisterResponse>
{
    private readonly AuthDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;

    public RegisterCommandHandler(
        AuthDbContext context,
        IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    public async Task<RegisterResponse> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var emailExists = await _context.Users.AnyAsync(x => x.Email == email, cancellationToken);

        if (emailExists)
            throw new InvalidOperationException("Email is already registered.");

        var user = new User(
            request.FullName.Trim(),
            email
        );

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.Password
        );

        _context.Users.Add(user);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another request may have registered the same email between the check above
            // and this save (the unique index on Email rejected it).
            if (await _context.Users.AsNoTracking().AnyAsync(x => x.Email == email, cancellationToken))
                throw new InvalidOperationException("Email is already registered.");

            throw;
        }

        return new RegisterResponse(
            user.Id,
            user.FullName,
            user.Email
        );
    }
}

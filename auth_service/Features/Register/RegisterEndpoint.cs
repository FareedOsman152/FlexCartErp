using FluentValidation;
using MediatR;

namespace auth_service.Features.Register;

public static class RegisterEndpoint
{
    public static IEndpointRouteBuilder MapRegisterEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/register", async (
            RegisterCommand command,
            IValidator<RegisterCommand> validator,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var validationResult = await validator.ValidateAsync(
                command,
                cancellationToken
            );

            if (!validationResult.IsValid)
            {
                var errors = validationResult.Errors
                    .GroupBy(x => x.PropertyName)
                    .ToDictionary(
                        x => x.Key,
                        x => x.Select(e => e.ErrorMessage).ToArray()
                    );

                return Results.ValidationProblem(errors);
            }

            try
            {
                var result = await sender.Send(
                    command,
                    cancellationToken
                );

                return Results.Created(
                    $"/api/users/{result.UserId}",
                    result
                );
            }
            catch (EmailAlreadyRegisteredException ex)
            {
                return Results.Conflict(new
                {
                    message = ex.Message
                });
            }
        })
        .WithName("Register")
        .WithTags("Authentication");

        return app;
    }
}

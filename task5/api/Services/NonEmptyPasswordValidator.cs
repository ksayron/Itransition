namespace Task5.Services;

public sealed class NonEmptyPasswordValidator : IPasswordValidator<ApplicationUser>
{
    public Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user, string? password) =>
        Task.FromResult(string.IsNullOrEmpty(password)
            ? IdentityResult.Failed(manager.ErrorDescriber.PasswordTooShort(1))
            : IdentityResult.Success);
}

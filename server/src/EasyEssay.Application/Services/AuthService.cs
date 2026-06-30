using EasyEssay.Application.Common;
using EasyEssay.Application.DTOs;
using EasyEssay.Application.Interfaces;
using EasyEssay.Domain.Entities;

namespace EasyEssay.Application.Services;

public class AuthService
{
    private readonly IUserRepository _userRepo;
    private readonly IProfileRepository _profileRepo;
    private readonly IUnitOfWork _unitOfWork;

    public AuthService(IUserRepository userRepo, IProfileRepository profileRepo, IUnitOfWork unitOfWork)
    {
        _userRepo = userRepo;
        _profileRepo = profileRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<User> RegisterAsync(RegisterRequest request)
    {
        var existing = await _userRepo.GetByUsernameAsync(request.Username);
        if (existing != null)
            throw new InvalidOperationException("USERNAME_TAKEN");

        var hashedPassword = PasswordHasher.HashPassword(request.Password);

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var user = await _userRepo.CreateAsync(request.Username, hashedPassword);
            await _profileRepo.CreateAsync(user.Id, request.DisplayName, request.Bio, null);
            await _unitOfWork.CommitTransactionAsync();
            return user;
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    public async Task<User> LoginAsync(LoginRequest request)
    {
        var user = await _userRepo.GetByUsernameAsync(request.Username);

        // Constant-time comparison even when user doesn't exist
        var hashToVerify = user?.PasswordHash ?? PasswordHasher.HashPassword("dummy_password");
        var isValid = PasswordHasher.VerifyPassword(hashToVerify, request.Password);

        if (user == null || !isValid)
            throw new UnauthorizedAccessException("INVALID_CREDENTIALS");

        return user;
    }

    public async Task<User?> GetCurrentUserAsync(string userId)
    {
        return await _userRepo.GetByIdAsync(userId);
    }
}

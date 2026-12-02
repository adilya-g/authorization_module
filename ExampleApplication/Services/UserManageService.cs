using ExampleApplication.Helpers;
using ExampleApplication.Entity;
using ExampleApplication.Repository;

namespace ExampleApplication.Service;

public class UserManageService(
    UserRepository userRepository,
    ILogger<UserManageService> _logger) // Добавлен логгер
{
    public async Task<bool> Update(User user)
    {
        var existing = user.UserId.HasValue
            ? await userRepository.FindUserByIdAsync(user.UserId.Value)
            : await userRepository.FindUserByEmailAsync(user.Email!);
        if (existing == null) return false;

        existing.FirstName = user.FirstName;
        existing.LastName = user.LastName;
        existing.Email = user.Email;
        await userRepository.UpdateUserAsync(existing);
        _logger.LogInformation("Пользователь {UserId} успешно обновлен", user.UserId);
        return true;
    }

    public async Task<bool> Delete(int userId)
    {
        var result = await userRepository.RemoveUserAsync(userId);
        if (result)
        {
            _logger.LogInformation("Пользователь {UserId} успешно удален", userId);
        }
        else
        {
            _logger.LogWarning("Попытка удаления несуществующего пользователя с ID: {UserId}", userId);
        }
        return result;
    }

    public async Task<User?> FindUserById(int userId)
    {
        return await userRepository.FindUserByIdAsync(userId);
    }
    
    public async Task<User?> FindUserByEmail(string email)
    {
        return await userRepository.FindUserByEmailAsync(email);
    }

    public async Task AddUser(User user)
    {
        _logger.LogInformation("Добавление пользователя в БД: {Email}", user.Email);
        await userRepository.AddUserAsync(user);
    }

    public async Task<List<User>> GetUsersByCreatedPeriod(DateTime startDate, DateTime endDate)
    {
        _logger.LogInformation("Запрос пользователей за период создания: {StartDate} - {EndDate}", startDate, endDate);
        return await userRepository.GetUsersByCreatedPeriodAsync(ValidationHelper.ToUtc(startDate), ValidationHelper.ToUtc(endDate));
    }

    public async Task<List<User>> GetUsersByUpdatedPeriod(DateTime startDate, DateTime endDate)
    {
        _logger.LogInformation("Запрос пользователей за период обновления: {StartDate} - {EndDate}", startDate, endDate);
        return await userRepository.GetUsersByUpdatedPeriodAsync(ValidationHelper.ToUtc(startDate), ValidationHelper.ToUtc(endDate));
    }
}
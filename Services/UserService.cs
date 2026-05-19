using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PennyMonster.Data;
using PennyMonster.DTOs;
using PennyMonster.Models;
using System.Security.Claims;

namespace PennyMonster.Services
{
    public class UserService(PennyMonsterContext context, ICurrentUserService currentUserService, ILogger<UserService> logger) : IUserService
    {
        public async Task<Guid> GetUserIdAsync()
        {
            var firebaseUid = currentUserService.FirebaseUid;
            if (string.IsNullOrEmpty(firebaseUid)) return Guid.Empty;

            var user = await context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);

            return user?.Id ?? Guid.Empty;
        }

        public async Task<UserSyncDto> SyncUserAsync()
        {
            var firebaseUid = currentUserService.FirebaseUid;
            if (string.IsNullOrEmpty(firebaseUid))
            {
                logger.LogWarning("SyncUser failed: UID not found in token for current request.");
                throw new UnauthorizedAccessException("UID not found in token.");
            }

            var principal = currentUserService.Principal;
            var email = principal?.FindFirstValue(ClaimTypes.Email) ?? "no-email@test.com";
            var firstName = principal?.FindFirstValue("given_name") ?? "New";
            var lastName = principal?.FindFirstValue("family_name") ?? "User";

            var user = await context.Users.FirstOrDefaultAsync(u => u.FirebaseUid == firebaseUid);
            bool isNewUser = false;

            if (user == null)
            {
                isNewUser = true;
                user = new User
                {
                    Id = Guid.NewGuid(),
                    FirebaseUid = firebaseUid,
                    Email = email,
                    FirstName = firstName,
                    LastName = lastName,
                    Username = email.Split('@')[0],
                    CreatedAtUtc = DateTime.UtcNow
                };
                context.Users.Add(user);
            }
            else
            {
                user.Email = email;
                user.FirstName = firstName;
                user.LastName = lastName;
                user.LastModified = DateTime.UtcNow;
            }

            try
            {
                await context.SaveChangesAsync();

                if (isNewUser)
                {
                    logger.LogInformation("New user registered successfully: InternalId {UserId}, FirebaseUid {FirebaseUid}", user.Id, firebaseUid);
                }
            }
            catch (DbUpdateException ex)
            {
                logger.LogWarning(ex, "Concurrency issue during User Sync for FirebaseUid {FirebaseUid}. Falling back to existing database record.", firebaseUid);

                context.Entry(user).State = EntityState.Detached;
                user = await context.Users.AsNoTracking().FirstAsync(u => u.FirebaseUid == firebaseUid);
            }

            return new UserSyncDto
            {
                InternalId = user.Id,
                ExternalId = user.FirebaseUid,
                Email = user.Email,
                FullName = $"{user.FirstName} {user.LastName}"
            };
        }
    }
}
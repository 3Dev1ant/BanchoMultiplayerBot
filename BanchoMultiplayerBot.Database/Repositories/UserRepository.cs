using BanchoMultiplayerBot.Database.Models;
using Microsoft.EntityFrameworkCore;

namespace BanchoMultiplayerBot.Database.Repositories
{
    public class UserRepository : BaseRepository<User>
    {
        public async Task<User> FindOrCreateUserAsync(string username, int? osuUserId = null)
        {
            if (osuUserId.HasValue)
            {
                var userById = await FindUserByOsuIdAsync(osuUserId.Value);
                if (userById != null)
                {
                    if (!string.Equals(userById.Name, username, StringComparison.Ordinal))
                    {
                        userById.Name = username;
                        await SaveAsync();
                    }
                    return userById;
                }
            }

            var userByName = await FindUserAsync(username);
            if (userByName != null)
            {
                if (osuUserId.HasValue && userByName.UserId != osuUserId)
                {
                    userByName.UserId = osuUserId;
                    await SaveAsync();
                }
                return userByName;
            }

            return await CreateUserAsync(username, osuUserId);
        }

        public async Task<User?> FindUserAsync(string username)
        {
            return await BotDbContext.Users.Where(x => x.Name == username)
                .Include(x => x.Bans)
                .FirstOrDefaultAsync();
        }

        public async Task<User?> FindUserByOsuIdAsync(int osuUserId)
        {
            return await BotDbContext.Users.Where(x => x.UserId == osuUserId)
                .Include(x => x.Bans)
                .FirstOrDefaultAsync();
        }

        public async Task<User> CreateUserAsync(string username, int? osuUserId = null)
        {
            var user = new User
            {
                Name = username,
                UserId = osuUserId
            };

            await AddAsync(user);
            await SaveAsync();

            return user;
        }
    }
}

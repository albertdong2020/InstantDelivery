using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InstantDelivery.Domain;
using InstantDelivery.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace InstantDelivery.Api.Accounts
{
    /// <summary>
    /// 老库的用户存储（AspNetUsers）。只读写老表已有的列。
    /// 老表没有 NormalizedUserName：按 UserName 查（数据库不区分大小写）。
    /// </summary>
    public sealed class UserStore : IUserStore<User>, IUserPasswordStore<User>
    {
        private readonly InstantDeliveryContext _db;

        public UserStore(InstantDeliveryContext db)
        {
            _db = db;
        }

        public Task<string> GetUserIdAsync(User user, CancellationToken cancellationToken) =>
            Task.FromResult(user.Id);

        public Task<string> GetUserNameAsync(User user, CancellationToken cancellationToken) =>
            Task.FromResult(user.UserName);

        public Task SetUserNameAsync(User user, string userName, CancellationToken cancellationToken) =>
            throw new NotSupportedException("批 3 不改用户名");

        // 老表没有这一列；UserManager 建账号、改密码时会调它，所以不能抛异常。
        public Task<string> GetNormalizedUserNameAsync(User user, CancellationToken cancellationToken) =>
            Task.FromResult(user.UserName?.ToUpperInvariant());

        public Task SetNormalizedUserNameAsync(User user, string normalizedName, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task<IdentityResult> CreateAsync(User user, CancellationToken cancellationToken) =>
            throw new NotSupportedException("批 3 不建账号");

        public async Task<IdentityResult> UpdateAsync(User user, CancellationToken cancellationToken)
        {
            _db.Users.Update(user);
            await _db.SaveChangesAsync(cancellationToken);
            return IdentityResult.Success;
        }

        public Task<IdentityResult> DeleteAsync(User user, CancellationToken cancellationToken) =>
            throw new NotSupportedException("批 3 不删账号");

        public Task<User> FindByIdAsync(string userId, CancellationToken cancellationToken) =>
            _db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        // 传进来的已是大写；SQL Server 的比较不区分大小写。
        public Task<User> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken) =>
            _db.Users.FirstOrDefaultAsync(u => u.UserName == normalizedUserName, cancellationToken);

        public Task SetPasswordHashAsync(User user, string passwordHash, CancellationToken cancellationToken)
        {
            user.PasswordHash = passwordHash;
            return Task.CompletedTask;
        }

        public Task<string> GetPasswordHashAsync(User user, CancellationToken cancellationToken) =>
            Task.FromResult(user.PasswordHash);

        public Task<bool> HasPasswordAsync(User user, CancellationToken cancellationToken) =>
            Task.FromResult(!string.IsNullOrEmpty(user.PasswordHash));

        /// <summary>角色直接读 AspNetUserRoles / AspNetRoles，不用 RoleManager。</summary>
        public Task<List<string>> GetRoleNamesAsync(string userId, CancellationToken cancellationToken = default) =>
            _db.Set<AccountUserRole>()
                .Where(ur => ur.UserId == userId)
                .Join(_db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
                .ToListAsync(cancellationToken);

        public void Dispose()
        {
        }
    }
}

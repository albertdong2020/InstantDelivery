using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InstantDelivery.Domain
{
    /// <summary>
    /// 只给 dotnet ef 用。连接串来自环境变量 BASELINE_SQL（不含数据库名）。
    /// </summary>
    public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<InstantDeliveryContext>
    {
        public InstantDeliveryContext CreateDbContext(string[] args)
        {
            var server = Environment.GetEnvironmentVariable("BASELINE_SQL")
                ?? throw new InvalidOperationException("需要环境变量 BASELINE_SQL（SQL Server 连接串）");
            var options = new DbContextOptionsBuilder<InstantDeliveryContext>()
                .UseSqlServer(server + ";Database=InstantDeliveryDb")
                .Options;
            return new InstantDeliveryContext(options);
        }
    }
}

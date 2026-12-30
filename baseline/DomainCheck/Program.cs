// DomainCheck：批 2 的机器验收。用真的 SQL Server，把新的数据层和冻结的老数据库逐项对照。
// 每一项单独报告；有一项没过，退出码就是 1。期望值全部现场用 SQL 从老库里查，不经过 EF。
using System.Globalization;
using Baseline.Tests.Harness;
using InstantDelivery.Common.Enums;
using InstantDelivery.Common.Extensions;
using InstantDelivery.Domain;
using InstantDelivery.Domain.Entities;
using InstantDelivery.Domain.Seed;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

const string FreshDb = "InstantDeliveryFresh";
var failed = 0;

Check("ReplaceNationalCharacters：18 个字母", () =>
{
    const string from = "ąćęłńóśżźĄĆĘŁŃÓŚŻŹ", to = "acelnoszzACELNOSZZ";
    for (var i = 0; i < from.Length; i++)
        Equal(to[i].ToString(), from[i].ToString().ReplaceNationalCharacters(), $"字母 {from[i]}");
});

Check("读：每张表的每一行、每一列", () =>
{
    Database.Restore();
    // 冻结数据里员工都没有车，先配上几辆，否则“带出车”这一项什么都没测到
    Sql("UPDATE Employees SET Vehicle_Id = Id WHERE Id <= 5");
    using var db = Open(Settings.DatabaseName);
    Rows("Employees",
        db.Employees.Include(e => e.Vehicle).Include(e => e.User).AsNoTracking().ToList().Select(e => Line(
            e.Id, e.FirstName, e.LastName, (int)e.Gender, e.DateOfBirth, e.PhoneNumber, Addr(e.PlaceOfResidence), e.Email, e.Pesel,
            e.Comments, e.MotherName, e.FatherName, e.Salary, e.HireDate, e.Vehicle?.Id, e.User?.Id)),
        $"SELECT Id, FirstName, LastName, Gender, DateOfBirth, PhoneNumber, {AddrSql("PlaceOfResidence")}, Email, Pesel, "
        + "Comments, MotherName, FatherName, Salary, HireDate, Vehicle_Id, User_Id FROM Employees");
    Rows("Customers",
        db.Customers.Include(c => c.User).AsNoTracking().ToList().Select(c => Line(
            c.Id, c.FirstName, c.LastName, (int)c.Gender, c.DateOfBirth, c.PhoneNumber, Addr(c.PlaceOfResidence), c.Email, c.Pesel,
            c.User?.Id, (int)c.Rank)),
        $"SELECT Id, FirstName, LastName, Gender, DateOfBirth, PhoneNumber, {AddrSql("PlaceOfResidence")}, Email, Pesel, User_Id, Rank FROM Customers");
    Rows("Packages",
        db.Packages.AsNoTracking().ToList().Select(p => Line(
            p.Id, Addr(p.ShippingAddress), p.Sender, p.Recipient, p.Weight, p.Height, p.Width, p.Length, p.Cost, (int)p.Status)),
        $"SELECT Id, {AddrSql("ShippingAddress")}, Sender, Recipient, Weight, Height, Width, Length, Cost, Status FROM Packages");
    Rows("员工 → 包裹",
        db.Employees.Include(e => e.Packages).AsNoTracking().ToList().SelectMany(e => e.Packages.Select(p => Line(p.Id, e.Id))),
        "SELECT Id, Employee_Id FROM Packages WHERE Employee_Id IS NOT NULL");
    Rows("客户 → 包裹",
        db.Customers.Include(c => c.Packages).AsNoTracking().ToList().SelectMany(c => c.Packages.Select(p => Line(p.Id, c.Id))),
        "SELECT Id, Customer_Id FROM Packages WHERE Customer_Id IS NOT NULL");
    Rows("PackageHistory",
        db.PackageEvents.Include(h => h.Package).Include(h => h.Employee).AsNoTracking().ToList().Select(h => Line(
            h.Id, h.Date, (int)h.EventType, h.Employee?.Id, h.Package?.Id)),
        "SELECT Id, Date, EventType, Employee_Id, Package_Id FROM PackageHistory");
    Rows("Vehicles",
        db.Vehicles.Include(v => v.VehicleModel).AsNoTracking().ToList().Select(v => Line(v.Id, v.RegistrationNumber, v.VehicleModel?.Id)),
        "SELECT Id, RegistrationNumber, VehicleModel_Id FROM Vehicles");
    Rows("VehicleModels",
        db.VehicleModels.AsNoTracking().ToList().Select(m => Line(m.Id, m.Brand, m.Model, m.Payload, m.AvailableSpaceX, m.AvailableSpaceY, m.AvailableSpaceZ)),
        "SELECT Id, Brand, Model, Payload, AvailableSpaceX, AvailableSpaceY, AvailableSpaceZ FROM VehicleModels");
    Rows("AspNetUsers",
        db.Users.AsNoTracking().ToList().Select(u => Line(
            u.Id, u.Email, u.EmailConfirmed, u.PasswordHash, u.SecurityStamp, u.PhoneNumber, u.PhoneNumberConfirmed,
            u.TwoFactorEnabled, u.LockoutEndDateUtc, u.LockoutEnabled, u.AccessFailedCount, u.UserName)),
        "SELECT Id, Email, EmailConfirmed, PasswordHash, SecurityStamp, PhoneNumber, PhoneNumberConfirmed, "
        + "TwoFactorEnabled, LockoutEndDateUtc, LockoutEnabled, AccessFailedCount, UserName FROM AspNetUsers");
    Rows("AspNetRoles", db.Roles.AsNoTracking().ToList().Select(r => Line(r.Id, r.Name)), "SELECT Id, Name FROM AspNetRoles");
    Rows("账号 → 角色",
        db.Users.Include(u => u.Roles).AsNoTracking().ToList().SelectMany(u => u.Roles.Select(r => Line(r.UserId, r.RoleId))),
        "SELECT UserId, RoleId FROM AspNetUserRoles");
});

Check("写：新员工存进老表", () =>
{
    Database.Restore();
    using (var db = Open(Settings.DatabaseName))
    {
        var user = new User { UserName = "domaincheck" };
        var employee = new Employee { FirstName = "Łucja", LastName = "Żyła", Salary = 1234.56m, HireDate = new DateTime(2026, 1, 2, 3, 4, 5), User = user };
        employee.PlaceOfResidence.City = "Łódź";
        employee.Packages.Add(db.Packages.Single(p => p.Id == 151));
        db.Employees.Add(employee);
        db.SaveChanges();
    }
    Rows("读回",
        [Line(101, "Łucja", "Żyła", "Łódź", 1234.56m, new DateTime(2026, 1, 2, 3, 4, 5), "domaincheck", 151)],
        "SELECT e.Id, e.FirstName, e.LastName, e.PlaceOfResidence_City, e.Salary, e.HireDate, u.UserName, p.Id "
        + "FROM Employees e JOIN AspNetUsers u ON u.Id = e.User_Id JOIN Packages p ON p.Employee_Id = e.Id WHERE e.LastName = N'Żyła'");
});

Check("删：外键置空，不连带删除", () =>
{
    Database.Restore();
    Sql("UPDATE Employees SET Vehicle_Id = Id WHERE Id <= 5");
    var packages = Scalar("SELECT COUNT(*) FROM Packages");
    var history = Scalar("SELECT COUNT(*) FROM PackageHistory");
    // 挑一个手上有包裹、历史里也有记录的员工
    var id = Scalar("SELECT TOP 1 p.Employee_Id FROM Packages p JOIN PackageHistory h ON h.Employee_Id = p.Employee_Id ORDER BY p.Employee_Id");
    using (var db = Open(Settings.DatabaseName))
    {
        db.Employees.Remove(db.Employees.Single(e => e.Id == id));
        db.Vehicles.Remove(db.Vehicles.Single(v => v.Id == (id == 1 ? 2 : 1)));
        db.VehicleModels.Remove(db.VehicleModels.Single(m => m.Id == 1));
        db.Packages.Remove(db.Packages.Single(p => p.Id == 200));
        db.SaveChanges();
    }
    Equal(0, Scalar($"SELECT COUNT(*) FROM Employees WHERE Id = {id}"), "员工还在");
    Equal(99, Scalar("SELECT COUNT(*) FROM Employees"), "员工总数");
    Equal(29, Scalar("SELECT COUNT(*) FROM Vehicles"), "车辆总数");
    Equal(packages - 1, Scalar("SELECT COUNT(*) FROM Packages"), "包裹总数（员工的包裹不许跟着删）");
    Equal(history, Scalar("SELECT COUNT(*) FROM PackageHistory"), "历史条数（不许跟着删）");
    Equal(0, Scalar($"SELECT COUNT(*) FROM PackageHistory WHERE Employee_Id = {id} OR Package_Id = 200"), "历史里的外键没置空");
});

Check("迁移：空库建出来的结构和老库一样", () =>
{
    Database.Restore();
    Recreate();
    using (var db = Open(FreshDb))
    {
        db.Database.Migrate();        // 模型和迁移对不上时，EF Core 自己会抛异常
        Equal(false, db.Database.HasPendingModelChanges(), "模型有没写进迁移的改动");
    }
    // 列：表、列名、类型、长度、精度、能否为空、是不是自增
    const string columns =
        "SELECT t.name, c.name, ty.name, c.max_length, c.precision, c.scale, c.is_identity, "
        // 老库里这三列允许 NULL，和实体类的声明不一致；新库两种写法都收
        + "CASE WHEN t.name + '.' + c.name IN ('PackageHistory.Date', 'VehicleModels.Brand', 'VehicleModels.Model') THEN 'any' "
        + "ELSE CAST(c.is_nullable AS varchar(1)) END "
        + "FROM sys.tables t JOIN sys.columns c ON c.object_id = t.object_id JOIN sys.types ty ON ty.user_type_id = c.user_type_id "
        + "WHERE t.name NOT IN ('__MigrationHistory', '__EFMigrationsHistory')";
    Rows("列", Query(columns, FreshDb), columns);
    // 外键：哪张表的哪一列指向谁，删除时怎么办。名字可以不同
    const string keys =
        "SELECT OBJECT_NAME(k.parent_object_id), COL_NAME(x.parent_object_id, x.parent_column_id), OBJECT_NAME(k.referenced_object_id), "
        + "k.delete_referential_action_desc FROM sys.foreign_keys k JOIN sys.foreign_key_columns x ON x.constraint_object_id = k.object_id";
    Rows("外键", Query(keys, FreshDb), keys);
    const string unique =
        "SELECT OBJECT_NAME(i.object_id), i.is_primary_key, STRING_AGG(COL_NAME(ic.object_id, ic.column_id), ',') WITHIN GROUP (ORDER BY ic.key_ordinal) "
        + "FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id "
        + "JOIN sys.tables t ON t.object_id = i.object_id WHERE i.is_unique = 1 AND t.name NOT IN ('__MigrationHistory', '__EFMigrationsHistory') "
        + "GROUP BY i.object_id, i.index_id, i.is_primary_key";
    Rows("主键和唯一索引", Query(unique, FreshDb), unique);
});

Check("种子数据：灌进空库", () =>
{
    Recreate();
    using (var db = Open(FreshDb))
    {
        db.Database.Migrate();
        SeedData.Generate(db);
    }
    using (var db = Open(FreshDb))
        SeedData.Generate(db);        // 第二次不许再加一份
    foreach (var (table, count) in new[] { ("Employees", 100), ("Customers", 10), ("Vehicles", 30), ("VehicleModels", 10), ("Packages", 200), ("AspNetRoles", 4), ("AspNetUsers", 108), ("AspNetUserRoles", 108) })
        Equal(count, Scalar($"SELECT COUNT(*) FROM {table}", FreshDb), table);
    Equal(29, Scalar("SELECT COUNT(*) FROM Employees WHERE Vehicle_Id IS NOT NULL", FreshDb), "有车的员工");
    Equal(1, Scalar("SELECT COUNT(*) FROM Packages p JOIN Customers c ON c.Id = p.Customer_Id JOIN AspNetUsers u ON u.Id = c.User_Id WHERE u.UserName = 'customer'", FreshDb), "customer 的包裹");
    Equal(200, Scalar("SELECT COUNT(DISTINCT Package_Id) FROM PackageHistory WHERE EventType = 2", FreshDb), "有登记记录的包裹");
    Equal(0, Scalar("SELECT COUNT(*) FROM AspNetUsers WHERE UserName COLLATE Latin1_General_BIN LIKE '%[^a-z0-9]%'", FreshDb), "登录名里有 a-z、0-9 以外的字符");
    foreach (var (name, role) in new[] { ("admin", "Admin"), ("employee", "AdministrativeEmployee"), ("courier", "Courier"), ("customer", "Customer") })
    {
        var row = Query($"SELECT u.PasswordHash, r.Name FROM AspNetUsers u JOIN AspNetUserRoles x ON x.UserId = u.Id JOIN AspNetRoles r ON r.Id = x.RoleId WHERE u.UserName = '{name}'", FreshDb).Single().Split('|');
        Equal(role, row[1], $"{name} 的角色");
        Equal(true, IsIdentity2Hash(row[0], name + "123"), $"{name} 的密码哈希是老格式，而且密码对得上");
    }
});

Console.WriteLine(failed == 0 ? "DomainCheck：全部通过" : $"DomainCheck：{failed} 项没通过");
return failed == 0 ? 0 : 1;

// ---------------------------------------------------------------- 工具

void Check(string name, Action body)
{
    try
    {
        body();
        Console.WriteLine($"通过    {name}");
    }
    catch (Exception e)
    {
        failed++;
        Console.WriteLine($"没通过  {name}\n        {e.GetType().Name} -> {e.Message.ReplaceLineEndings("\n        ")}");
        if (e.InnerException is { } inner) Console.WriteLine($"        里层：{inner.Message}");
    }
}

static string ConnectionString(string database) =>
    Settings.SqlServer + $";Database={database};MultipleActiveResultSets=true;Pooling=false";

static InstantDeliveryContext Open(string database) =>
    new(new DbContextOptionsBuilder<InstantDeliveryContext>().UseSqlServer(ConnectionString(database)).Options);

static List<string> Query(string sql, string database = null)
{
    using var conn = new SqlConnection(ConnectionString(database ?? Settings.DatabaseName));
    conn.Open();
    using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 120 };
    using var r = cmd.ExecuteReader();
    var rows = new List<string>();
    while (r.Read())
        rows.Add(Line(Enumerable.Range(0, r.FieldCount).Select(i => r.IsDBNull(i) ? null : r.GetValue(i)).ToArray()));
    return rows;
}

static int Scalar(string sql, string database = null) => int.Parse(Query(sql, database).Single(), CultureInfo.InvariantCulture);

static void Sql(string sql, string database = null) => Query(sql, database);

static void Recreate()
{
    Sql($"IF DB_ID('{FreshDb}') IS NOT NULL BEGIN ALTER DATABASE {FreshDb} SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE {FreshDb}; END", "master");
    Sql($"CREATE DATABASE {FreshDb}", "master");
}

// null 和空字符串要分得开；时间精确到毫秒（datetime 的精度是 1/300 秒）
static string Line(params object[] values) => string.Join("|", values.Select(v => v switch
{
    null => "<null>",
    DateTime d => d.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture),
    IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
    _ => v.ToString(),
}));

static string Addr(Address a) => Line(a.City, a.Street, a.Number, a.PostalCode, a.State, a.Country);

static string AddrSql(string prefix) =>
    string.Join(", ", new[] { "City", "Street", "Number", "PostalCode", "State", "Country" }.Select(c => $"{prefix}_{c}"));

static void Rows(string what, IEnumerable<string> actual, string expectedSql)
{
    var a = actual.OrderBy(x => x, StringComparer.Ordinal).ToList();
    var e = Query(expectedSql).OrderBy(x => x, StringComparer.Ordinal).ToList();
    if (a.SequenceEqual(e)) return;
    var missing = e.Except(a).Take(3).Select(x => "老库有，新的没有：" + x);
    var extra = a.Except(e).Take(3).Select(x => "新的有，老库没有：" + x);
    throw new Exception($"{what}：应有 {e.Count} 行，实有 {a.Count} 行\n" + string.Join("\n", missing.Concat(extra)));
}

static void Equal<T>(T expected, T actual, string what)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new Exception($"{what}：应为 {expected}，实为 {actual}");
}

// Identity 2 的格式：1 字节 0x00 + 16 字节 salt + 32 字节 PBKDF2-SHA1（1000 次）
static bool IsIdentity2Hash(string hash, string password)
{
    var b = Convert.FromBase64String(hash);
    return b.Length == 49 && b[0] == 0 && b.AsSpan(17).SequenceEqual(System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(
        password, b.AsSpan(1, 16), 1000, System.Security.Cryptography.HashAlgorithmName.SHA1, 32));
}

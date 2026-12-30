using System;
using System.Collections.Generic;
using System.Linq;
using InstantDelivery.Common.Enums;
using InstantDelivery.Common.Extensions;
using InstantDelivery.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace InstantDelivery.Domain.Seed
{
    /// <summary>
    /// Dane testowe (dawniej Migrations/Configuration.cs w EF6).
    /// </summary>
    public static class SeedData
    {
        private static readonly Random random = new Random();

        private static readonly string[][] cities =
        {
            new[] {"Kraków", "Polska"},
            new[] {"Warszawa", "Polska"},
            new[] {"Poznań", "Polska"},
            new[] {"Gdańsk", "Polska"},
            new[] {"Paryż", "Francja"},
            new[] {"Londyn", "Wielka Brytania"},
            new[] {"Barcelona", "Hiszpania"},
        };

        private static readonly string[] streets =
        {
            "Aleje Jerozolimskie",
            "Koszykowa",
            "Nowy Świat",
            "Puławska",
            "Jana Pawła II",
            "Emilii Plater",
            "Aleja Waszyngtona",
            "Aleja Solidarności",
            "Jagiellońska",
            "Powstańców Śląskich",
            "Aleja Wilanowska",
            "Żelazna",
            "Obozowa",
            "Górczewska",
            "Łopuszańska",
            "Aleja Krakowska",
            "Ostrobramska",
            "Grójecka"
        };

        private static readonly string[] states =
        {
            "mazowieckie",
            "pomorskie",
            "małopolskie"
        };

        private static readonly string[] firstNames =
        {
            "Jessie", "Jessie", "Justin", "Britney", "Ariana", "David", "Adam", "Enrique", "Ashton", "Lisa", "Bruno",
            "Jan",
            "Denis", "Richard", "Witold", "Cezary", "Bartłomiej", "Anastazja", "Mariusz", "Janusz", "Helena",
            "Dorota",
            "Anna", "Henryk", "Markus", "Łukasz", "Mateusz", "Adrian", "Michał", "Ted", "Robin", "Marshall", "Lily",
            "Barney", "Brad", "Elliot", "John", "Jan", "Norbert", "Damian"
        };

        private static readonly string[] lastNames =
        {
            "James", "Rogers", "Timberlake", "Spears", "Grande", "Beckham", "Levine", "Iglesias", "Kutcher", "Row",
            "Mars",
            "Andrzejewski", "Rozrabiaka", "Marx", "Tacikiewicz", "Żak", "Dąbrowski", "Bąk", "Kolonko", "Swojski",
            "Romański",
            "Zawadzka", "Mucha", "Sienkiewicz", "Ellen", "Jakubiak", "Piasecki", "Dudek", "Nachtman", "Mosby",
            "Scherbatsky",
            "Erickson", "Aldrin", "Stinson", "Pitt", "Reid", "Dorian", "Andrzejewski", "Gierczak", "Damil"
        };

        /// <summary>
        /// Generuje dane testowe. Jeśli pracownicy już są w bazie, nic nie robi.
        /// Identyfikatorów nie podajemy: baza sama numeruje wiersze od 1 w kolejności dodawania.
        /// </summary>
        public static void Generate(InstantDeliveryContext context)
        {
            if (context.Employees.Any())
            {
                return;
            }

            var roles = GenerateRoles(context);
            var employees = GenerateEmployees();
            var customers = GenerateCustomers();
            var vehicleModels = GenerateVehicleModels();
            var vehicles = GenerateVehicles();
            var packages = GeneratePackages();

            var hasher = new PasswordHasher<User>(Options.Create(new PasswordHasherOptions
            {
                CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV2,
            }));
            var userNames = new HashSet<string>(context.Users.Select(u => u.UserName));

            // 老代码的顺序：快递员 1–49，行政 51–89，管理员 91–100，客户 1–10
            for (var i = 1; i < 50; i++)
            {
                var employee = employees[i - 1];
                var userName = i == 1 ? "courier" : GenerateUserName(employee.FirstName, employee.LastName, userNames);
                employee.User = CreateUser(context, hasher, userNames, userName, "courier123", roles[Role.Courier.ToString()]);
            }

            for (var i = 51; i < 90; i++)
            {
                var employee = employees[i - 1];
                var userName = i == 51 ? "employee" : GenerateUserName(employee.FirstName, employee.LastName, userNames);
                employee.User = CreateUser(context, hasher, userNames, userName, "employee123", roles[Role.AdministrativeEmployee.ToString()]);
            }

            for (var i = 91; i <= 100; i++)
            {
                var employee = employees[i - 1];
                var userName = i == 91 ? "admin" : GenerateUserName(employee.FirstName, employee.LastName, userNames);
                employee.User = CreateUser(context, hasher, userNames, userName, "admin123", roles[Role.Admin.ToString()]);
            }

            for (var i = 1; i <= 10; i++)
            {
                var customer = customers[i - 1];
                var userName = i == 1 ? "customer" : GenerateUserName(customer.FirstName, customer.LastName, userNames);
                customer.User = CreateUser(context, hasher, userNames, userName, "customer123", roles[Role.Customer.ToString()]);
            }

            // 员工 1–29 各有一辆车（车辆编号 = 员工编号）
            for (var i = 1; i < 30; i++)
            {
                employees[i - 1].Vehicle = vehicles[i - 1];
            }

            foreach (var vehicle in vehicles)
            {
                vehicle.VehicleModel = vehicleModels[random.Next() % vehicleModels.Count];
            }

            // 每个包裹登记一次（在仓库）
            var events = packages
                .Select(p => new PackageEvent { Package = p, EventType = PackageEventType.RegisteredInWarehouse })
                .ToList();

            // 包裹 1–149：随机交给员工 1–19（编号 0 没有员工，什么都不做）
            for (var i = 0; i < 149; i++)
            {
                var package = packages[i];
                var employeeNumber = random.Next() % 20;
                if (employeeNumber >= 1 && package.Status == PackageStatus.InWarehouse)
                {
                    var employee = employees[employeeNumber - 1];
                    employee.Packages.Add(package);
                    package.Status = PackageStatus.InDelivery;
                    events.Add(new PackageEvent
                    {
                        Package = package,
                        Employee = employee,
                        EventType = PackageEventType.HandedToCourier,
                    });
                }
            }

            // 老代码还有一步“把包裹 100–149 标为送达”。它在 EF6 里先查数据库（此时还没存盘，
            // 查不到员工），所以老库里实际一个包裹都没送达。这里照老库的结果，不做这一步。

            // 老代码：第一个包裹挂到 customer 名下
            customers[0].Packages.Add(packages[0]);

            context.Employees.AddRange(employees);
            context.Customers.AddRange(customers);
            context.VehicleModels.AddRange(vehicleModels);
            context.Vehicles.AddRange(vehicles);
            context.Packages.AddRange(packages);
            context.PackageEvents.AddRange(events);
            context.SaveChanges();
        }

        private static Dictionary<string, AccountRole> GenerateRoles(InstantDeliveryContext context)
        {
            var roles = context.Roles.ToDictionary(r => r.Name);
            foreach (var name in Enum.GetNames(typeof(Role)))
            {
                if (!roles.ContainsKey(name))
                {
                    var role = new AccountRole { Name = name };
                    context.Roles.Add(role);
                    roles.Add(name, role);
                }
            }
            return roles;
        }

        private static User CreateUser(InstantDeliveryContext context, PasswordHasher<User> hasher, HashSet<string> userNames,
            string userName, string password, AccountRole role)
        {
            var user = new User { UserName = userName, SecurityStamp = Guid.NewGuid().ToString() };
            user.PasswordHash = hasher.HashPassword(user, password);
            userNames.Add(userName);
            context.Users.Add(user);
            context.Add(new AccountUserRole { UserId = user.Id, RoleId = role.Id });
            return user;
        }

        private static string GenerateUserName(string firstName, string lastName, HashSet<string> userNames)
        {
            var userName = (firstName + lastName).ToLower().ReplaceNationalCharacters();
            if (userNames.Contains(userName))
            {
                var i = 1;
                while (userNames.Contains(userName + i))
                {
                    i++;
                }
                userName = userName + i;
            }
            return userName;
        }

        private static Address RandomAddress()
        {
            var city = cities[random.Next() % cities.Length];
            return new Address
            {
                City = city[0],
                Country = city[1],
                Number = (random.Next() % 10).ToString(),
                PostalCode = "00-34" + (random.Next() % 9),
                State = states[random.Next() % states.Length],
                Street = streets[random.Next() % streets.Length],
            };
        }

        private static string RandomPhone() =>
            ((random.Next() % 300) + 700).ToString() +
            (random.Next() % 300 + 700).ToString() +
            (random.Next() % 300 + 700).ToString();

        private static List<Customer> GenerateCustomers()
        {
            var customers = new List<Customer>();
            var startDate = new DateTime(1950, 1, 1);
            var daysUntilNow = (DateTime.Now - startDate).Days;
            for (var i = 0; i < 10; i++)
            {
                customers.Add(new Customer
                {
                    FirstName = firstNames[random.Next() % firstNames.Length],
                    LastName = lastNames[random.Next() % lastNames.Length],
                    Gender = (Gender)(random.Next() % 2),
                    PlaceOfResidence = RandomAddress(),
                    Rank = Rank.Beginner,
                    DateOfBirth = startDate.AddDays(random.Next() % daysUntilNow),
                    PhoneNumber = RandomPhone(),
                });
            }
            return customers;
        }

        private static List<Employee> GenerateEmployees()
        {
            var employees = new List<Employee>();
            var startDate = new DateTime(1950, 1, 1);
            var daysUntilNow = (DateTime.Now - startDate).Days;
            for (var i = 0; i < 100; i++)
            {
                employees.Add(new Employee
                {
                    FirstName = firstNames[random.Next() % firstNames.Length],
                    LastName = lastNames[random.Next() % lastNames.Length],
                    Gender = (Gender)(random.Next() % 2),
                    PlaceOfResidence = RandomAddress(),
                    DateOfBirth = startDate.AddDays(random.Next() % daysUntilNow),
                    PhoneNumber = RandomPhone(),
                    Salary = random.Next() % 1000 + 5000,
                    HireDate = startDate.AddDays(random.Next() % daysUntilNow),
                });
            }
            return employees;
        }

        private static List<VehicleModel> GenerateVehicleModels()
        {
            var brands = new[] { "Opel", "Ford", "Audi", "Toyota", "Mercedez", "Opel", "Fiat", "Audi", "Toyota", "Mercedes" };
            var models = new[] { "Astra", "Transit", "A4", "Yaris", "Benz", "Vectra", "Punto", "A6", "Corolla", "Classic" };

            var vehicleModels = new List<VehicleModel>();
            for (var i = 0; i < 10; i++)
            {
                vehicleModels.Add(new VehicleModel
                {
                    Brand = brands[i],
                    Model = models[i],
                    Payload = random.Next() % 1000,
                    AvailableSpaceX = random.Next() % 1000,
                    AvailableSpaceY = random.Next() % 1000,
                    AvailableSpaceZ = random.Next() % 1000,
                });
            }
            return vehicleModels;
        }

        private static List<Vehicle> GenerateVehicles()
        {
            var vehicles = new List<Vehicle>();
            for (var i = 0; i < 30; i++)
            {
                vehicles.Add(new Vehicle
                {
                    RegistrationNumber = "WWW" + (random.Next() % 100 + 4000).ToString() + "PL",
                });
            }
            return vehicles;
        }

        private static List<Package> GeneratePackages()
        {
            var packages = new List<Package>();
            for (var i = 0; i < 200; i++)
            {
                packages.Add(new Package
                {
                    ShippingAddress = new Address
                    {
                        City = "Warszawa",
                        Country = "Polska",
                        Number = (random.Next() % 50).ToString(),
                        PostalCode = random.Next() % 99 + 1 + "-" + (random.Next() % 999 + 1),
                        State = "mazowieckie",
                        Street = streets[random.Next() % streets.Length],
                    },
                    Weight = random.Next() % 90 + 1,
                    Width = random.Next() % 90 + 1,
                    Length = random.Next() % 90 + 1,
                    Height = random.Next() % 90 + 1,
                    Cost = random.Next() % 1000,
                });
            }
            return packages;
        }
    }
}

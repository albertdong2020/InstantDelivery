using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InstantDelivery.Domain.Migrations;

/// <inheritdoc />
public partial class _20261230103749_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AspNetRoles",
            columns: table => new
            {
                Id = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetRoles", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUsers",
            columns: table => new
            {
                Id = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                LockoutEndDateUtc = table.Column<DateTime>(type: "datetime", nullable: true),
                LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                AccessFailedCount = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUsers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "VehicleModels",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Brand = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Model = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Payload = table.Column<double>(type: "float", nullable: false),
                AvailableSpaceX = table.Column<double>(type: "float", nullable: false),
                AvailableSpaceY = table.Column<double>(type: "float", nullable: false),
                AvailableSpaceZ = table.Column<double>(type: "float", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_VehicleModels", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserClaims",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                table.ForeignKey(
                    name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserLogins",
            columns: table => new
            {
                LoginProvider = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                ProviderKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                UserId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey, x.UserId });
                table.ForeignKey(
                    name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserRoles",
            columns: table => new
            {
                UserId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                RoleId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                table.ForeignKey(
                    name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                    column: x => x.RoleId,
                    principalTable: "AspNetRoles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Customers",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                FirstName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                LastName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Gender = table.Column<int>(type: "int", nullable: false),
                DateOfBirth = table.Column<DateTime>(type: "datetime", nullable: true),
                PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Pesel = table.Column<string>(type: "nvarchar(max)", nullable: true),
                User_Id = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                Rank = table.Column<int>(type: "int", nullable: false),
                PlaceOfResidence_City = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PlaceOfResidence_Country = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PlaceOfResidence_Number = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PlaceOfResidence_PostalCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PlaceOfResidence_State = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PlaceOfResidence_Street = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Customers", x => x.Id);
                table.ForeignKey(
                    name: "FK_Customers_AspNetUsers_User_Id",
                    column: x => x.User_Id,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "Vehicles",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                RegistrationNumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                VehicleModel_Id = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Vehicles", x => x.Id);
                table.ForeignKey(
                    name: "FK_Vehicles_VehicleModels_VehicleModel_Id",
                    column: x => x.VehicleModel_Id,
                    principalTable: "VehicleModels",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "Employees",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                FirstName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                LastName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Gender = table.Column<int>(type: "int", nullable: false),
                DateOfBirth = table.Column<DateTime>(type: "datetime", nullable: true),
                PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Pesel = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Comments = table.Column<string>(type: "nvarchar(max)", nullable: true),
                MotherName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                FatherName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Salary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                HireDate = table.Column<DateTime>(type: "datetime", nullable: true),
                Vehicle_Id = table.Column<int>(type: "int", nullable: true),
                User_Id = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                PlaceOfResidence_City = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PlaceOfResidence_Country = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PlaceOfResidence_Number = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PlaceOfResidence_PostalCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PlaceOfResidence_State = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PlaceOfResidence_Street = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Employees", x => x.Id);
                table.ForeignKey(
                    name: "FK_Employees_AspNetUsers_User_Id",
                    column: x => x.User_Id,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Employees_Vehicles_Vehicle_Id",
                    column: x => x.Vehicle_Id,
                    principalTable: "Vehicles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "Packages",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Sender = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Recipient = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Weight = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                Height = table.Column<double>(type: "float", nullable: false),
                Width = table.Column<double>(type: "float", nullable: false),
                Length = table.Column<double>(type: "float", nullable: false),
                Cost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                Customer_Id = table.Column<int>(type: "int", nullable: true),
                Employee_Id = table.Column<int>(type: "int", nullable: true),
                ShippingAddress_City = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ShippingAddress_Country = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ShippingAddress_Number = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ShippingAddress_PostalCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ShippingAddress_State = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ShippingAddress_Street = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Packages", x => x.Id);
                table.ForeignKey(
                    name: "FK_Packages_Customers_Customer_Id",
                    column: x => x.Customer_Id,
                    principalTable: "Customers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_Packages_Employees_Employee_Id",
                    column: x => x.Employee_Id,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "PackageHistory",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Package_Id = table.Column<int>(type: "int", nullable: true),
                Employee_Id = table.Column<int>(type: "int", nullable: true),
                Date = table.Column<DateTime>(type: "datetime", nullable: false),
                EventType = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PackageHistory", x => x.Id);
                table.ForeignKey(
                    name: "FK_PackageHistory_Employees_Employee_Id",
                    column: x => x.Employee_Id,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_PackageHistory_Packages_Package_Id",
                    column: x => x.Package_Id,
                    principalTable: "Packages",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "RoleNameIndex",
            table: "AspNetRoles",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserClaims_UserId",
            table: "AspNetUserClaims",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserLogins_UserId",
            table: "AspNetUserLogins",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserRoles_RoleId",
            table: "AspNetUserRoles",
            column: "RoleId");

        migrationBuilder.CreateIndex(
            name: "UserNameIndex",
            table: "AspNetUsers",
            column: "UserName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Customers_User_Id",
            table: "Customers",
            column: "User_Id");

        migrationBuilder.CreateIndex(
            name: "IX_Employees_User_Id",
            table: "Employees",
            column: "User_Id");

        migrationBuilder.CreateIndex(
            name: "IX_Employees_Vehicle_Id",
            table: "Employees",
            column: "Vehicle_Id");

        migrationBuilder.CreateIndex(
            name: "IX_PackageHistory_Employee_Id",
            table: "PackageHistory",
            column: "Employee_Id");

        migrationBuilder.CreateIndex(
            name: "IX_PackageHistory_Package_Id",
            table: "PackageHistory",
            column: "Package_Id");

        migrationBuilder.CreateIndex(
            name: "IX_Packages_Customer_Id",
            table: "Packages",
            column: "Customer_Id");

        migrationBuilder.CreateIndex(
            name: "IX_Packages_Employee_Id",
            table: "Packages",
            column: "Employee_Id");

        migrationBuilder.CreateIndex(
            name: "IX_Vehicles_VehicleModel_Id",
            table: "Vehicles",
            column: "VehicleModel_Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AspNetUserClaims");

        migrationBuilder.DropTable(
            name: "AspNetUserLogins");

        migrationBuilder.DropTable(
            name: "AspNetUserRoles");

        migrationBuilder.DropTable(
            name: "PackageHistory");

        migrationBuilder.DropTable(
            name: "AspNetRoles");

        migrationBuilder.DropTable(
            name: "Packages");

        migrationBuilder.DropTable(
            name: "Customers");

        migrationBuilder.DropTable(
            name: "Employees");

        migrationBuilder.DropTable(
            name: "AspNetUsers");

        migrationBuilder.DropTable(
            name: "Vehicles");

        migrationBuilder.DropTable(
            name: "VehicleModels");
    }
}

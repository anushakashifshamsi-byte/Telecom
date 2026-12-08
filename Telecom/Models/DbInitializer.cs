using System;
using System.Linq;
using Telecom.Models;

namespace Telecom.Models
{
    public static class DbInitializer
    {
        public static void Initialize(NexusDbContext context)
        {
            context.Database.EnsureCreated();

            // 1. Roles
            if (!context.Roles.Any())
            {
                var roles = new[]
                {
                    new Role { RoleName = "Admin" },
                    new Role { RoleName = "Retail" },
                    new Role { RoleName = "Technical" },
                    new Role { RoleName = "Accounts" },
                    new Role { RoleName = "Customer" }
                };
                context.Roles.AddRange(roles);
                context.SaveChanges();
            }

            var adminRole = context.Roles.FirstOrDefault(r => r.RoleName == "Admin");
            var retailRole = context.Roles.FirstOrDefault(r => r.RoleName == "Retail");
            var techRole = context.Roles.FirstOrDefault(r => r.RoleName == "Technical");
            var accountsRole = context.Roles.FirstOrDefault(r => r.RoleName == "Accounts");
            var customerRole = context.Roles.FirstOrDefault(r => r.RoleName == "Customer");

            // 2. Retail Stores
            if (!context.RetailStores.Any())
            {
                var stores = new[]
                {
                    new RetailStore { StoreName = "Downtown Flagship Store", CityCode = "001", City = "New York", Address = "100 Broadway, NY", ContactPhone = "212-555-0101" },
                    new RetailStore { StoreName = "Chicago Central Branch", CityCode = "002", City = "Chicago", Address = "200 Michigan Ave, IL", ContactPhone = "312-555-0102" },
                    new RetailStore { StoreName = "LA Westside Hub", CityCode = "003", City = "Los Angeles", Address = "300 Sunset Blvd, CA", ContactPhone = "213-555-0103" }
                };
                context.RetailStores.AddRange(stores);
                context.SaveChanges();
            }

            var defaultStore = context.RetailStores.FirstOrDefault();

            // 3. System Users & Employees
            if (!context.Users.Any())
            {
                // Admin User
                var adminUser = new User
                {
                    Username = "admin",
                    PasswordHash = "admin123",
                    RoleId = adminRole!.RoleId,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };
                context.Users.Add(adminUser);
                context.SaveChanges();

                var adminEmp = new Employee
                {
                    UserId = adminUser.UserId,
                    FirstName = "System",
                    LastName = "Administrator",
                    Email = "admin@nexus.com",
                    Phone = "800-555-0100",
                    Department = "Admin",
                    StoreId = null
                };
                context.Employees.Add(adminEmp);

                // Retail Staff
                var retailUser = new User
                {
                    Username = "retail",
                    PasswordHash = "retail123",
                    RoleId = retailRole!.RoleId,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };
                context.Users.Add(retailUser);
                context.SaveChanges();

                var retailEmp = new Employee
                {
                    UserId = retailUser.UserId,
                    FirstName = "Robert",
                    LastName = "Miller",
                    Email = "retail@nexus.com",
                    Phone = "800-555-0101",
                    Department = "Retail",
                    StoreId = defaultStore?.StoreId
                };
                context.Employees.Add(retailEmp);

                // Technical Staff
                var techUser = new User
                {
                    Username = "tech",
                    PasswordHash = "tech123",
                    RoleId = techRole!.RoleId,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };
                context.Users.Add(techUser);
                context.SaveChanges();

                var techEmp = new Employee
                {
                    UserId = techUser.UserId,
                    FirstName = "Alex",
                    LastName = "Taylor",
                    Email = "tech@nexus.com",
                    Phone = "800-555-0102",
                    Department = "Technical",
                    StoreId = defaultStore?.StoreId
                };
                context.Employees.Add(techEmp);

                // Accounts Staff
                var accountsUser = new User
                {
                    Username = "accounts",
                    PasswordHash = "accounts123",
                    RoleId = accountsRole!.RoleId,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };
                context.Users.Add(accountsUser);
                context.SaveChanges();

                var accountsEmp = new Employee
                {
                    UserId = accountsUser.UserId,
                    FirstName = "Clara",
                    LastName = "Oswald",
                    Email = "accounts@nexus.com",
                    Phone = "800-555-0103",
                    Department = "Accounts",
                    StoreId = null
                };
                context.Employees.Add(accountsEmp);

                // Sample Customer User
                var customerUser = new User
                {
                    Username = "customer",
                    PasswordHash = "customer123",
                    RoleId = customerRole!.RoleId,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };
                context.Users.Add(customerUser);
                context.SaveChanges();

                var sampleCustomer = new Customer
                {
                    UserId = customerUser.UserId,
                    FirstName = "John",
                    LastName = "Doe",
                    CnicOrPassport = "CNIC-12345-67890",
                    Email = "john.doe@example.com",
                    Phone = "555-0199",
                    Address = "123 Broadway, Apt 4B",
                    CityCode = "001",
                    ProofDocumentPath = null
                };
                context.Customers.Add(sampleCustomer);
                context.SaveChanges();
            }

            // 4. Vendors
            if (!context.Vendors.Any())
            {
                var vendors = new[]
                {
                    new Vendor { VendorName = "Cisco Systems", ContactPerson = "Mark Davis", Phone = "800-553-6387", Email = "sales@cisco.com", Address = "170 West Tasman Dr, San Jose, CA" },
                    new Vendor { VendorName = "Netgear Inc", ContactPerson = "Sarah Jenkins", Phone = "888-638-4327", Email = "sales@netgear.com", Address = "350 E. Plumeria Dr, San Jose, CA" },
                    new Vendor { VendorName = "TP-Link Technologies", ContactPerson = "Alex Wong", Phone = "866-225-8139", Email = "sales.us@tp-link.com", Address = "145 S State College Blvd, Brea, CA" }
                };
                context.Vendors.AddRange(vendors);
                context.SaveChanges();
            }

            var defaultVendor = context.Vendors.FirstOrDefault();

            // 5. Products (Inventory Equipments)
            if (!context.Products.Any())
            {
                var products = new[]
                {
                    new Product { ProductName = "Broadband Wi-Fi 6 Router", ProductType = "Broadband", QuantityInStock = 50, VendorId = defaultVendor?.VendorId },
                    new Product { ProductName = "VDSL2 High-Speed Modem", ProductType = "Dial-Up", QuantityInStock = 30, VendorId = defaultVendor?.VendorId },
                    new Product { ProductName = "Landline Optical Terminal Phone", ProductType = "Telephone", QuantityInStock = 45, VendorId = defaultVendor?.VendorId },
                    new Product { ProductName = "Gigabit Fiber Optical Gateway", ProductType = "Broadband", QuantityInStock = 25, VendorId = defaultVendor?.VendorId }
                };
                context.Products.AddRange(products);
                context.SaveChanges();
            }

            // 6. Plans
            if (!context.Plans.Any())
            {
                var plans = new[]
                {
                    // Dial-Up Plans (Security Deposit: $325)
                    new Plan { PlanName = "Dial-Up Hourly 10 Hrs", ConnectionType = "D", PlanType = "Hourly", ValidityMonths = 1, RentalCharge = 50.00m, SecurityDeposit = 325.00m, CallRatePerMin = 0.10m, StdratePerMin = 0.20m, MobileMsgRatePerMin = 0.05m },
                    new Plan { PlanName = "Dial-Up Hourly 30 Hrs", ConnectionType = "D", PlanType = "Hourly", ValidityMonths = 3, RentalCharge = 130.00m, SecurityDeposit = 325.00m, CallRatePerMin = 0.10m, StdratePerMin = 0.20m, MobileMsgRatePerMin = 0.05m },
                    new Plan { PlanName = "Dial-Up Hourly 60 Hrs", ConnectionType = "D", PlanType = "Hourly", ValidityMonths = 6, RentalCharge = 260.00m, SecurityDeposit = 325.00m, CallRatePerMin = 0.10m, StdratePerMin = 0.20m, MobileMsgRatePerMin = 0.05m },
                    new Plan { PlanName = "Dial-Up Unlimited 28Kbps (Monthly)", ConnectionType = "D", PlanType = "Unlimited", ValidityMonths = 1, RentalCharge = 75.00m, SecurityDeposit = 325.00m, CallRatePerMin = 0.08m, StdratePerMin = 0.18m, MobileMsgRatePerMin = 0.05m },
                    new Plan { PlanName = "Dial-Up Unlimited 28Kbps (Quarterly)", ConnectionType = "D", PlanType = "Unlimited", ValidityMonths = 3, RentalCharge = 150.00m, SecurityDeposit = 325.00m, CallRatePerMin = 0.08m, StdratePerMin = 0.18m, MobileMsgRatePerMin = 0.05m },
                    new Plan { PlanName = "Dial-Up Unlimited 56Kbps (Monthly)", ConnectionType = "D", PlanType = "Unlimited", ValidityMonths = 1, RentalCharge = 100.00m, SecurityDeposit = 325.00m, CallRatePerMin = 0.05m, StdratePerMin = 0.15m, MobileMsgRatePerMin = 0.05m },
                    new Plan { PlanName = "Dial-Up Unlimited 56Kbps (Quarterly)", ConnectionType = "D", PlanType = "Unlimited", ValidityMonths = 3, RentalCharge = 180.00m, SecurityDeposit = 325.00m, CallRatePerMin = 0.05m, StdratePerMin = 0.15m, MobileMsgRatePerMin = 0.05m },

                    // Broadband Plans (Security Deposit: $500)
                    new Plan { PlanName = "Broadband Hourly 30 Hrs", ConnectionType = "B", PlanType = "Hourly", ValidityMonths = 1, RentalCharge = 175.00m, SecurityDeposit = 500.00m, CallRatePerMin = 0.05m, StdratePerMin = 0.10m, MobileMsgRatePerMin = 0.02m },
                    new Plan { PlanName = "Broadband Hourly 60 Hrs", ConnectionType = "B", PlanType = "Hourly", ValidityMonths = 6, RentalCharge = 315.00m, SecurityDeposit = 500.00m, CallRatePerMin = 0.05m, StdratePerMin = 0.10m, MobileMsgRatePerMin = 0.02m },
                    new Plan { PlanName = "Broadband Unlimited 64Kbps (Monthly)", ConnectionType = "B", PlanType = "Unlimited", ValidityMonths = 1, RentalCharge = 225.00m, SecurityDeposit = 500.00m, CallRatePerMin = 0.05m, StdratePerMin = 0.10m, MobileMsgRatePerMin = 0.02m },
                    new Plan { PlanName = "Broadband Unlimited 64Kbps (Quarterly)", ConnectionType = "B", PlanType = "Unlimited", ValidityMonths = 3, RentalCharge = 400.00m, SecurityDeposit = 500.00m, CallRatePerMin = 0.05m, StdratePerMin = 0.10m, MobileMsgRatePerMin = 0.02m },
                    new Plan { PlanName = "Broadband Unlimited 128Kbps (Monthly)", ConnectionType = "B", PlanType = "Unlimited", ValidityMonths = 1, RentalCharge = 350.00m, SecurityDeposit = 500.00m, CallRatePerMin = 0.05m, StdratePerMin = 0.10m, MobileMsgRatePerMin = 0.02m },
                    new Plan { PlanName = "Broadband Unlimited 128Kbps (Quarterly)", ConnectionType = "B", PlanType = "Unlimited", ValidityMonths = 3, RentalCharge = 445.00m, SecurityDeposit = 500.00m, CallRatePerMin = 0.05m, StdratePerMin = 0.10m, MobileMsgRatePerMin = 0.02m },

                    // Landline Plans (Security Deposit: $250)
                    new Plan { PlanName = "Landline Local Unlimited (Yearly)", ConnectionType = "T", PlanType = "Local", ValidityMonths = 12, RentalCharge = 75.00m, SecurityDeposit = 250.00m, CallRatePerMin = 0.55m, StdratePerMin = 0.00m, MobileMsgRatePerMin = 0.00m },
                    new Plan { PlanName = "Landline Local Monthly", ConnectionType = "T", PlanType = "Local", ValidityMonths = 1, RentalCharge = 35.00m, SecurityDeposit = 250.00m, CallRatePerMin = 0.75m, StdratePerMin = 0.00m, MobileMsgRatePerMin = 0.00m },
                    new Plan { PlanName = "Landline STD Monthly", ConnectionType = "T", PlanType = "STD", ValidityMonths = 1, RentalCharge = 125.00m, SecurityDeposit = 250.00m, CallRatePerMin = 0.70m, StdratePerMin = 2.25m, MobileMsgRatePerMin = 1.00m },
                    new Plan { PlanName = "Landline STD Half-Yearly", ConnectionType = "T", PlanType = "STD", ValidityMonths = 6, RentalCharge = 420.00m, SecurityDeposit = 250.00m, CallRatePerMin = 0.60m, StdratePerMin = 2.00m, MobileMsgRatePerMin = 1.15m },
                    new Plan { PlanName = "Landline STD Yearly", ConnectionType = "T", PlanType = "STD", ValidityMonths = 12, RentalCharge = 750.00m, SecurityDeposit = 250.00m, CallRatePerMin = 0.60m, StdratePerMin = 1.75m, MobileMsgRatePerMin = 1.25m }
                };
                context.Plans.AddRange(plans);
                context.SaveChanges();
            }

            // 7. Corporate Schemes (10-15: 25%, 15-25: 50%, 25-50: 75%, >50: 100%)
            if (!context.CorporateSchemes.Any())
            {
                var schemes = new[]
                {
                    new CorporateScheme { MinConnections = 10, MaxConnections = 14, DiscountPercentage = 25.00m },
                    new CorporateScheme { MinConnections = 15, MaxConnections = 24, DiscountPercentage = 50.00m },
                    new CorporateScheme { MinConnections = 25, MaxConnections = 50, DiscountPercentage = 75.00m },
                    new CorporateScheme { MinConnections = 51, MaxConnections = 9999, DiscountPercentage = 100.00m }
                };
                context.CorporateSchemes.AddRange(schemes);
                context.SaveChanges();
            }
        }
    }
}

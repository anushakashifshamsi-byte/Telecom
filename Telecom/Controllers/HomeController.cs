using System;
using System.Diagnostics;
using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Telecom.Models;

namespace Telecom.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly NexusDbContext _db;

        public HomeController(NexusDbContext db)
        {
            _db = db;
        }

        public IActionResult Index()
        {
            ViewBag.TotalOrders = _db.Orders.Count();
            ViewBag.PendingFeasibility = _db.Orders.Count(o => o.FeasibilityStatus == "Pending");
            ViewBag.ActiveConnections = _db.Connections.Count(c => c.Status == "Active");
            ViewBag.UnpaidBills = _db.Bills.Count(b => b.BillingStatus == "Unpaid");

            ViewBag.TotalCustomers = _db.Customers.Count();
            ViewBag.TotalProducts = _db.Products.Count();
            ViewBag.LowStockProducts = _db.Products.Count(p => p.QuantityInStock < 10);

            // Recent activity
            ViewBag.RecentOrders = _db.Orders
                .Include(o => o.Customer)
                .Include(o => o.Plan)
                .OrderByDescending(o => o.OrderId)
                .Take(5)
                .ToList();

            return View();
        }

        #region Admin Master Data (Plans, Stores, Vendors, Employees)

        public IActionResult ManagePlans()
        {
            return View(_db.Plans.ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreatePlan(Plan plan)
        {
            if (string.IsNullOrWhiteSpace(plan.PlanName) || string.IsNullOrWhiteSpace(plan.ConnectionType))
            {
                TempData["ErrorMessage"] = "Plan Name and valid Connection Type are required.";
                return RedirectToAction("ManagePlans");
            }

            // Ensure valid connection type
            plan.ConnectionType = plan.ConnectionType.ToUpper().Trim();
            if (plan.ConnectionType != "D" && plan.ConnectionType != "B" && plan.ConnectionType != "T")
            {
                plan.ConnectionType = "B";
            }

            if (plan.ValidityMonths <= 0)
            {
                plan.ValidityMonths = 1;
            }

            _db.Plans.Add(plan);
            _db.SaveChanges();
            TempData["SuccessMessage"] = $"Plan '{plan.PlanName}' was created successfully.";
            return RedirectToAction("ManagePlans");
        }

        public IActionResult ManageStores()
        {
            return View(_db.RetailStores.ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateStore(RetailStore store)
        {
            if (!string.IsNullOrWhiteSpace(store.StoreName))
            {
                if (string.IsNullOrWhiteSpace(store.CityCode))
                {
                    store.CityCode = "001";
                }
                store.CityCode = store.CityCode.Trim().PadLeft(3, '0');
                if (store.CityCode.Length > 3) store.CityCode = store.CityCode.Substring(0, 3);

                _db.RetailStores.Add(store);
                _db.SaveChanges();
                TempData["SuccessMessage"] = $"Store '{store.StoreName}' registered successfully.";
            }
            return RedirectToAction("ManageStores");
        }

        public IActionResult ManageVendors()
        {
            return View(_db.Vendors.ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateVendor(Vendor vendor)
        {
            if (!string.IsNullOrWhiteSpace(vendor.VendorName))
            {
                _db.Vendors.Add(vendor);
                _db.SaveChanges();
                TempData["SuccessMessage"] = $"Vendor '{vendor.VendorName}' added successfully.";
            }
            return RedirectToAction("ManageVendors");
        }

        public IActionResult ManageEmployees()
        {
            ViewBag.Stores = _db.RetailStores.ToList();
            ViewBag.Roles = _db.Roles.ToList();

            var employees = _db.Employees
                .Include(e => e.User)
                .Include(e => e.Store)
                .ToList();
            return View(employees);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateEmployee(Employee employee, string username, string password, int roleId)
        {
            if (!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password))
            {
                if (_db.Users.Any(u => u.Username == username))
                {
                    TempData["ErrorMessage"] = "Username already exists.";
                    return RedirectToAction("ManageEmployees");
                }

                var user = new User
                {
                    Username = username.Trim(),
                    PasswordHash = password,
                    RoleId = roleId,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };
                _db.Users.Add(user);
                _db.SaveChanges();

                employee.UserId = user.UserId;
                _db.Employees.Add(employee);
                _db.SaveChanges();

                TempData["SuccessMessage"] = $"Employee '{employee.FirstName} {employee.LastName}' created with account '{username}'.";
            }
            return RedirectToAction("ManageEmployees");
        }

        #endregion

        #region Technical Team (Inventory, Feasibility & Connection Provisioning)

        public IActionResult Inventory()
        {
            ViewBag.Vendors = _db.Vendors.ToList();
            var products = _db.Products
                .Include(p => p.Vendor)
                .ToList();
            return View(products);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateProduct(Product product)
        {
            if (!string.IsNullOrWhiteSpace(product.ProductName))
            {
                _db.Products.Add(product);
                _db.SaveChanges();
                TempData["SuccessMessage"] = $"Product '{product.ProductName}' added to inventory.";
            }
            return RedirectToAction("Inventory");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateStock(int productId, int quantity)
        {
            var product = _db.Products.Find(productId);
            if (product != null)
            {
                product.QuantityInStock = Math.Max(0, quantity);
                _db.SaveChanges();
                TempData["SuccessMessage"] = $"Stock for '{product.ProductName}' updated to {product.QuantityInStock}.";
            }
            return RedirectToAction("Inventory");
        }

        public IActionResult OrdersFeasibility()
        {
            ViewBag.PendingOrders = _db.Orders
                .Include(o => o.Customer)
                .Include(o => o.Plan)
                .Include(o => o.Store)
                .Include(o => o.AssignedTech)
                .Where(o => o.FeasibilityStatus == "Pending")
                .OrderByDescending(o => o.OrderId)
                .ToList();

            ViewBag.FeasibleOrders = _db.Orders
                .Include(o => o.Customer)
                .Include(o => o.Plan)
                .Include(o => o.Store)
                .Include(o => o.AssignedTech)
                .Include(o => o.Connection)
                .Where(o => o.FeasibilityStatus == "Feasible" && o.Connection == null)
                .OrderByDescending(o => o.OrderId)
                .ToList();

            ViewBag.CompletedConnections = _db.Connections
                .Include(c => c.Customer)
                .Include(c => c.Plan)
                .Include(c => c.Product)
                .Include(c => c.Order)
                .OrderByDescending(c => c.ConnectionId)
                .ToList();

            ViewBag.Technicians = _db.Employees
                .Where(e => e.Department == "Technical" || e.Department == "Admin")
                .ToList();

            ViewBag.Products = _db.Products
                .Where(p => p.QuantityInStock > 0)
                .ToList();

            ViewBag.Stores = _db.RetailStores.ToList();
            ViewBag.Plans = _db.Plans.ToList();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateFeasibility(int orderId, string status, int? assignedTechId)
        {
            var order = _db.Orders.Find(orderId);
            if (order != null)
            {
                order.FeasibilityStatus = status;
                if (assignedTechId.HasValue && assignedTechId > 0)
                {
                    order.AssignedTechId = assignedTechId;
                }

                if (status == "Not Feasible")
                {
                    order.OrderStatus = "Rejected";
                }
                else if (status == "Feasible")
                {
                    order.OrderStatus = "Approved";
                }

                _db.SaveChanges();
                TempData["SuccessMessage"] = $"Order #{order.CustomOrderId} feasibility updated to '{status}'.";
            }
            return RedirectToAction("OrdersFeasibility");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateConnection(int orderId, int? productId)
        {
            var order = _db.Orders
                .Include(o => o.Customer)
                .Include(o => o.Plan)
                .FirstOrDefault(o => o.OrderId == orderId);

            if (order != null && (order.FeasibilityStatus == "Feasible" || order.OrderStatus == "Approved"))
            {
                int totalConnections = _db.Connections.Count() + 1;
                string serialPart = totalConnections.ToString("D12");
                string cityCode = order.Customer != null && !string.IsNullOrWhiteSpace(order.Customer.CityCode)
                    ? order.Customer.CityCode.Trim().PadLeft(3, '0')
                    : "001";
                if (cityCode.Length > 3) cityCode = cityCode.Substring(0, 3);

                string connType = !string.IsNullOrWhiteSpace(order.ConnectionType) ? order.ConnectionType : "B";
                string accountId = $"{connType}{cityCode}{serialPart}";

                // Ensure unique account ID
                while (_db.Connections.Any(c => c.AccountId == accountId))
                {
                    totalConnections++;
                    serialPart = totalConnections.ToString("D12");
                    accountId = $"{connType}{cityCode}{serialPart}";
                }

                // Decrement stock if equipment assigned
                int? assignedProduct = null;
                if (productId.HasValue && productId.Value > 0)
                {
                    var prod = _db.Products.Find(productId.Value);
                    if (prod != null)
                    {
                        assignedProduct = prod.ProductId;
                        if (prod.QuantityInStock > 0)
                        {
                            prod.QuantityInStock--;
                        }
                    }
                }

                var connection = new Connection
                {
                    AccountId = accountId,
                    OrderId = order.OrderId,
                    CustomerId = order.CustomerId,
                    PlanId = order.PlanId,
                    ProductId = assignedProduct,
                    Status = "Active",
                    ActivationDate = DateTime.Now
                };

                order.OrderStatus = "Completed";

                _db.Connections.Add(connection);
                _db.SaveChanges();

                TempData["SuccessMessage"] = $"Connection provisioned successfully! Account ID: {accountId}";
            }

            return RedirectToAction("OrdersFeasibility");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateConnectionStatus(int connectionId, string status)
        {
            var connection = _db.Connections.Find(connectionId);
            if (connection != null)
            {
                if (status == "Active" || status == "Temporarily Inactive" || status == "Permanently Inactive")
                {
                    connection.Status = status;
                    _db.SaveChanges();
                    TempData["SuccessMessage"] = $"Connection {connection.AccountId} status changed to '{status}'.";
                }
            }
            return RedirectToAction("OrdersFeasibility");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateRetailOrder(Order orderInput, Customer customerInput)
        {
            if (string.IsNullOrWhiteSpace(customerInput.CityCode)) customerInput.CityCode = "001";
            _db.Customers.Add(customerInput);
            _db.SaveChanges();

            var plan = _db.Plans.Find(orderInput.PlanId);
            string connectionType = plan?.ConnectionType ?? (!string.IsNullOrWhiteSpace(orderInput.ConnectionType) ? orderInput.ConnectionType : "B");

            int currentOrderCount = _db.Orders.Count() + 1;
            string customOrderId = $"{connectionType}{currentOrderCount.ToString("D10")}";
            while (_db.Orders.Any(o => o.CustomOrderId == customOrderId))
            {
                currentOrderCount++;
                customOrderId = $"{connectionType}{currentOrderCount.ToString("D10")}";
            }

            var order = new Order
            {
                CustomOrderId = customOrderId,
                CustomerId = customerInput.CustomerId,
                StoreId = orderInput.StoreId,
                PlanId = orderInput.PlanId,
                ConnectionType = connectionType,
                OrderDate = DateTime.Now,
                FeasibilityStatus = "Pending",
                OrderStatus = "Processing"
            };

            _db.Orders.Add(order);
            _db.SaveChanges();

            TempData["SuccessMessage"] = $"Retail order successfully generated! Tracking ID: {customOrderId}";
            return RedirectToAction("OrdersFeasibility");
        }

        #endregion

        #region Accounts Team (Billing & Receipts)

        public IActionResult BillingList()
        {
            var bills = _db.Bills
                .Include(b => b.Connection)
                    .ThenInclude(c => c.Customer)
                .Include(b => b.Connection)
                    .ThenInclude(c => c.Plan)
                .Include(b => b.Payments)
                    .ThenInclude(p => p.CollectedByEmployee)
                .OrderByDescending(b => b.BillId)
                .ToList();

            ViewBag.ActiveConnections = _db.Connections
                .Include(c => c.Customer)
                .Include(c => c.Plan)
                .Where(c => c.Status == "Active")
                .ToList();

            ViewBag.Employees = _db.Employees.ToList();

            return View(bills);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult GenerateBill(int connectionId, decimal callUsage, decimal replacementCharges, decimal? manualDiscount)
        {
            var connection = _db.Connections
                .Include(c => c.Plan)
                .Include(c => c.Customer)
                .FirstOrDefault(c => c.ConnectionId == connectionId);

            if (connection != null)
            {
                decimal baseRentalVal = connection.Plan != null ? connection.Plan.RentalCharge : 0.00m;

                // Check for Corporate Scheme discount based on customer's total connections
                decimal discountAmt = manualDiscount ?? 0.00m;
                if (discountAmt == 0.00m)
                {
                    int customerConnectionsCount = _db.Connections.Count(c => c.CustomerId == connection.CustomerId && c.Status == "Active");
                    var matchingScheme = _db.CorporateSchemes
                        .Where(s => customerConnectionsCount >= s.MinConnections && customerConnectionsCount <= s.MaxConnections)
                        .OrderByDescending(s => s.DiscountPercentage)
                        .FirstOrDefault();

                    if (matchingScheme != null)
                    {
                        discountAmt = baseRentalVal * (matchingScheme.DiscountPercentage / 100m);
                    }
                }

                var bill = new Bill
                {
                    ConnectionId = connectionId,
                    BillingPeriodStart = DateOnly.FromDateTime(DateTime.Now.AddDays(-30)),
                    BillingPeriodEnd = DateOnly.FromDateTime(DateTime.Now),
                    BaseRental = baseRentalVal,
                    CallUsageCharges = Math.Max(0, callUsage),
                    ReplacementCharges = Math.Max(0, replacementCharges),
                    AppliedDiscount = Math.Max(0, discountAmt),
                    DueDate = DateOnly.FromDateTime(DateTime.Now.AddDays(15)),
                    BillingStatus = "Unpaid"
                };

                _db.Bills.Add(bill);
                _db.SaveChanges();

                TempData["SuccessMessage"] = $"Bill generated successfully for Account {connection.AccountId}!";
            }

            return RedirectToAction("BillingList");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RecordPayment(int billId, decimal amountPaid, string paymentMethod)
        {
            var bill = _db.Bills
                .Include(b => b.Payments)
                .FirstOrDefault(b => b.BillId == billId);

            if (bill != null && amountPaid > 0)
            {
                // Find logged in employee or default
                int? employeeId = null;
                var currentUserIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (int.TryParse(currentUserIdStr, out int userId))
                {
                    var emp = _db.Employees.FirstOrDefault(e => e.UserId == userId);
                    if (emp != null) employeeId = emp.EmployeeId;
                }

                if (!employeeId.HasValue)
                {
                    var fallbackEmp = _db.Employees.FirstOrDefault(e => e.Department == "Accounts" || e.Department == "Admin");
                    employeeId = fallbackEmp?.EmployeeId ?? 1;
                }

                var payment = new Payment
                {
                    BillId = bill.BillId,
                    AmountPaid = amountPaid,
                    PaymentDate = DateTime.Now,
                    PaymentMethod = string.IsNullOrWhiteSpace(paymentMethod) ? "Cash" : paymentMethod,
                    CollectedByEmployeeId = employeeId.Value
                };

                _db.Payments.Add(payment);

                decimal totalPaidSoFar = bill.Payments.Sum(p => p.AmountPaid) + amountPaid;
                decimal expectedTotal = bill.TotalAmount ?? 0m;

                if (totalPaidSoFar >= expectedTotal)
                {
                    bill.BillingStatus = "Paid";
                }
                else
                {
                    bill.BillingStatus = "Partially Paid";
                }

                _db.SaveChanges();
                TempData["SuccessMessage"] = $"Payment of ${amountPaid:F2} recorded for Bill #{bill.BillId}. Status: {bill.BillingStatus}.";
            }

            return RedirectToAction("BillingList");
        }

        #endregion

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
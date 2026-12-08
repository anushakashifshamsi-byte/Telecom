using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Telecom.Models;

namespace Telecom.Controllers
{
    public class UserController : Controller
    {
        private readonly NexusDbContext _db;

        public UserController(NexusDbContext db)
        {
            _db = db;
        }

        // Storefront: browse all packages
        public IActionResult Index()
        {
            var plans = _db.Plans.ToList();
            return View(plans);
        }

        // Customer dashboard
        public IActionResult Dashboard()
        {
            int? currentUserId = null;

            // Check claims first
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(userIdClaim, out int uid))
            {
                currentUserId = uid;
            }
            else
            {
                var userIdCookie = Request.Cookies["NexusUserID"];
                if (int.TryParse(userIdCookie, out int cid))
                {
                    currentUserId = cid;
                }
            }

            if (!currentUserId.HasValue)
            {
                return RedirectToAction("CustomerLogin", "Auth", new { returnUrl = "/User/Dashboard" });
            }

            var customer = _db.Customers
                .Include(c => c.Orders)
                    .ThenInclude(o => o.Plan)
                .Include(c => c.Orders)
                    .ThenInclude(o => o.Store)
                .Include(c => c.Connections)
                    .ThenInclude(cn => cn.Plan)
                .Include(c => c.Connections)
                    .ThenInclude(cn => cn.Product)
                .Include(c => c.Connections)
                    .ThenInclude(cn => cn.Bills)
                .Include(c => c.CustomerFeedbacks)
                .FirstOrDefault(c => c.UserId == currentUserId.Value);

            if (customer == null)
            {
                // Customer might be an employee or user without customer record
                var user = _db.Users.Include(u => u.Role).FirstOrDefault(u => u.UserId == currentUserId.Value);
                if (user != null && user.Role?.RoleName != "Customer")
                {
                    return RedirectToAction("Index", "Home");
                }
                return NotFound("Customer record not found for this user.");
            }

            return View(customer);
        }

        public IActionResult PlaceOrder(int? planId)
        {
            var isAuthenticated = User.Identity?.IsAuthenticated ?? false;
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value ?? "Guest";

            if (!isAuthenticated || userRole == "Guest")
            {
                TempData["ErrorMessage"] = "You must be signed in to your customer account to order a service. Guest orders are not permitted.";
                return RedirectToAction("CustomerLogin", "Auth", new { returnUrl = Url.Action("PlaceOrder", "User", new { planId }) });
            }

            ViewBag.Plans = new SelectList(_db.Plans.ToList(), "PlanId", "PlanName", planId);
            ViewBag.Stores = new SelectList(_db.RetailStores.ToList(), "StoreId", "StoreName");

            var selectedPlan = planId.HasValue ? _db.Plans.Find(planId.Value) : null;
            ViewBag.SelectedPlan = selectedPlan;

            // Pre-fill customer details from authenticated user
            Customer? loggedInCustomer = null;
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(userIdClaim, out int uid))
            {
                loggedInCustomer = _db.Customers.FirstOrDefault(c => c.UserId == uid);
            }
            ViewBag.LoggedInCustomer = loggedInCustomer;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult PlaceOrder(Order orderInput, Customer customerInput)
        {
            var isAuthenticated = User.Identity?.IsAuthenticated ?? false;
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value ?? "Guest";

            if (!isAuthenticated || userRole == "Guest")
            {
                TempData["ErrorMessage"] = "You must be signed in to your customer account to place an order. Guest ordering is disabled.";
                return RedirectToAction("CustomerLogin", "Auth", new { returnUrl = Url.Action("PlaceOrder", "User") });
            }

            int? loggedInUserId = null;
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(userIdClaim, out int uid))
            {
                loggedInUserId = uid;
            }
            else
            {
                var cookieId = Request.Cookies["NexusUserID"];
                if (int.TryParse(cookieId, out int cid)) loggedInUserId = cid;
            }

            if (!loggedInUserId.HasValue)
            {
                TempData["ErrorMessage"] = "Unable to verify your account session. Please log in again.";
                return RedirectToAction("CustomerLogin", "Auth");
            }

            var customer = _db.Customers.FirstOrDefault(c => c.UserId == loggedInUserId.Value);
            if (customer != null)
            {
                // Update contact details if provided
                if (!string.IsNullOrWhiteSpace(customerInput.Phone)) customer.Phone = customerInput.Phone;
                if (!string.IsNullOrWhiteSpace(customerInput.Address)) customer.Address = customerInput.Address;
                if (!string.IsNullOrWhiteSpace(customerInput.CityCode)) customer.CityCode = customerInput.CityCode;
                if (!string.IsNullOrWhiteSpace(customerInput.CnicOrPassport)) customer.CnicOrPassport = customerInput.CnicOrPassport;
                _db.SaveChanges();
            }
            else
            {
                customer = customerInput;
                customer.UserId = loggedInUserId.Value;
                if (string.IsNullOrWhiteSpace(customer.CityCode)) customer.CityCode = "001";
                _db.Customers.Add(customer);
                _db.SaveChanges();
            }

            var chosenPlan = _db.Plans.Find(orderInput.PlanId);
            string connectionType = chosenPlan?.ConnectionType ?? (!string.IsNullOrWhiteSpace(orderInput.ConnectionType) ? orderInput.ConnectionType : "B");

            int currentOrderCount = _db.Orders.Count() + 1;
            string customOrderId = $"{connectionType}{currentOrderCount.ToString("D10")}";

            while (_db.Orders.Any(o => o.CustomOrderId == customOrderId))
            {
                currentOrderCount++;
                customOrderId = $"{connectionType}{currentOrderCount.ToString("D10")}";
            }

            var newOrder = new Order
            {
                CustomOrderId = customOrderId,
                CustomerId = customer.CustomerId,
                StoreId = orderInput.StoreId,
                PlanId = orderInput.PlanId,
                ConnectionType = connectionType,
                OrderDate = DateTime.Now,
                FeasibilityStatus = "Pending",
                OrderStatus = "Processing"
            };

            _db.Orders.Add(newOrder);
            _db.SaveChanges();

            TempData["SuccessMessage"] = $"Your order has been submitted! Tracking ID: {customOrderId}";
            return RedirectToAction("TrackOrder", new { query = customOrderId });
        }

        public IActionResult TrackOrder(string? query, string? searchType = "all", string? connectionType = null)
        {
            var viewModel = new TrackOrderViewModel
            {
                Query = query?.Trim() ?? string.Empty,
                SearchType = searchType ?? "all",
                ConnectionType = connectionType
            };

            if (string.IsNullOrWhiteSpace(query) && string.IsNullOrWhiteSpace(connectionType))
            {
                return View(viewModel);
            }

            var cleanQuery = query?.Trim() ?? "";

            // 1. Direct match by 11-char Order ID or 16-char Account ID
            if (cleanQuery.Length >= 10 && (searchType == "all" || searchType == "id"))
            {
                var directOrder = _db.Orders
                    .Include(o => o.Plan)
                    .Include(o => o.Store)
                    .Include(o => o.Customer)
                    .Include(o => o.Connection)
                    .FirstOrDefault(o => o.CustomOrderId.ToLower() == cleanQuery.ToLower());

                if (directOrder != null)
                {
                    viewModel.Order = directOrder;
                    return View(viewModel);
                }

                var directConnection = _db.Connections
                    .Include(c => c.Plan)
                    .Include(c => c.Customer)
                    .Include(c => c.Product)
                    .Include(c => c.Order)
                    .Include(c => c.Bills)
                    .FirstOrDefault(c => c.AccountId.ToLower() == cleanQuery.ToLower());

                if (directConnection != null)
                {
                    viewModel.Connection = directConnection;
                    return View(viewModel);
                }
            }

            // 2. Advanced Search across Orders & Connections
            var ordersQuery = _db.Orders
                .Include(o => o.Plan)
                .Include(o => o.Store)
                .Include(o => o.Customer)
                .Include(o => o.Connection)
                .AsQueryable();

            var connectionsQuery = _db.Connections
                .Include(c => c.Plan)
                .Include(c => c.Customer)
                .Include(c => c.Product)
                .Include(c => c.Order)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(cleanQuery))
            {
                if (searchType == "name")
                {
                    ordersQuery = ordersQuery.Where(o => o.Customer.FirstName.Contains(cleanQuery) || o.Customer.LastName.Contains(cleanQuery));
                    connectionsQuery = connectionsQuery.Where(c => c.Customer.FirstName.Contains(cleanQuery) || c.Customer.LastName.Contains(cleanQuery));
                }
                else if (searchType == "phone")
                {
                    ordersQuery = ordersQuery.Where(o => o.Customer.Phone.Contains(cleanQuery));
                    connectionsQuery = connectionsQuery.Where(c => c.Customer.Phone.Contains(cleanQuery));
                }
                else
                {
                    // "all" or "id"
                    ordersQuery = ordersQuery.Where(o =>
                        o.CustomOrderId.Contains(cleanQuery) ||
                        o.Customer.FirstName.Contains(cleanQuery) ||
                        o.Customer.LastName.Contains(cleanQuery) ||
                        o.Customer.Phone.Contains(cleanQuery));

                    connectionsQuery = connectionsQuery.Where(c =>
                        c.AccountId.Contains(cleanQuery) ||
                        c.Customer.FirstName.Contains(cleanQuery) ||
                        c.Customer.LastName.Contains(cleanQuery) ||
                        c.Customer.Phone.Contains(cleanQuery));
                }
            }

            if (!string.IsNullOrWhiteSpace(connectionType))
            {
                ordersQuery = ordersQuery.Where(o => o.ConnectionType == connectionType);
                connectionsQuery = connectionsQuery.Where(c => c.Plan.ConnectionType == connectionType);
            }

            viewModel.OrdersList = ordersQuery.OrderByDescending(o => o.OrderId).Take(20).ToList();
            viewModel.ConnectionsList = connectionsQuery.OrderByDescending(c => c.ConnectionId).Take(20).ToList();

            if (viewModel.OrdersList.Count == 1 && viewModel.ConnectionsList.Count == 0)
            {
                viewModel.Order = viewModel.OrdersList.First();
            }
            else if (viewModel.ConnectionsList.Count == 1 && viewModel.OrdersList.Count == 0)
            {
                viewModel.Connection = viewModel.ConnectionsList.First();
            }
            else if (!viewModel.OrdersList.Any() && !viewModel.ConnectionsList.Any())
            {
                viewModel.Message = $"No active records matched your search query '{cleanQuery}'.";
            }

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SubmitFeedback(int customerId, string subject, string message)
        {
            if (!string.IsNullOrWhiteSpace(subject) && !string.IsNullOrWhiteSpace(message))
            {
                var feedback = new CustomerFeedback
                {
                    CustomerId = customerId,
                    Subject = subject.Trim(),
                    Message = message.Trim(),
                    SubmittedDate = DateTime.Now
                };

                _db.CustomerFeedbacks.Add(feedback);
                _db.SaveChanges();

                TempData["FeedbackSuccess"] = "Thank you! Your feedback/enquiry has been submitted to customer service.";
            }

            return RedirectToAction("Dashboard");
        }
    }
}
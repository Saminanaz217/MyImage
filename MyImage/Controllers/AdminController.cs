using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyImage.Models;
using MyImage.Models.ViewModels;
using System;
using System.Linq;
using System.Threading.Tasks;
using MyImage.Filters;
using Microsoft.AspNetCore.Authorization;

namespace MyImage.Controllers
{
    [AdminSession]
    public class AdminController : Controller
    {
        private readonly MyImageContext _Db;

        public AdminController(MyImageContext context)
        {
            _Db = context;
        }


        // Signup Page
        [AllowAnonymous]
        public IActionResult Signup()
        {
            return View();
        }

        // Signup Save
        [HttpPost]
        [AllowAnonymous]
        public IActionResult Signup(Admin obj)
        {
            if (ModelState.IsValid)
            {
                _Db.Admins.Add(obj);
                _Db.SaveChanges();

                return RedirectToAction("Login");
            }

            return View();
        }


        // Login Page
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }


        // Login Check
        [HttpPost]
        [AllowAnonymous]
        public IActionResult Login(string email, string password)
        {
            var admin = _Db.Admins.FirstOrDefault(x =>
                x.Email == email &&
                x.Password == password
            );

            if (admin != null)
            {
                HttpContext.Session.SetString("AdminId",
                    admin.AdminId.ToString());

                HttpContext.Session.SetString("AdminName",
                    admin.FullName);

                return RedirectToAction("Dashboard");
            }

            ViewBag.Message = "Invalid Email or Password";
            return View();
        }


        // Dashboard (Async, strongly-typed ViewModel, with exception handling)
        public async Task<IActionResult> Dashboard()
        {
            var viewModel = new AdminDashboardViewModel();
            try
            {
                viewModel.TotalUsers = await _Db.Users.CountAsync();
                viewModel.TotalOrders = await _Db.Orders.CountAsync();
                viewModel.TotalPayments = await _Db.Payments.CountAsync();
                viewModel.TotalPaymentAmount = await _Db.Payments.SumAsync(p => (decimal?)p.Order.TotalAmount ??0);
                viewModel.RecentUsers = await _Db.Users.OrderByDescending(u => u.CreatedAt).Take(5).ToListAsync();
                viewModel.RecentOrders = await _Db.Orders
                                     .OrderByDescending(x => x.OrderId)
                                     .Take(5)
                                     .ToListAsync();
                viewModel.RecentPayments = await _Db.Payments
                                     .OrderByDescending(x => x.PaymentId)
                                     .Take(5)
                                     .ToListAsync();
            }
            catch (Exception)
            {
                // Log the exception (logging not shown here)
                ModelState.AddModelError(string.Empty, "An error occurred while loading dashboard data.");
            }
            return View(viewModel);
        }


        // Logout
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();

            return RedirectToAction("Login");
        }

        //PrintSize CRUD
        public IActionResult PrintSize()
        {
            var data = _Db.PrintSizes.ToList();
            return View(data);
        }

        public IActionResult AddPrintSize()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddPrintSize(PrintSize obj)
        {
            if (!ModelState.IsValid)
            {
                return View(obj);
            }

            _Db.PrintSizes.Add(obj);
            _Db.SaveChanges();

            return RedirectToAction("PrintSize");
        }
        public IActionResult EditPrintSize(int id)
        {
            var data = _Db.PrintSizes.Find(id);

            if (data == null) return NotFound();

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditPrintSize(PrintSize obj)
        {
            if (!ModelState.IsValid)
            {
                return View(obj);
            }

            _Db.PrintSizes.Update(obj);
            _Db.SaveChanges();

            return RedirectToAction("PrintSize");
        }

        public IActionResult DeletePrintSize(int id)
        {
            var data = _Db.PrintSizes.Find(id);

            if (data == null)
            {
                TempData["ErrorMsg"] = "Print size not found.";
                return RedirectToAction("PrintSize");
            }

            // If there are related order details, prevent deletion
            var hasDetails = _Db.OrderDetails.Any(od => od.SizeId == id);
            if (hasDetails)
            {
                TempData["ErrorMsg"] = "Cannot delete size because it is used in existing orders.";
                return RedirectToAction("PrintSize");
            }

            _Db.PrintSizes.Remove(data);
            _Db.SaveChanges();

            TempData["SuccessMsg"] = "Print size deleted.";
            return RedirectToAction("PrintSize");
        }

        //PrintSize CRUD
    }
}
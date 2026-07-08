using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyImage.Models;
using System.Linq;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using System.IO;

namespace MyImage.Controllers
{
    public class HomeController : Controller
    {
        private readonly MyImageContext _Db;
        private readonly IWebHostEnvironment _env;

        public HomeController(MyImageContext context, IWebHostEnvironment env)
        {
            _Db = context;
            _env = env;
        }

        public async Task<IActionResult> MyOrders()
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (userIdStr == null) return RedirectToAction("Login");
            int userId = int.Parse(userIdStr);

            var orders = await _Db.Orders
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            ViewBag.Username = HttpContext.Session.GetString("UserName");
            return View(orders);
        }

        // ─── Signup ───
        public IActionResult Signup()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Signup(User obj)
        {
            if (ModelState.IsValid)
            {
                _Db.Users.Add(obj);
                _Db.SaveChanges();
                return RedirectToAction("Login");
            }
            return View();
        }

        // ─── Login ───
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Login(string email, string password)
        {
            var user = _Db.Users.FirstOrDefault(y =>
                y.Email == email &&
                y.Password == password
            );

            if (user != null)
            {
                HttpContext.Session.SetString("UserId", user.UserId.ToString());
                HttpContext.Session.SetString("UserName", user.FullName);
                return RedirectToAction("Index");
            }

            ViewBag.Message = "Invalid Email or Password";
            return View();
        }

        // ─── Logout ───
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        // ─── User List ───
        public async Task<IActionResult> List()
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (userIdStr == null) return RedirectToAction("Login");
            int userId = int.Parse(userIdStr);

            var orders = await _Db.Orders
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            ViewBag.Username = HttpContext.Session.GetString("UserName");
            return View(orders);
        }

        // ─── User Details ───
        public async Task<IActionResult> Details(int id)
        {
            var user = await _Db.Users.FindAsync(id);
            if (user == null) return NotFound();
            return View(user);
        }

        // ─── User Delete ───
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _Db.Users.FindAsync(id);
            if (user != null)
            {
                _Db.Remove(user);
                await _Db.SaveChangesAsync();
                TempData["SuccessMsg"] = "Data Delete Successfully";
                return RedirectToAction("List");
            }
            else
            {
                TempData["ErrorMsg"] = "Data Not Found";
            }
            return View();
        }

        // ─── Home Index ───
        public async Task<IActionResult> Index()
        {
            var printSizes = await _Db.PrintSizes.OrderBy(p => p.SizeName).ToListAsync();
            return View(printSizes);
        }

        // Add missing actions referenced by the navbar
        public IActionResult HowItWorks()
        {
            // Return the existing view if present
            return View();
        }

        public async Task<IActionResult> PrintSizes()
        {
            // Return the list of print sizes to the view
            var sizes = await _Db.PrintSizes.OrderBy(p => p.SizeName).ToListAsync();
            return View(sizes);
        }

        public IActionResult WhyUs()
        {
            // If there's no dedicated view, redirect to HowItWorks for now
            return RedirectToAction("HowItWorks");
        }

        // ─── Products (Order Builder) ───
        public IActionResult Products()
        {
            if (HttpContext.Session.GetString("UserId") == null)
                return RedirectToAction("Login");

            var printSizes = _Db.PrintSizes.ToList();

            ViewBag.SizesJson = JsonSerializer.Serialize(
                printSizes.Select(s => new {
                    id = s.SizeId.ToString(),
                    label = s.SizeName,
                    price = s.Price
                })
            );

            ViewBag.Username = HttpContext.Session.GetString("UserName");
            return View(printSizes);
        }

        // ─── 👉 NAYA: Temp Upload (photo select hote hi turant call hota hai) ───
        [HttpPost]
        public async Task<IActionResult> UploadTemp(IFormFile file)
        {
            if (HttpContext.Session.GetString("UserId") == null)
                return Unauthorized();

            if (file == null || file.Length == 0)
                return BadRequest(new { message = "No file received" });

            // Sirf JPEG allow karein
            var allowedTypes = new[] { "image/jpeg", "image/jpg" };
            if (!allowedTypes.Contains(file.ContentType.ToLower()))
                return BadRequest(new { message = "Only JPEG files allowed" });

            // Max size check (e.g. 15MB)
            if (file.Length > 15 * 1024 * 1024)
                return BadRequest(new { message = "File too large (max 15MB)" });

            var userIdStr = HttpContext.Session.GetString("UserId");
            var tempFolder = Path.Combine(_env.WebRootPath, "temp_uploads", userIdStr);
            if (!Directory.Exists(tempFolder))
                Directory.CreateDirectory(tempFolder);

            // Unique naam — duplicate filenames avoid karne ke liye
            var ext = Path.GetExtension(file.FileName);
            var uniqueFileName = $"{Guid.NewGuid()}{ext}";
            var savePath = Path.Combine(tempFolder, uniqueFileName);

            using (var stream = new FileStream(savePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return Ok(new { fileName = uniqueFileName, originalName = file.FileName });
        }

        // ─── Checkout GET ───
        public IActionResult Checkout()
        {
            if (HttpContext.Session.GetString("UserId") == null)
                return RedirectToAction("Login");

            ViewBag.Username = HttpContext.Session.GetString("UserName");
            return View();
        }

        // ─── Place Order POST ───
        [HttpPost]
        public async Task<IActionResult> PlaceOrder(
            string ShippingAddress,
            string PaymentMethod,
            decimal TotalAmount,
            string OrderItems,
            string? CardNumber)
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (userIdStr == null) return RedirectToAction("Login");
            int userId = int.Parse(userIdStr);

            // 1. Order save karo
            var order = new Order
            {
                UserId          = userId,
                OrderDate       = DateTime.Now,
                TotalAmount     = TotalAmount,
                PaymentMethod   = PaymentMethod,
                ShippingAddress = ShippingAddress,
                OrderStatus     = "Pending"
            };
            _Db.Orders.Add(order);
            await _Db.SaveChangesAsync();

            // 2. Order ka permanent folder banayein
            var orderFolder = Path.Combine(_env.WebRootPath, "uploads", $"order_{order.OrderId}");
            Directory.CreateDirectory(orderFolder);

            var tempFolder = Path.Combine(_env.WebRootPath, "temp_uploads", userIdStr);

            // 3. JSON parse karo
            var items = JsonSerializer.Deserialize<List<OrderItemDto>>(
                OrderItems,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
            );

            if (items != null)
            {
                foreach (var item in items)
                {
                    // 👉 item.FileName ab TEMP GUID filename hai (jo UploadTemp ne return kiya tha)
                    var tempPath = Path.Combine(tempFolder, item.FileName);
                    var finalFileName = item.FileName;
                    var finalPath = Path.Combine(orderFolder, finalFileName);

                    if (System.IO.File.Exists(tempPath))
                    {
                        System.IO.File.Move(tempPath, finalPath, overwrite: true);
                    }
                    // Agar file na mile to bhi DB record ban jayega, lekin FilePath dead ho ga.
                    // Chahen to yahan continue; laga kar us item ko skip bhi kar sakte hain.

                    var photo = new Photo
                    {
                        OrderId    = order.OrderId,
                        FileName   = item.OriginalFileName ?? finalFileName,
                        FilePath   = $"uploads/order_{order.OrderId}/{finalFileName}",
                        UploadDate = DateTime.Now
                    };
                    _Db.Photos.Add(photo);
                    await _Db.SaveChangesAsync();

                    // 4. OrderDetail — har size ke liye
                    if (item.Sizes != null)
                    {
                        foreach (var s in item.Sizes)
                        {
                            var printSize = await _Db.PrintSizes
                                .FirstOrDefaultAsync(p => p.SizeName == s.Size);

                            if (printSize == null) continue;

                            var detail = new OrderDetail
                            {
                                OrderId   = order.OrderId,
                                PhotoId   = photo.PhotoId,
                                SizeId    = printSize.SizeId,
                                Quantity  = s.Qty,
                                UnitPrice = s.UnitPrice,
                                SubTotal  = s.UnitPrice * s.Qty
                            };
                            _Db.OrderDetails.Add(detail);
                        }
                    }
                }
                await _Db.SaveChangesAsync();
            }

            // 5. Payment save karo
            var payment = new Payment
            {
                OrderId       = order.OrderId,
                PaymentMethod = PaymentMethod,
                CardNumber    = PaymentMethod == "CreditCard" ? CardNumber : null,
                PaymentStatus = PaymentMethod == "BranchPayment" ? "Pending" : "Completed",
                PaymentDate   = DateTime.Now
            };
            _Db.Payments.Add(payment);
            await _Db.SaveChangesAsync();

            TempData["OrderId"]    = order.OrderId;
            TempData["SuccessMsg"] = $"Order #{order.OrderId} successfully place ho gaya!";

            return RedirectToAction("OrderConfirmation");
        }

        // ─── Order Confirmation ───
        public IActionResult OrderConfirmation()
        {
            if (HttpContext.Session.GetString("UserId") == null)
                return RedirectToAction("Login");

            ViewBag.OrderId = TempData["OrderId"];
            ViewBag.Msg     = TempData["SuccessMsg"];
            return View();
        }

        // ─── Edit Order (GET) ───
        public async Task<IActionResult> EditOrder(int id)
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (userIdStr == null) return RedirectToAction("Login");
            int userId = int.Parse(userIdStr);

            var order = await _Db.Orders.FirstOrDefaultAsync(o => o.OrderId == id);
            if (order == null)
            {
                TempData["ErrorMsg"] = "Order not found.";
                return RedirectToAction("List");
            }

            if (order.UserId != userId)
            {
                TempData["ErrorMsg"] = "You are not authorized to edit this order.";
                return RedirectToAction("List");
            }

            if (!string.Equals(order.OrderStatus, "Pending", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMsg"] = "Only pending orders can be edited.";
                return RedirectToAction("List");
            }

            var details = await _Db.OrderDetails
                .Where(d => d.OrderId == id)
                .Include(d => d.Photo)
                .Include(d => d.Size)
                .ToListAsync();

            var vm = new EditOrderViewModel
            {
                OrderId = order.OrderId,
                ShippingAddress = order.ShippingAddress,
                TotalAmount = order.TotalAmount,
                Details = details.Select(d => new EditOrderDetailDto
                {
                    DetailId = d.DetailId,
                    PhotoFileName = d.Photo?.FileName ?? "",
                    PhotoPath = d.Photo?.FilePath ?? "",
                    SizeName = d.Size?.SizeName ?? "",
                    Quantity = d.Quantity,
                    UnitPrice = d.UnitPrice,
                    SubTotal = d.SubTotal
                }).ToList()
            };

            ViewBag.Username = HttpContext.Session.GetString("UserName");
            return View(vm);
        }

        // ─── Edit Order (POST) ───
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditOrder(EditOrderViewModel model)
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (userIdStr == null) return RedirectToAction("Login");
            int userId = int.Parse(userIdStr);

            var order = await _Db.Orders.FirstOrDefaultAsync(o => o.OrderId == model.OrderId);
            if (order == null)
            {
                TempData["ErrorMsg"] = "Order not found.";
                return RedirectToAction("List");
            }

            if (order.UserId != userId)
            {
                TempData["ErrorMsg"] = "You are not authorized to edit this order.";
                return RedirectToAction("List");
            }

            if (!string.Equals(order.OrderStatus, "Pending", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMsg"] = "Only pending orders can be edited.";
                return RedirectToAction("List");
            }

            order.ShippingAddress = model.ShippingAddress;

            decimal newTotal = 0m;

            if (model.Details != null)
            {
                foreach (var d in model.Details)
                {
                    var detail = await _Db.OrderDetails.FirstOrDefaultAsync(x => x.DetailId == d.DetailId && x.OrderId == order.OrderId);
                    if (detail == null) continue;

                    detail.Quantity = d.Quantity;
                    detail.SubTotal = d.Quantity * detail.UnitPrice;

                    newTotal += detail.SubTotal;
                }
            }

            order.TotalAmount = newTotal;

            await _Db.SaveChangesAsync();

            TempData["SuccessMsg"] = $"Order #{order.OrderId} updated successfully.";
            return RedirectToAction("List");
        }

        // ─── Delete Order (POST) ───
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (userIdStr == null) return RedirectToAction("Login");
            int userId = int.Parse(userIdStr);

            var order = await _Db.Orders
                .Where(o => o.OrderId == id)
                .Include(o => o.OrderDetails)
                .Include(o => o.Payments)
                .Include(o => o.Photos)
                .FirstOrDefaultAsync();

            if (order == null)
            {
                TempData["ErrorMsg"] = "Order not found.";
                return RedirectToAction("List");
            }

            if (order.UserId != userId)
            {
                TempData["ErrorMsg"] = "You are not authorized to delete this order.";
                return RedirectToAction("List");
            }

            if (!string.Equals(order.OrderStatus, "Pending", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMsg"] = "Only pending orders can be deleted.";
                return RedirectToAction("List");
            }

            if (order.OrderDetails != null && order.OrderDetails.Any())
            {
                _Db.OrderDetails.RemoveRange(order.OrderDetails);
            }

            if (order.Payments != null && order.Payments.Any())
            {
                _Db.Payments.RemoveRange(order.Payments);
            }

            if (order.Photos != null && order.Photos.Any())
            {
                foreach (var photo in order.Photos)
                {
                    try
                    {
                        if (!string.IsNullOrEmpty(photo.FilePath))
                        {
                            var filePath = photo.FilePath.Replace('/', Path.DirectorySeparatorChar);
                            var fullPath = Path.Combine(_env.WebRootPath ?? "wwwroot", filePath);
                            if (System.IO.File.Exists(fullPath))
                            {
                                System.IO.File.Delete(fullPath);
                            }
                        }
                    }
                    catch
                    {
                        // ignore file delete errors
                    }
                }

                _Db.Photos.RemoveRange(order.Photos);
            }

            _Db.Orders.Remove(order);

            await _Db.SaveChangesAsync();

            TempData["SuccessMsg"] = $"Order #{order.OrderId} deleted successfully.";
            return RedirectToAction("List");
        }

        // POST: Delete single order detail (from EditOrder page)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteOrderDetail(int detailId, int orderId)
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (userIdStr == null) return RedirectToAction("Login");
            int userId = int.Parse(userIdStr);

            var detail = await _Db.OrderDetails
                .Include(d => d.Photo)
                .Include(d => d.Order)
                .FirstOrDefaultAsync(d => d.DetailId == detailId && d.OrderId == orderId);

            if (detail == null)
            {
                TempData["ErrorMsg"] = "Order item not found.";
                return RedirectToAction("EditOrder", new { id = orderId });
            }

            var order = detail.Order;
            if (order == null)
            {
                TempData["ErrorMsg"] = "Order not found.";
                return RedirectToAction("List");
            }

            if (order.UserId != userId)
            {
                TempData["ErrorMsg"] = "You are not authorized to modify this order.";
                return RedirectToAction("List");
            }

            if (!string.Equals(order.OrderStatus, "Pending", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMsg"] = "Only pending orders can be modified.";
                return RedirectToAction("EditOrder", new { id = orderId });
            }

            // Remove the detail
            _Db.OrderDetails.Remove(detail);

            // If the photo exists and is not referenced by other details, remove it
            var photo = detail.Photo;
            if (photo != null)
            {
                var otherRefs = await _Db.OrderDetails.AnyAsync(d => d.PhotoId == photo.PhotoId && d.DetailId != detail.DetailId);
                if (!otherRefs)
                {
                    try
                    {
                        if (!string.IsNullOrEmpty(photo.FilePath))
                        {
                            var filePath = photo.FilePath.Replace('/', Path.DirectorySeparatorChar);
                            var fullPath = Path.Combine(_env.WebRootPath ?? "wwwroot", filePath);
                            if (System.IO.File.Exists(fullPath))
                            {
                                System.IO.File.Delete(fullPath);
                            }
                        }
                    }
                    catch
                    {
                        // ignore file delete errors
                    }

                    _Db.Photos.Remove(photo);
                }
            }

            // Recalculate order total
            await _Db.SaveChangesAsync();

            var remainingTotal = await _Db.OrderDetails
                .Where(d => d.OrderId == orderId)
                .SumAsync(d => (decimal?)d.SubTotal) ??0m;

            order.TotalAmount = remainingTotal;
            await _Db.SaveChangesAsync();

            TempData["SuccessMsg"] = "Order item removed successfully.";
            return RedirectToAction("EditOrder", new { id = orderId });
        }

        // ─── Error ───
        [ResponseCache(Duration =0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }

    // ─── DTOs ───
    public class OrderItemDto
    {
        public string FileName { get; set; } = ""; // Temp GUID filename (UploadTemp se aaya)
        public string? OriginalFileName { get; set; } // User ka asal filename (DB display ke liye)
        public List<SizeDto> Sizes { get; set; } = new();
    }

    public class SizeDto
    {
        public string Size { get; set; } = "";
        public int Qty { get; set; }
        public decimal UnitPrice { get; set; }
    }
}
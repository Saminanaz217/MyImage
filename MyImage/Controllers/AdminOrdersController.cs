using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyImage.Models;
using System.Threading.Tasks;
using System.Linq;
using MyImage.Filters;
using System.IO;

namespace MyImage.Controllers
{
    [AdminSession]
    public class AdminOrdersController : Controller
    {
        private readonly MyImageContext _context;
        private readonly IWebHostEnvironment _env;

        public AdminOrdersController(MyImageContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: AdminOrders
        public async Task<IActionResult> Index()
        {
      var orders = await _context.Orders.Include(o => o.User).ToListAsync();
   return View(orders);
   }

        // GET: AdminOrders/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.Photos)              // ?? Photos load karo
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null) return NotFound();

            return View(order);
        }
        public async Task<IActionResult> DownloadPhoto(int id)
        {
            var photo = await _context.Photos.FindAsync(id);
            if (photo == null) return NotFound();

            var fullPath = Path.Combine(_env.WebRootPath, photo.FilePath.Replace('/', Path.DirectorySeparatorChar));

            if (!System.IO.File.Exists(fullPath))
                return NotFound("File not found on server.");

            var contentType = "image/jpeg";
            var bytes = await System.IO.File.ReadAllBytesAsync(fullPath);

            return File(bytes, contentType, photo.FileName);
        }

        // GET: AdminOrders/Create
        public IActionResult Create()
  {
 ViewBag.Users = _context.Users.ToList();
   return View();
        }

  // POST: AdminOrders/Create
    [HttpPost]
        [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("UserId,OrderDate,TotalAmount,PaymentMethod,ShippingAddress,OrderStatus")] Order order)
        {
       if (ModelState.IsValid)
  {
 _context.Add(order);
     await _context.SaveChangesAsync();
 return RedirectToAction(nameof(Index));
      }
      ViewBag.Users = _context.Users.ToList();
   return View(order);
   }

   // GET: AdminOrders/Edit/5
  public async Task<IActionResult> Edit(int? id)
   {
   if (id == null) return NotFound();
       var order = await _context.Orders.FindAsync(id);
 if (order == null) return NotFound();
        ViewBag.Users = _context.Users.ToList();
 return View(order);
  }

        // POST: AdminOrders/Edit/5
    [HttpPost]
   [ValidateAntiForgeryToken]
  public async Task<IActionResult> Edit(int id, [Bind("OrderId,UserId,OrderDate,TotalAmount,PaymentMethod,ShippingAddress,OrderStatus")] Order order)
   {
   if (id != order.OrderId) return NotFound();
        if (ModelState.IsValid)
       {
     try
 {
     _context.Update(order);
     await _context.SaveChangesAsync();
 }
       catch (DbUpdateConcurrencyException)
      {
     if (!OrderExists(order.OrderId)) return NotFound();
     else throw;
       }
 return RedirectToAction(nameof(Index));
   }
   ViewBag.Users = _context.Users.ToList();
      return View(order);
  }

  // GET: AdminOrders/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
  if (id == null) return NotFound();
   var order = await _context.Orders.Include(o => o.User).FirstOrDefaultAsync(m => m.OrderId == id);
 if (order == null) return NotFound();
  return View(order);
    }

        // POST: AdminOrders/Delete/5
   [HttpPost, ActionName("Delete")]
   [ValidateAntiForgeryToken]
  public async Task<IActionResult> DeleteConfirmed(int OrderId)
 {
 var order = await _context.Orders
 .Include(o => o.OrderDetails)
 .Include(o => o.Payments)
 .Include(o => o.Photos)
 .FirstOrDefaultAsync(o => o.OrderId == OrderId);

 if (order != null)
 {
 if (order.OrderDetails != null && order.OrderDetails.Any())
 {
 _context.OrderDetails.RemoveRange(order.OrderDetails);
 }

 if (order.Payments != null && order.Payments.Any())
 {
 _context.Payments.RemoveRange(order.Payments);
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

 _context.Photos.RemoveRange(order.Photos);
 }

 _context.Orders.Remove(order);
 await _context.SaveChangesAsync();
 }

 return RedirectToAction(nameof(Index));
 }

 private bool OrderExists(int id)
 {
 return _context.Orders.Any(e => e.OrderId == id);
 }
 }
}

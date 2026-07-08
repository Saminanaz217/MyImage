using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyImage.Models;
using System.Threading.Tasks;
using System.Linq;
using MyImage.Filters;

namespace MyImage.Controllers
{
    [AdminSession]
    public class AdminPaymentsController : Controller
    {
        private readonly MyImageContext _context;
    public AdminPaymentsController(MyImageContext context)
    {
        _context = context;
    }

    // GET: AdminPayments
    public async Task<IActionResult> Index()
   {
   var payments = await _context.Payments
    .Include(p => p.Order)
    .ThenInclude(o => o.User)
    .ToListAsync();
   return View(payments);
   }

   // GET: AdminPayments/Details/5
    public async Task<IActionResult> Details(int? id)
    {
  if (id == null) return NotFound();
        var payment = await _context.Payments
    .Include(p => p.Order)
    .ThenInclude(o => o.User)
    .FirstOrDefaultAsync(m => m.PaymentId == id);
  if (payment == null) return NotFound();
       return View(payment);
  }

        // GET: AdminPayments/Create
    public IActionResult Create()
  {
 ViewBag.Orders = _context.Orders.ToList();
   return View();
    }

        // POST: AdminPayments/Create
   [HttpPost]
  [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("OrderId,PaymentMethod,CardNumber,PaymentStatus,PaymentDate")] Payment payment)
   {
   if (ModelState.IsValid)
      {
      _context.Add(payment);
 await _context.SaveChangesAsync();
      return RedirectToAction(nameof(Index));
 }
 ViewBag.Orders = _context.Orders.ToList();
   return View(payment);
        }

   // GET: AdminPayments/Edit/5
    public async Task<IActionResult> Edit(int? id)
  {
 if (id == null) return NotFound();
      var payment = await _context.Payments.FindAsync(id);
   if (payment == null) return NotFound();
      ViewBag.Orders = _context.Orders.ToList();
       return View(payment);
        }

   // POST: AdminPayments/Edit/5
    [HttpPost]
   [ValidateAntiForgeryToken]
  public async Task<IActionResult> Edit(int id, [Bind("PaymentId,OrderId,PaymentMethod,CardNumber,PaymentStatus,PaymentDate")] Payment payment)
    {
  if (id != payment.PaymentId) return NotFound();
  if (ModelState.IsValid)
       {
     try
      {
     _context.Update(payment);
     await _context.SaveChangesAsync();
 }
       catch (DbUpdateConcurrencyException)
      {
     if (!PaymentExists(payment.PaymentId)) return NotFound();
 else throw;
 }
      return RedirectToAction(nameof(Index));
 }
 ViewBag.Orders = _context.Orders.ToList();
   return View(payment);
        }

   // GET: AdminPayments/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
  if (id == null) return NotFound();
        var payment = await _context.Payments
    .Include(p => p.Order)
    .ThenInclude(o => o.User)
    .FirstOrDefaultAsync(m => m.PaymentId == id);
  if (payment == null) return NotFound();
       return View(payment);
        }

   // POST: AdminPayments/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
    {
  var payment = await _context.Payments.FindAsync(id);
   if (payment != null)
       {
     _context.Payments.Remove(payment);
 await _context.SaveChangesAsync();
       }
       return RedirectToAction(nameof(Index));
  }

  private bool PaymentExists(int id)
        {
       return _context.Payments.Any(e => e.PaymentId == id);
  }
    }
}

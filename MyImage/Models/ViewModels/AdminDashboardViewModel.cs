using System.Collections.Generic;
using MyImage.Models;

namespace MyImage.Models.ViewModels
{
 /// <summary>
 /// ViewModel for Admin Dashboard summary and recent records.
 /// </summary>
 public class AdminDashboardViewModel
 {
 public int TotalUsers { get; set; }
 public int TotalOrders { get; set; }
 public int TotalPayments { get; set; }
 public decimal TotalPaymentAmount { get; set; }
 public List<User> RecentUsers { get; set; } = new();
 public List<Order> RecentOrders { get; set; } = new();
 public List<Payment> RecentPayments { get; set; } = new();
 }
}

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MyImage.Models
{
 public class EditOrderViewModel
 {
 public int OrderId { get; set; }

 [Required]
 public string ShippingAddress { get; set; } = "";

 public decimal TotalAmount { get; set; }

 public List<EditOrderDetailDto> Details { get; set; } = new();
 }

 public class EditOrderDetailDto
 {
 public int DetailId { get; set; }
 public string PhotoFileName { get; set; } = "";
 public string PhotoPath { get; set; } = "";
 public string SizeName { get; set; } = "";
 public int Quantity { get; set; }
 public decimal UnitPrice { get; set; }
 public decimal SubTotal { get; set; }
 }
}

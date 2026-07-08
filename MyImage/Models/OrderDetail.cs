using System;
using System.Collections.Generic;

namespace MyImage.Models;

public partial class OrderDetail
{
    public int DetailId { get; set; }

    public int OrderId { get; set; }

    public int PhotoId { get; set; }

    public int SizeId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal SubTotal { get; set; }

    public virtual Order Order { get; set; } = null!;

    public virtual Photo Photo { get; set; } = null!;

    public virtual PrintSize Size { get; set; } = null!;
}

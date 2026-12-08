using System;
using System.Collections.Generic;

namespace Telecom.Models;

public partial class Product
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = null!;

    public string ProductType { get; set; } = null!;

    public int? QuantityInStock { get; set; }

    public int? VendorId { get; set; }

    public virtual ICollection<Connection> Connections { get; set; } = new List<Connection>();

    public virtual Vendor? Vendor { get; set; }
}

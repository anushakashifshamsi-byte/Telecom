using System;
using System.Collections.Generic;

namespace Telecom.Models;

public partial class RetailStore
{
    public int StoreId { get; set; }

    public string StoreName { get; set; } = null!;

    public string CityCode { get; set; } = null!;

    public string City { get; set; } = null!;

    public string Address { get; set; } = null!;

    public string ContactPhone { get; set; } = null!;

    public virtual ICollection<Employee> Employees { get; set; } = new List<Employee>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}

using System;
using System.Collections.Generic;

namespace Telecom.Models;

public partial class CorporateScheme
{
    public int SchemeId { get; set; }

    public int MinConnections { get; set; }

    public int MaxConnections { get; set; }

    public decimal DiscountPercentage { get; set; }
}

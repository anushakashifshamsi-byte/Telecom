using System.Collections.Generic;

namespace Telecom.Models
{
    public class TrackOrderViewModel
    {
        public string Query { get; set; } = string.Empty;
        public string SearchType { get; set; } = "all"; // all, id, name, phone, type
        public string? ConnectionType { get; set; }

        public Order? Order { get; set; }
        public Connection? Connection { get; set; }

        public List<Order> OrdersList { get; set; } = new List<Order>();
        public List<Connection> ConnectionsList { get; set; } = new List<Connection>();

        public string? Message { get; set; }
    }
}

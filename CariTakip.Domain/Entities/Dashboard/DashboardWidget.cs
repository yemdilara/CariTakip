using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CariTakip.Domain.Entities.Dashboard
{
    public class DashboardWidget
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string UserId { get; set; } = default!;
        public string WidgetType { get; set; } = default!; // "SalesChart", "StockAlert", "CashFlow"
        public string Title { get; set; } = default!;
        public int Position { get; set; }
        public int Width { get; set; } = 4;
        public int Height { get; set; } = 3;
        public string? Configuration { get; set; } // JSON config
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}

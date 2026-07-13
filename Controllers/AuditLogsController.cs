using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportEquipment.Mvc.Data;
using System.Linq;
using System.Threading.Tasks;
using SportEquipment.Mvc.ViewModels;

namespace SportEquipment.Mvc.Controllers
{
    // Chặn chặt ngay từ Controller: Chỉ Admin mới được vào đây
    [Authorize(Policy = "CanViewAuditLog")]
    public class AuditLogsController : Controller
    {
        private readonly AppDbContext _context;

        public AuditLogsController(AppDbContext context) => _context = context;

        public async Task<IActionResult> Index(AuditLogSearchViewModel request)
        {
            var today = DateTime.Today;

            // 1. Dashboard: đếm số liệu (Dùng AsNoTracking theo yêu cầu)
            request.AccessDeniedToday = await _context.AuditLogs.AsNoTracking()
                .CountAsync(l => l.CreatedAt >= today && l.Action == "AccessDenied");
            
            // ... (các đếm khác tương tự như hướng dẫn trước)

            // 2. Filter: Dùng LINQ thuần (Không nối chuỗi SQL)
            var query = _context.AuditLogs.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(request.UserName))
                query = query.Where(l => l.UserName != null && l.UserName.Contains(request.UserName));
            
            if (!string.IsNullOrWhiteSpace(request.Action))
                query = query.Where(l => l.Action == request.Action);

            // 3. Thực thi
            request.Logs = await query.OrderByDescending(l => l.CreatedAt).ToListAsync();
            
            return View(request);
        }
    }
}
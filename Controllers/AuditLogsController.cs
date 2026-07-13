using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportEquipment.Mvc.Data;
using System.Linq;
using System.Threading.Tasks;

namespace SportEquipment.Mvc.Controllers
{
    // Chặn chặt ngay từ Controller: Chỉ Admin mới được vào đây
    [Authorize(Policy = "CanViewAuditLog")] 
    public class AuditLogsController : Controller
    {
        private readonly AppDbContext _context;

        public AuditLogsController(AppDbContext context)
        {
            _context = context;
        }

        // Đã sửa Task thành Task<IActionResult>
        public async Task<IActionResult> Index()
        {
            var logs = await _context.AuditLogs
                                     .AsNoTracking()
                                     .OrderByDescending(l => l.CreatedAt)
                                     .ToListAsync();
            return View(logs);
        }
    }
}
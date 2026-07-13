using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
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
            // 1. Nếu request rỗng (mới vào trang), tự động tạo mới để không bị lỗi
            request ??= new AuditLogSearchViewModel();

            var today = DateTime.UtcNow.Date;
            var tomorrow = today.AddDays(1);

            var allLogs = await _context.AuditLogs
                .AsNoTracking()
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync();

            ViewBag.RawAuditLogCount = allLogs.Count;

            var filteredLogs = allLogs.AsEnumerable();

            // 2. Lọc dữ liệu
            if (!string.IsNullOrEmpty(request.LogAction))
            {
                filteredLogs = filteredLogs.Where(l => l.Action == request.LogAction);
            }
            
            if (!string.IsNullOrEmpty(request.UserName))
            {
                // Thêm điều kiện l.UserName != null để C# không báo vàng nữa
                filteredLogs = filteredLogs.Where(l => l.UserName != null && l.UserName.Contains(request.UserName, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrEmpty(request.Result))
            {
                filteredLogs = filteredLogs.Where(l => l.Result == request.Result);
            }

            if (request.StartDate.HasValue)
            {
                var start = request.StartDate.Value.Date;
                filteredLogs = filteredLogs.Where(l => l.CreatedAt >= start);
            }

            if (request.EndDate.HasValue)
            {
                var end = request.EndDate.Value.Date.AddDays(1);
                filteredLogs = filteredLogs.Where(l => l.CreatedAt < end);
            }

            // 3. Đổ dữ liệu vào bảng
            request.Logs = filteredLogs.ToList();

            var availableActions = allLogs
                .Select(l => l.Action)
                .Distinct()
                .OrderBy(action => action)
                .ToList();

            request.ActionOptions = availableActions
                .Select(action => new SelectListItem
                {
                    Value = action,
                    Text = action,
                    Selected = action == request.LogAction
                })
                .ToList();

            // 4. Lấy số liệu Dashboard
            request.AccessDeniedToday = await _context.AuditLogs
                .AsNoTracking()
                .CountAsync(l => l.Action == "AccessDenied" && l.CreatedAt >= today && l.CreatedAt < tomorrow);

            request.SensitiveActionsToday = await _context.AuditLogs
                .AsNoTracking()
                .CountAsync(l => (l.Action == "AdjustStock" || l.Action == "Delete" || l.Action == "Restore" || l.Action == "SoftDelete")
                    && l.CreatedAt >= today && l.CreatedAt < tomorrow);

            request.RejectedUploadsToday = await _context.AuditLogs
                .AsNoTracking()
                .CountAsync(l => l.Result == "Failed" && l.Action == "UploadImage" && l.CreatedAt >= today && l.CreatedAt < tomorrow);

            return View(request);
        }
    }
}
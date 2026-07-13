using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportEquipment.Mvc.Services;
using SportEquipment.Mvc.ViewModels;
using System;
using System.Threading.Tasks;
using SportEquipment.Mvc.Data;

namespace SportEquipment.Mvc.Controllers
{
    [Authorize(Policy = "CanViewEquipment")] // Admin và Staff được xem
    public class EquipmentsController : Controller
    {
        private readonly IEquipmentService _equipmentService;
        private readonly IAuditLogService _auditLogService;
        private readonly IFileUploadService _fileUploadService;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly AppDbContext _context;

        // 1. Tiêm các Service cần thiết vào Controller
        public EquipmentsController(
            IEquipmentService equipmentService,
            IAuditLogService auditLogService,
            IFileUploadService fileUploadService,
            IWebHostEnvironment webHostEnvironment,
            AppDbContext context)
        {
            _equipmentService = equipmentService;
            _auditLogService = auditLogService;
            _fileUploadService = fileUploadService;
            _webHostEnvironment = webHostEnvironment;
            _context = context;
        }

        // --- CÁC TRANG XEM DỮ LIỆU ---

        public async Task<IActionResult> Index()
        {
            var data = await _equipmentService.GetEquipmentListAsync();
            return View(data);
        }

        public async Task<IActionResult> Search(int? categoryId, decimal? minPrice, decimal? maxPrice, string? keyword)
        {
            var data = await _equipmentService.GetFilteredEquipmentsAsync(categoryId, minPrice, maxPrice, keyword);
            return View(data); 
        }

        public async Task<IActionResult> Detail(int id)
        {
            var equipment = await _equipmentService.GetByIdAsync(id);
            if (equipment == null) return NotFound();
            return View(equipment);
        }

        public async Task<IActionResult> Stats()
        {
            var stats = await _equipmentService.GetStatsAsync();
            return View(stats);
        }

        // --- THÊM MỚI SẢN PHẨM ---

        [HttpGet]
        [Authorize(Policy = "CanManageEquipment")]
        public IActionResult Create()
        {
            return View(new EquipmentCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "CanManageEquipment")]
        public async Task<IActionResult> Create(EquipmentCreateViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            bool isUnique = await _equipmentService.IsCodeUniqueAsync(model.Code);
            if (!isUnique)
            {
                ModelState.AddModelError("Code", "Mã thiết bị (Code) này đã tồn tại trong hệ thống.");
                return View(model);
            }

            await _equipmentService.CreateAsync(model);

            // [TÍCH HỢP GHI LOG]
            await _auditLogService.LogAsync("Create", "Equipment", model.Code, "Success", "Thêm mới thiết bị thành công.");

            TempData["SuccessMessage"] = "Đã thêm dụng cụ thành công.";
            return RedirectToAction(nameof(Index));
        }

        // --- SỬA SẢN PHẨM ---

        [HttpGet]
        [Authorize(Policy = "CanManageEquipment")]
        public async Task<IActionResult> Edit(int id)
        {
            var model = await _equipmentService.GetEquipmentForEditAsync(id);
            if (model == null) return NotFound();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "CanManageEquipment")]
        public async Task<IActionResult> Edit(int id, EquipmentEditViewModel model)
        {
            if (id != model.Id) return NotFound();
            
            if (!ModelState.IsValid) return View(model);

            bool isUnique = await _equipmentService.IsCodeUniqueAsync(model.Code, model.Id);
            if (!isUnique)
            {
                ModelState.AddModelError("Code", "Mã thiết bị (Code) này đã được sử dụng.");
                return View(model);
            }

            try
            {
                await _equipmentService.UpdateEquipmentAsync(model);

                // [TÍCH HỢP GHI LOG]
                await _auditLogService.LogAsync("Edit", "Equipment", id.ToString(), "Success", "Cập nhật thông tin thiết bị.");

                TempData["SuccessMessage"] = "Cập nhật thông tin thành công.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                ModelState.AddModelError(string.Empty, "Dữ liệu đã được người khác cập nhật. Vui lòng tải lại trang và thử lại.");
                return View(model);
            }
        }

        // --- XÓA MỀM ---

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "CanManageEquipment")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var success = await _equipmentService.SoftDeleteAsync(id);
            if (!success) return NotFound();

            // [TÍCH HỢP GHI LOG]
            await _auditLogService.LogAsync("SoftDelete", "Equipment", id.ToString(), "Success", "Đã chuyển thiết bị vào thùng rác.");

            TempData["SuccessMessage"] = "Đã đưa dụng cụ vào thùng rác.";
            return RedirectToAction(nameof(Index));
        }

        // --- THÙNG RÁC & KHÔI PHỤC ---

        [HttpGet]
        [Authorize(Policy = "CanManageEquipment")]
        public async Task<IActionResult> Trash()
        {
            var trashItems = await _equipmentService.GetTrashAsync();
            return View(trashItems);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "CanManageEquipment")]
        public async Task<IActionResult> Restore(int id)
        {
            var success = await _equipmentService.RestoreAsync(id);
            if (!success) return NotFound();

            // [TÍCH HỢP GHI LOG]
            await _auditLogService.LogAsync("Restore", "Equipment", id.ToString(), "Success", "Khôi phục thiết bị từ thùng rác.");

            TempData["SuccessMessage"] = "Đã khôi phục dụng cụ thành công.";
            return RedirectToAction(nameof(Trash));
        }

        // --- ĐIỀU CHỈNH TỒN KHO ---

        [HttpGet]
        [Authorize(Policy = "CanAdjustStock")] // Policy dành cho cả Staff và Admin
        public async Task<IActionResult> AdjustStock(int id)
        {
            var model = await _equipmentService.GetEquipmentForAdjustStockAsync(id);
            if (model == null) return NotFound();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "CanAdjustStock")]
        public async Task<IActionResult> AdjustStock(int id, AdjustStockViewModel model)
        {
            if (id != model.Id) return NotFound();
            if (!ModelState.IsValid) return View(model);

            try
            {
                await _equipmentService.AdjustStockAsync(model);

                // [TÍCH HỢP GHI LOG]
                await _auditLogService.LogAsync("AdjustStock", "Equipment", id.ToString(), "Success", $"Điều chỉnh tồn kho. Số lượng mới cập nhật.");

                TempData["SuccessMessage"] = "Điều chỉnh số lượng tồn kho thành công.";
                var auditLog = new SportEquipment.Mvc.Models.AuditLog
                {
                    Action = "AdjustStock",
                    EntityName = "Equipment",
                    EntityId = id.ToString(),
                    UserName = User.Identity?.Name ?? "Unknown",
                    // Lấy IP của người dùng thao tác
                    IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "::1", 
                    Result = "Success",
                    CreatedAt = DateTime.UtcNow,
                    Note = $"Đã thay đổi số lượng tồn kho của thiết bị ID {id}"
                };

                _context.AuditLogs.Add(auditLog);
                await _context.SaveChangesAsync(); // Lưu log vào Database
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                await _auditLogService.LogAsync("AdjustStock", "Equipment", id.ToString(), "Failed", "Lỗi Concurrency: Dữ liệu đã bị người khác sửa.");
                ModelState.AddModelError(string.Empty, "Số lượng đã được người khác cập nhật. Vui lòng tải lại trang và thử lại.");
                return View(model);
            }
        }

        // --- UPLOAD ẢNH AN TOÀN ---

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "CanUploadEquipmentImage")] // Quyền upload ảnh
        public async Task<IActionResult> UploadImage(int id, IFormFile imageFile)
        {
            var equipment = await _equipmentService.GetByIdAsync(id);
            if (equipment == null) return NotFound();

            // 1. Nếu file mới không hợp lệ, giữ nguyên ảnh cũ và hiển thị lỗi (Return RedirectToAction Edit)
            if (imageFile == null || imageFile.Length == 0)
            {
                TempData["ErrorMessage"] = "Vui lòng chọn một file để tải lên.";
                return RedirectToAction("Edit", new { id = id });
            }

            // 2. Chặn dung lượng (> 2MB)
            if (imageFile.Length > 2 * 1024 * 1024)
            {
                TempData["ErrorMessage"] = "Dung lượng file vượt quá 2MB. Vui lòng chọn file nhẹ hơn.";
                return RedirectToAction("Edit", new { id = id });
            }

            // 3. Chặn định dạng extension độc hại (như .exe)
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
            {
                TempData["ErrorMessage"] = "Chỉ cho phép định dạng ảnh hợp lệ (.jpg, .jpeg, .png, .webp).";
                return RedirectToAction("Edit", new { id = id });
            }

            // 4. Chống Path Traversal & Ghi đè: Tạo tên file hoàn toàn mới bằng Guid
            var newFileName = Guid.NewGuid().ToString() + extension;
            var uploadFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "equipments");
            if (!Directory.Exists(uploadFolder)) Directory.CreateDirectory(uploadFolder);
            var newFilePath = Path.Combine(uploadFolder, newFileName);

            // Lưu lại đường dẫn ảnh cũ để dành xóa sau
            var oldImagePath = equipment.ImagePath;

            // Lưu file vật lý mới vào thư mục
            using (var stream = new FileStream(newFilePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }

            // Cập nhật đường dẫn vào Database
            equipment.ImagePath = "/uploads/equipments/" + newFileName;
            var updateResult = await _equipmentService.UpdateAsync(equipment);

            if (updateResult)
            {
                // 5. CHỈ xóa ảnh cũ sau khi file mới lưu thành công và DB đã cập nhật
                if (!string.IsNullOrEmpty(oldImagePath))
                {
                    // Bỏ dấu '/' ở đầu để ghép đường dẫn tuyệt đối cho đúng
                    var absoluteOldPath = Path.Combine(_webHostEnvironment.WebRootPath, oldImagePath.TrimStart('/'));
                    if (System.IO.File.Exists(absoluteOldPath))
                    {
                        System.IO.File.Delete(absoluteOldPath);
                    }
                }

                // 6. Ghi Audit Log hành động ReplaceProductImage (Bạn tùy chỉnh tên _auditLogService theo file của bạn nhé)
                // await _auditLogService.LogAsync(User.Identity.Name, "ReplaceProductImage", "Equipment", id.ToString(), "Thành công");

                TempData["SuccessMessage"] = "Thay ảnh sản phẩm thành công và an toàn!";
            }
            else
            {
                // Xử lý Rollback: Nếu cập nhật DB thất bại, phải xóa file vật lý vừa lưu đi để rác không đầy ổ cứng
                if (System.IO.File.Exists(newFilePath)) System.IO.File.Delete(newFilePath);
                TempData["ErrorMessage"] = "Lỗi hệ thống khi cập nhật cơ sở dữ liệu. Ảnh cũ vẫn được giữ nguyên.";
            }

            return RedirectToAction("Edit", new { id = id });
        }
    }
}
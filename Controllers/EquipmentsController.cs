using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportEquipment.Mvc.Services;
using SportEquipment.Mvc.ViewModels;
using System;
using System.Threading.Tasks;

namespace SportEquipment.Mvc.Controllers
{
    [Authorize(Policy = "CanViewEquipment")] // Admin và Staff được xem
    public class EquipmentsController : Controller
    {
        private readonly IEquipmentService _equipmentService;
        private readonly IAuditLogService _auditLogService;
        private readonly IFileUploadService _fileUploadService;

        // 1. Tiêm các Service cần thiết vào Controller
        public EquipmentsController(
            IEquipmentService equipmentService,
            IAuditLogService auditLogService,
            IFileUploadService fileUploadService)
        {
            _equipmentService = equipmentService;
            _auditLogService = auditLogService;
            _fileUploadService = fileUploadService;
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
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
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
            if (imageFile == null || imageFile.Length == 0)
            {
                TempData["Error"] = "Vui lòng chọn file ảnh!";
                return RedirectToAction("Edit", new { id });
            }

            try
            {
                // Gọi hàm lưu file an toàn
                string imagePath = await _fileUploadService.SaveEquipmentImageAsync(imageFile);
                
                await _equipmentService.UpdateImagePathAsync(id, imagePath);

                // [TÍCH HỢP GHI LOG]
                await _auditLogService.LogAsync("UploadImage", "Equipment", id.ToString(), "Success", $"Đã tải lên ảnh an toàn: {imagePath}");
                
                TempData["SuccessMessage"] = "Upload ảnh thành công!";
            }
            catch (Exception ex)
            {
                // Ghi log báo cáo lỗi nếu upload thất bại (VD: upload file .exe)
                await _auditLogService.LogAsync("UploadImage", "Equipment", id.ToString(), "Failed", ex.Message);
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction("Edit", new { id });
        }
    }
}
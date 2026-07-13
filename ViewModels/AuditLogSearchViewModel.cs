using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SportEquipment.Mvc.ViewModels
{
    public class AuditLogSearchViewModel
    {
        // Các trường dùng để Filter (Lọc)
        public string? UserName { get; set; }
        public string? LogAction { get; set; }
        public string? Result { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        // Các số liệu cho Security Dashboard
        public int AccessDeniedToday { get; set; }
        public int SensitiveActionsToday { get; set; }
        public int RejectedUploadsToday { get; set; }

        // Danh sách action lấy trực tiếp từ dữ liệu hiện có để tránh lệch với log thực tế
        public List<SelectListItem> ActionOptions { get; set; } = new List<SelectListItem>();

        // Danh sách kết quả (Bạn đổi SportEquipment.Mvc.Models.AuditLog thành class Model thực tế của bạn nhé)
        public List<SportEquipment.Mvc.Models.AuditLog> Logs { get; set; } = new List<SportEquipment.Mvc.Models.AuditLog>();
    }
}
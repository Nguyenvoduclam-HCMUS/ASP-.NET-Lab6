using System;
using System.Collections.Generic;

namespace SportEquipment.Mvc.ViewModels
{
    public class AuditLogSearchViewModel
    {
        // Các trường dùng để Filter (Lọc)
        public string? UserName { get; set; }
        public string? Action { get; set; }
        public string? Result { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        // Các số liệu cho Security Dashboard
        public int AccessDeniedToday { get; set; }
        public int SensitiveActionsToday { get; set; }
        public int RejectedUploadsToday { get; set; }

        // Danh sách kết quả (Bạn đổi SportEquipment.Mvc.Models.AuditLog thành class Model thực tế của bạn nhé)
        public List<SportEquipment.Mvc.Models.AuditLog> Logs { get; set; } = new List<SportEquipment.Mvc.Models.AuditLog>();
    }
}
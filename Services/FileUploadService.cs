using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SportEquipment.Mvc.Services
{
    public class FileUploadService : IFileUploadService
    {
        private readonly IWebHostEnvironment _environment;

        public FileUploadService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public async Task<string> SaveEquipmentImageAsync(IFormFile file)
        {
            // 1. Kiểm tra định dạng (Whitelist extension) - Theo yêu cầu Lab 06
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext)) 
                throw new InvalidOperationException("Chỉ cho phép tải lên file ảnh (.jpg, .png, .webp).");

            // 2. Kiểm tra giới hạn dung lượng (Tối đa 2MB = 2 * 1024 * 1024 bytes)
            if (file.Length > 2 * 1024 * 1024) 
                throw new InvalidOperationException("File ảnh quá lớn, tối đa chỉ được 2MB.");

            // 3. Đổi tên file an toàn (Safe filename) bằng Guid để chống ghi đè và path traversal
            var safeName = $"{Guid.NewGuid():N}{ext}";
            var folder = Path.Combine(_environment.WebRootPath, "uploads", "equipments");
            
            // Tự động tạo thư mục nếu chưa có
            Directory.CreateDirectory(folder);
            
            var path = Path.Combine(folder, safeName);

            // 4. Lưu file vào server
            using var stream = new FileStream(path, FileMode.CreateNew);
            await file.CopyToAsync(stream);
            
            // Trả về đường dẫn tương đối để lưu vào Database
            return $"/uploads/equipments/{safeName}";
        }
    }
}
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportEquipment.Mvc.Data; // Thay bằng thư mục chứa DbContext của bạn
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace SportEquipment.Mvc.Controllers.Api
{
    [Route("api/equipments")]
    [ApiController] // Thuộc tính này tự động cấu hình các hành vi chuẩn của API
    public class EquipmentsApiController : ControllerBase
    {
        private readonly AppDbContext _context;

        public EquipmentsApiController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] string? keyword)
        {
            // 1. XỬ LÝ LỖI 400 (Bad Request) - Trả về ValidationProblemDetails
            if (string.IsNullOrWhiteSpace(keyword) || keyword.Length > 50)
            {
                var validationDetails = new ValidationProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Dữ liệu đầu vào không hợp lệ",
                    Instance = HttpContext.Request.Path
                };

                if (string.IsNullOrWhiteSpace(keyword))
                {
                    validationDetails.Errors.Add("keyword", new[] { "Từ khóa tìm kiếm không được để trống." });
                }
                else
                {
                    validationDetails.Errors.Add("keyword", new[] { "Từ khóa không được vượt quá 50 ký tự." });
                }

                return BadRequest(validationDetails);
            }

            // 2. TRUY VẤN LINQ AN TOÀN
            // Dùng AsNoTracking, EF Core tự động dùng Parameterized Query (chống SQL Injection)
            // Chỉ Select các field cơ bản để KHÔNG lộ thông tin nội bộ (như RowVersion hay giá nhập)
            var results = await _context.Equipments
                .AsNoTracking()
                .Where(e => e.Name.Contains(keyword) || e.Code.Contains(keyword))
                .Select(e => new 
                {
                    e.Id,
                    e.Name,
                    e.Code,
                    e.Price,
                    e.Quantity
                })
                .ToListAsync();

            // 3. XỬ LÝ LỖI 404 (Not Found) - Trả về ProblemDetails kèm ErrorCode và TraceId
            if (!results.Any())
            {
                var problemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Không tìm thấy dữ liệu",
                    Detail = $"Không có dụng cụ nào khớp với từ khóa '{keyword}'.",
                    Instance = HttpContext.Request.Path
                };
                
                // Thêm thông tin mở rộng theo yêu cầu
                problemDetails.Extensions["errorCode"] = "ITEM_NOT_FOUND";
                problemDetails.Extensions["traceId"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

                return NotFound(problemDetails);
            }

            // 4. THÀNH CÔNG (200 OK)
            return Ok(results);
        }
    }
}
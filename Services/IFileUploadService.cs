using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace SportEquipment.Mvc.Services
{
    public interface IFileUploadService
    {
        Task<string> SaveEquipmentImageAsync(IFormFile file);
    }
}
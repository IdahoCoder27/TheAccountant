using TheAccountant.Web.Models;

namespace TheAccountant.Interfaces
{
    public interface ICategoryService
    {
        Task<Category?> CategorizeAsync(
            string userId,
            string? description);
    }
}
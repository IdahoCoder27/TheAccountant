using Microsoft.EntityFrameworkCore;
using TheAccountant.Interfaces;
using TheAccountant.Web.Data;
using TheAccountant.Web.Interfaces;
using TheAccountant.Web.Models;

namespace TheAccountant.Web.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly ApplicationDbContext _context;

        private string? _loadedUserId;

        private List<CategoryRule>? _rules;

        public CategoryService(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Category?> CategorizeAsync(
            string userId,
            string? description)
        {
            if (string.IsNullOrWhiteSpace(description))
            {
                return null;
            }

            await EnsureRulesLoadedAsync(userId);

            var normalizedDescription = Normalize(description);

            var matchingRule = _rules!
                .Where(r =>
                    !string.IsNullOrWhiteSpace(r.Pattern) &&
                    normalizedDescription.Contains(
                        Normalize(r.Pattern),
                        StringComparison.Ordinal))
                .OrderBy(r => r.Priority)
                .ThenByDescending(r => r.Pattern.Length)
                .ThenBy(r => r.Id)
                .FirstOrDefault();

            return matchingRule?.CategoryDefinition;
        }

        private async Task EnsureRulesLoadedAsync(
            string userId)
        {
            if (_rules is not null &&
                _loadedUserId == userId)
            {
                return;
            }

            _rules = await _context.CategoryRules
                .AsNoTracking()
                .Include(r => r.CategoryDefinition)
                .Where(r =>
                    r.UserId == userId &&
                    r.IsActive &&
                    r.CategoryDefinition != null &&
                    r.CategoryDefinition.UserId == userId &&
                    r.CategoryDefinition.IsActive)
                .OrderBy(r => r.Priority)
                .ThenByDescending(r => r.Pattern.Length)
                .ThenBy(r => r.Id)
                .ToListAsync();

            _loadedUserId = userId;
        }

        internal static string Normalize(
            string value)
        {
            return string.Join(
                    " ",
                    value.Split(
                        (char[]?)null,
                        StringSplitOptions.RemoveEmptyEntries))
                .Trim()
                .ToUpperInvariant();
        }
    }
}

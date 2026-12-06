using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheAccountant.Web.Data;
using TheAccountant.Web.Models;
using TheAccountant.Web.Models.Enums;
using TheAccountant.Web.Models.ViewModels;

namespace TheAccountant.Web.Controllers
{
    [Authorize]
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CategoriesController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var query = _context.Categories
                .AsNoTracking()
                .Where(c => c.UserId == userId);

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(c =>
                    c.Name.Contains(search));
            }

            ViewData["Search"] = search;

            var categories = await query
                .OrderByDescending(c => c.IsActive)
                .ThenBy(c => c.SortOrder)
                .ThenBy(c => c.Name)
                .Select(c => new CategoryListItemViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    SortOrder = c.SortOrder,
                    IsActive = c.IsActive,

                    TransactionCount =
                        _context.Transactions.Count(t =>
                            t.CategoryId == c.Id &&
                            t.Account.UserId == userId),

                    RuleCount =
                        _context.CategoryRules.Count(r =>
                            r.CategoryId == c.Id &&
                            r.UserId == userId)
                })
                .ToListAsync();

            return View(categories);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            if (id is null || id == 0)
            {
                return View(new CategoryViewModel());
            }

            var category = await _context.Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.Id == id &&
                    c.UserId == userId);

            if (category is null)
            {
                return NotFound();
            }

            return View(new CategoryViewModel
            {
                Id = category.Id,
                Name = category.Name,
                SortOrder = category.SortOrder,
                IsActive = category.IsActive
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int? id,
            CategoryViewModel model)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            if ((id ?? 0) != model.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var name = model.Name.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "Enter a category name.");
            }

            if (string.Equals(
                name,
                "Uncategorized",
                StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "Uncategorized is a reserved category name.");
            }

            var duplicateExists =
                await _context.Categories.AnyAsync(c =>
                    c.UserId == userId &&
                    c.Id != model.Id &&
                    c.Name == name);

            if (duplicateExists)
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "A category with this name already exists.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            Category category;

            if (model.Id == 0)
            {
                category = new Category
                {
                    UserId = userId,
                    CreatedUtc = DateTime.UtcNow
                };

                _context.Categories.Add(category);
            }
            else
            {
                var existingCategory =
                    await _context.Categories
                        .FirstOrDefaultAsync(c =>
                            c.Id == model.Id &&
                            c.UserId == userId);

                if (existingCategory is null)
                {
                    return NotFound();
                }

                category = existingCategory;

                var nameChanged = !string.Equals(
                    category.Name,
                    name,
                    StringComparison.Ordinal);

                var deactivating =
                    category.IsActive && !model.IsActive;

                if (nameChanged || deactivating)
                {
                    // Pending import rows may still contain
                    // an explicitly supplied category name.
                    var pendingImportExists =
                        await _context.ImportRows.AnyAsync(r =>
                            r.ImportBatch.UserId == userId &&
                            r.ImportBatch.Status ==
                                ImportBatchStatus.Pending &&
                            r.Category != null &&
                            r.Category.Trim() == category.Name);

                    if (pendingImportExists)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            "Complete or cancel pending imports " +
                            "using this category before changing it.");

                        return View(model);
                    }
                }

                if (nameChanged)
                {
                    // Temporary legacy column synchronization.
                    var transactions =
                        await _context.Transactions
                            .Where(t =>
                                t.CategoryId == category.Id &&
                                t.Account.UserId == userId)
                            .ToListAsync();

                    foreach (var transaction in transactions)
                    {
                        transaction.Category = name;
                    }

                    var rules =
                        await _context.CategoryRules
                            .Where(r =>
                                r.CategoryId == category.Id &&
                                r.UserId == userId)
                            .ToListAsync();

                    foreach (var rule in rules)
                    {
                        rule.Category = name;
                    }
                }
            }

            category.Name = name;
            category.SortOrder = model.SortOrder;
            category.IsActive = model.IsActive;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"Category '{name}' saved successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
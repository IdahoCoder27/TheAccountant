using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TheAccountant.Web.Data;
using TheAccountant.Web.Models;
using TheAccountant.Web.Models.ViewModels;
using TheAccountant.Web.Services;

namespace TheAccountant.Web.Controllers
{
    [Authorize]
    public class CategoryRulesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CategoryRulesController(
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

            var query = _context.CategoryRules
                .AsNoTracking()
                .Include(r => r.CategoryDefinition)
                .Where(r => r.UserId == userId);

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(r =>
                    r.Pattern.Contains(search) ||
                    (r.CategoryDefinition != null &&
                     r.CategoryDefinition.Name.Contains(search)));
            }

            ViewData["Search"] = search;

            var rules = await query
                .OrderByDescending(r => r.IsActive)
                .ThenBy(r => r.Priority)
                .ThenByDescending(r => r.Pattern.Length)
                .ThenBy(r => r.Pattern)
                .ToListAsync();

            return View(rules);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            // No ID means we are creating a new rule.
            if (id is null || id == 0)
            {
                await PopulateCategoriesAsync(userId);

                return View(new CategoryRuleViewModel());
            }

            var rule = await _context.CategoryRules
                .AsNoTracking()
                .Include(r => r.CategoryDefinition)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.UserId == userId);

            if (rule is null)
            {
                return NotFound();
            }

            var model = new CategoryRuleViewModel
            {
                Id = rule.Id,
                Pattern = rule.Pattern,
                Category = rule.CategoryDefinition?.Name ?? string.Empty,
                Priority = rule.Priority,
                IsActive = rule.IsActive
            };
            await PopulateCategoriesAsync(userId, model.Category);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int? id,
            CategoryRuleViewModel model)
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
                await PopulateCategoriesAsync(
                    userId,
                    model.Category);

                return View(model);
            }

            var pattern = CategoryService.Normalize(
                model.Pattern);

            if (pattern.Length < 3 ||
                pattern.Length > 200)
            {
                ModelState.AddModelError(
                    nameof(model.Pattern),
                    "Enter a pattern between 3 and 200 characters.");
            }

            int? existingCategoryId = null;

            if (model.Id > 0)
            {
                var currentRule = await _context.CategoryRules
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r =>
                        r.Id == model.Id &&
                        r.UserId == userId);

                if (currentRule is null)
                {
                    return NotFound();
                }

                existingCategoryId = currentRule.CategoryId;
            }

            var validCategory = await _context.Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.UserId == userId &&
                    c.Name == model.Category &&
                    (c.IsActive || c.Id == existingCategoryId));

            if (validCategory is null)
            {
                ModelState.AddModelError(
                    nameof(model.Category),
                    "Select a valid category.");
            }

            var existingRules = await _context.CategoryRules
                .AsNoTracking()
                .Where(r =>
                    r.UserId == userId &&
                    r.Id != model.Id)
                .ToListAsync();

            var duplicateExists = existingRules.Any(r =>
                CategoryService.Normalize(r.Pattern) == pattern);

            if (duplicateExists)
            {
                ModelState.AddModelError(
                    nameof(model.Pattern),
                    "A rule with this pattern already exists.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateCategoriesAsync(
                    userId,
                    model.Category);

                return View(model);
            }

            CategoryRule rule;

            if (model.Id == 0)
            {
                rule = new CategoryRule
                {
                    UserId = userId,
                    CreatedUtc = DateTime.UtcNow
                };

                _context.CategoryRules.Add(rule);
            }
            else
            {
                var existingRule = await _context.CategoryRules
                    .FirstOrDefaultAsync(r =>
                        r.Id == model.Id &&
                        r.UserId == userId);

                if (existingRule is null)
                {
                    return NotFound();
                }

                rule = existingRule;
            }

            rule.Pattern = pattern;
            rule.Category = validCategory!.Name;
            rule.CategoryId = validCategory.Id;
            rule.Priority = model.Priority;
            rule.IsActive = model.IsActive;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"Rule '{pattern}' saved successfully.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetActive(
            int id,
            bool isActive)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            var rule = await _context.CategoryRules
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.UserId == userId);

            if (rule is null)
            {
                return NotFound();
            }

            rule.IsActive = isActive;

            await _context.SaveChangesAsync();

            TempData["Success"] = isActive
                ? $"Rule '{rule.Pattern}' enabled."
                : $"Rule '{rule.Pattern}' disabled.";

            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateCategoriesAsync(
    string userId,
    string? currentCategory = null)
        {
            ViewBag.AvailableCategories = await _context.Categories
                .AsNoTracking()
                .Where(c =>
                    c.UserId == userId &&
                    (c.IsActive || c.Name == currentCategory))
                .OrderBy(c => c.SortOrder)
                .ThenBy(c => c.Name)
                .ToListAsync();
        }
    }
}
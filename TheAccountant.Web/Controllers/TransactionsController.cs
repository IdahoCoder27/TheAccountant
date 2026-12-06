using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TheAccountant.Web.Data;
using TheAccountant.Web.Models;
using TheAccountant.Web.Models.Enums;
using TheAccountant.Web.Models.ViewModels;
using TheAccountant.Web.Services;
using TheAccountant.Interfaces;

namespace TheAccountant.Web.Controllers
{
    [Authorize]
    public class TransactionsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ICategoryService _categoryService;

        public TransactionsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ICategoryService categoryService)
        {
            _context = context;
            _userManager = userManager;
            _categoryService = categoryService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? tag,
            string? categoryFilter,
            string? search)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var query = _context.Transactions
                .AsNoTracking()
                .Where(t => t.Account.UserId == userId);

            var availableTags =
                await GetAvailableTagNamesAsync(userId);

            var existingCategories = await query
                .Where(t => t.Category != null &&
                            t.Category.Trim() != "")
                .Select(t => t.Category!)
                .Distinct()
                .ToListAsync();

            var databaseCategories = await _context.Categories
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .OrderBy(c => c.SortOrder)
                .ThenBy(c => c.Name)
                .ToListAsync();

            var availableCategories = databaseCategories
                .Select(c => c.Name)
                .Concat(existingCategories.Select(c => c.Trim()))
                .Where(c => !IsUncategorized(c))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var assignableCategories = databaseCategories
                .Where(c => c.IsActive)
                .Select(c => c.Name)
                .ToList();

            // Category filtering
            categoryFilter = string.IsNullOrWhiteSpace(categoryFilter)
                ? null
                : categoryFilter.Trim();

            if (categoryFilter == "Uncategorized")
            {
                query = query.Where(t =>
                    t.Category == null ||
                    t.Category.Trim() == "" ||
                    t.Category.Trim() == "Uncategorized");
            }
            else if (categoryFilter is not null)
            {
                query = query.Where(t =>
                    t.Category != null &&
                    t.Category.Trim() == categoryFilter);
            }

            // Existing tag filtering
            tag = string.IsNullOrWhiteSpace(tag)
                ? null
                : TransactionTagNames.NormalizeWhitespace(tag);

            if (tag is not null)
            {
                if (tag.Length > 80)
                {
                    return BadRequest();
                }

                var normalizedTag =
                    TransactionTagNames.Normalize(tag);

                query = query.Where(t =>
                    t.Tags.Any(transactionTag =>
                        transactionTag.NormalizedName == normalizedTag));
            }

            // Description and merchant filtering
            search = string.IsNullOrWhiteSpace(search)
                ? null
                : search.Trim();

            if (search is not null)
            {
                query = query.Where(t =>
                    t.Description.Contains(search) ||
                    (t.Merchant != null &&
                     t.Merchant.Contains(search)));
            }

            var transactions = await query
                .Include(t => t.Account)
                .Include(t => t.Tags)
                .OrderByDescending(t => t.Date)
                .ThenByDescending(t => t.Id)
                .ToListAsync();

            var model = new TransactionListViewModel
            {
                Transactions = transactions,
                AvailableTags = availableTags,
                Tag = tag,
                CategoryFilter = categoryFilter,
                AssignableCategories = assignableCategories,
                AvailableCategories = availableCategories,
                Search = search
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new TransactionViewModel
            {
                Date = DateTime.Today
            };

            await PopulateFormOptionsAsync(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            TransactionViewModel model)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var accountExists = await _context.Accounts
                .AnyAsync(a =>
                    a.Id == model.AccountId &&
                    a.UserId == userId &&
                    a.IsActive);

            if (!accountExists)
            {
                ModelState.AddModelError(
                    nameof(model.AccountId),
                    "Select a valid account.");
            }

            if (!TransactionTagNames.TryParse(
                model.TagsText,
                out var tagNames,
                out var tagError))
            {
                ModelState.AddModelError(
                    nameof(model.TagsText),
                    tagError!);
            }

            var selectedCategory = await GetCategoryAsync(
                userId,
                model.Category);

            if (!IsUncategorized(model.Category) &&
                selectedCategory is null)
            {
                ModelState.AddModelError(
                    nameof(model.Category),
                    "Select a valid category.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateFormOptionsAsync(model);

                return View(model);
            }

            var transaction = new Transaction
            {
                AccountId = model.AccountId,
                Date = model.Date,
                Description = model.Description.Trim(),
                Merchant = model.Merchant?.Trim(),
                Amount = model.Direction == TransactionDirection.Expense
                            ? -Math.Abs(model.Amount)
                            : Math.Abs(model.Amount),
                Category = selectedCategory?.Name,
                CategoryId = selectedCategory?.Id,
                IsPending = model.IsPending,
                IsRecurring = model.IsRecurring,
                Notes = model.Notes?.Trim(),
                Source = TransactionSource.Manual,
                CreatedUtc = DateTime.UtcNow
            };

            TransactionTagNames.Apply(transaction, tagNames);

            _context.Transactions.Add(transaction);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateFormOptionsAsync(
    TransactionViewModel model)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return;
            }

            model.AccountOptions = await _context.Accounts
                .AsNoTracking()
                .Where(a =>
                    a.UserId == userId &&
                    a.IsActive)
                .OrderBy(a => a.InstitutionName)
                .ThenBy(a => a.AccountName)
                .Select(a => new SelectListItem
                {
                    Value = a.Id.ToString(),

                    Text =
                        $"{a.InstitutionName} {a.AccountName}" +
                        (a.LastFour != null
                            ? $" •••• {a.LastFour}"
                            : "")
                })
                .ToListAsync();

            model.CategoryOptions = await _context.Categories
                .AsNoTracking()
                .Where(c =>
                    c.UserId == userId &&
                    c.IsActive)
                .OrderBy(c => c.SortOrder)
                .ThenBy(c => c.Name)
                .Select(c => new SelectListItem
                {
                    Value = c.Name,
                    Text = c.Name
                })
                .ToListAsync();

            model.AvailableTags = await GetAvailableTagNamesAsync(userId);
        }

        private async Task<List<string>> GetAvailableTagNamesAsync(
            string userId)
        {
            var names = await _context.TransactionTags
                .AsNoTracking()
                .Where(t => t.Transaction.Account.UserId == userId)
                .Select(t => t.Name)
                .Distinct()
                .ToListAsync();

            return names
                .DistinctBy(TransactionTagNames.Normalize)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var transaction = await _context.Transactions
                .AsNoTracking()
                .Include(t => t.Account)
                .Include(t => t.Tags)
                .FirstOrDefaultAsync(t =>
                    t.Id == id &&
                    t.Account.UserId == userId);

            if (transaction is null)
            {
                return NotFound();
            }

            var model = new TransactionViewModel
            {
                Id = transaction.Id,
                AccountId = transaction.AccountId,
                Date = transaction.Date,
                Description = transaction.Description,
                Merchant = transaction.Merchant,

                // UI always shows the magnitude.
                Amount = Math.Abs(transaction.Amount),

                // Sign determines the UI type.
                Direction = transaction.Amount < 0
                    ? TransactionDirection.Expense
                    : TransactionDirection.Income,

                Category = transaction.Category,
                IsPending = transaction.IsPending,
                IsRecurring = transaction.IsRecurring,
                Notes = transaction.Notes,
                TagsText = string.Join(
                    ", ",
                    transaction.Tags
                        .OrderBy(t => t.Name)
                        .Select(t => t.Name)),
            };

            await PopulateFormOptionsAsync(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
                int id,
                TransactionViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var accountExists = await _context.Accounts
                .AnyAsync(a =>
                    a.Id == model.AccountId &&
                    a.UserId == userId);

            if (!accountExists)
            {
                ModelState.AddModelError(
                    nameof(model.AccountId),
                    "Select a valid account.");
            }

            if (!TransactionTagNames.TryParse(
                model.TagsText,
                out var tagNames,
                out var tagError))
            {
                ModelState.AddModelError(
                    nameof(model.TagsText),
                    tagError!);
            }

            var selectedCategory = await GetCategoryAsync(
                userId,
                model.Category);

            if (!IsUncategorized(model.Category) &&
                selectedCategory is null)
            {
                ModelState.AddModelError(
                    nameof(model.Category),
                    "Select a valid category.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateFormOptionsAsync(model);

                return View(model);
            }

            var transaction = await _context.Transactions
                .Include(t => t.Account)
                .Include(t => t.Tags)
                .FirstOrDefaultAsync(t =>
                    t.Id == id &&
                    t.Account.UserId == userId);

            if (transaction is null)
            {
                return NotFound();
            }

            transaction.AccountId = model.AccountId;
            transaction.Date = model.Date;
            transaction.Description = model.Description.Trim();
            transaction.Merchant = model.Merchant?.Trim();

            transaction.Amount =
                model.Direction == TransactionDirection.Expense
                    ? -Math.Abs(model.Amount)
                    : Math.Abs(model.Amount);
            TransactionTagNames.Apply(transaction, tagNames);
            transaction.Category = selectedCategory?.Name;
            transaction.CategoryId = selectedCategory?.Id;
            transaction.IsPending = model.IsPending;
            transaction.IsRecurring = model.IsRecurring;
            transaction.Notes = model.Notes?.Trim();

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var transaction = await _context.Transactions
                .Include(t => t.Account)
                .FirstOrDefaultAsync(t =>
                    t.Id == id &&
                    t.Account.UserId == userId);

            if (transaction is null)
            {
                return NotFound();
            }

            _context.Transactions.Remove(transaction);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCategory(
                int id,
                string category,
                string? categoryFilter,
                string? tag,
                string? search)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var validCategory = await GetCategoryAsync(
                userId,
                category);

            if (validCategory is null)
            {
                TempData["Error"] =
                    "Select a valid category.";

                return RedirectToAction(
                    nameof(Index),
                    new { categoryFilter, tag, search });
            }

            var transaction = await _context.Transactions
                .Include(t => t.Account)
                .FirstOrDefaultAsync(t =>
                    t.Id == id &&
                    t.Account.UserId == userId);

            if (transaction is null)
            {
                return NotFound();
            }

            transaction.Category = validCategory.Name;
            transaction.CategoryId = validCategory.Id;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"{transaction.Description} categorized " +
                                  $"as {validCategory.Name}.";

            return RedirectToAction(nameof(Index),
                                    new { categoryFilter, tag, search });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateTags(
                int id,
                string? tagsText,
                string? tag)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var transaction = await _context.Transactions
                .Include(t => t.Tags)
                .FirstOrDefaultAsync(t =>
                    t.Id == id &&
                    t.Account.UserId == userId);

            if (transaction is null)
            {
                return NotFound();
            }

            if (!TransactionTagNames.TryParse(
                tagsText,
                out var names,
                out var error))
            {
                TempData["Error"] = error;

                return RedirectToAction(nameof(Index), new { tag });
            }

            TransactionTagNames.Apply(transaction, names);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Transaction tags saved.";

            return RedirectToAction(nameof(Index), new { tag });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTagsToSelected(
    int[]? ids,
    string? tagsText,
    string? tag)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            IActionResult Fail(string message)
            {
                TempData["Error"] = message;
                return RedirectToAction(nameof(Index), new { tag });
            }

            if (!ModelState.IsValid)
            {
                return Fail("Unable to read the selection. Please try again.");
            }

            var selectedIds = (ids ?? Array.Empty<int>())
                .Distinct()
                .ToArray();

            if (selectedIds.Length == 0)
            {
                return Fail("Select at least one transaction.");
            }

            if (selectedIds.Length > 500)
            {
                return Fail("Select no more than 500 transactions at a time.");
            }

            if (selectedIds.Any(id => id <= 0))
            {
                return Fail("The transaction selection is invalid.");
            }

            if (!TransactionTagNames.TryParse(
                tagsText,
                out var names,
                out var error))
            {
                return Fail(error ?? "The tags are invalid.");
            }

            if (names.Count == 0)
            {
                return Fail("Choose or add at least one tag.");
            }

            var transactions = await _context.Transactions
                .Include(t => t.Tags)
                .Where(t =>
                    t.Account.UserId == userId &&
                    selectedIds.Contains(t.Id))
                .ToListAsync();

            if (transactions.Count != selectedIds.Length)
            {
                return Fail(
                    "One or more selected transactions are unavailable. " +
                    "No changes were saved.");
            }

            var updates =
                new List<(Transaction Transaction, List<string> Names)>();

            // Validate every transaction before changing any of them.
            foreach (var transaction in transactions)
            {
                var combinedNames = transaction.Tags
                    .Select(t => t.Name)
                    .Concat(names)
                    .DistinctBy(TransactionTagNames.Normalize)
                    .ToList();

                if (combinedNames.Count > 10)
                {
                    return Fail(
                        $"Transaction #{transaction.Id} would exceed 10 tags. " +
                        "No changes were saved. Reduce the tags or adjust " +
                        "your transaction selection.");
                }

                updates.Add((transaction, combinedNames));
            }

            var changedCount = 0;

            foreach (var update in updates)
            {
                // Existing names come first, so their spelling is preserved.
                // An unchanged count means all requested tags already exist.
                if (update.Names.Count == update.Transaction.Tags.Count)
                {
                    continue;
                }

                TransactionTagNames.Apply(
                    update.Transaction,
                    update.Names);

                changedCount++;
            }

            if (changedCount > 0)
            {
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = changedCount == 0
                ? "The selected transactions already have these tags."
                : $"Added tags to {changedCount} of " +
                  $"{transactions.Count} selected transactions.";

            return RedirectToAction(nameof(Index), new { tag });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateSelectedCategories(
            int[]? ids,
            string? category,
            string? categoryFilter,
            string? tag,
            string? search,
            bool rememberRule,
            string? rulePattern)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            IActionResult Fail(string message)
            {
                TempData["Error"] = message;

                return RedirectToAction(
                    nameof(Index),
                    new { categoryFilter, tag, search });
            }

            if (!ModelState.IsValid)
            {
                return Fail("Invalid transaction selection.");
            }

            var selectedIds = (ids ?? Array.Empty<int>())
                .Distinct()
                .ToArray();

            if (selectedIds.Length == 0)
            {
                return Fail("Select at least one transaction.");
            }

            if (selectedIds.Length > 500)
            {
                return Fail("Select no more than 500 transactions.");
            }

            if (selectedIds.Any(id => id <= 0))
            {
                return Fail("Invalid transaction selection.");
            }

            var validCategory = await GetCategoryAsync(userId, category);

            if (validCategory is null)
            {
                return Fail("Select a valid category.");
            }

            var transactions = await _context.Transactions
                .Where(t =>
                    t.Account.UserId == userId &&
                    selectedIds.Contains(t.Id))
                .ToListAsync();

            if (transactions.Count != selectedIds.Length)
            {
                return Fail(
                    "One or more transactions are unavailable. " +
                    "No changes were saved.");
            }

            var ruleMessage = string.Empty;

            if (rememberRule)
            {
                var pattern = CategoryService.Normalize(
                    rulePattern ?? string.Empty);

                if (pattern.Length < 3 || pattern.Length > 200)
                {
                    return Fail(
                        "Rule patterns must contain between " +
                        "3 and 200 characters.");
                }

                // Ensure the pattern actually matches every
                // selected transaction's description.
                var allMatch = transactions.All(t =>
                    CategoryService.Normalize(t.Description)
                        .Contains(pattern, StringComparison.Ordinal));

                if (!allMatch)
                {
                    return Fail(
                        "The rule pattern must match the description " +
                        "of every selected transaction.");
                }

                // Check for existing rules using the same
                // normalized pattern.
                var existingRules = await _context.CategoryRules
                    .Where(r => r.UserId == userId)
                    .ToListAsync();

                var matchingRules = existingRules
                    .Where(r => CategoryService.Normalize(r.Pattern)
                        == pattern)
                    .ToList();

                if (matchingRules.Count > 1)
                {
                    return Fail(
                        "Multiple rules already exist for this pattern. " +
                        "No changes were saved.");
                }

                var existingRule = matchingRules.SingleOrDefault();

                if (existingRule is not null)
                {
                    if (!string.Equals(existingRule.Category,
                                       validCategory.Name,
                                       StringComparison.OrdinalIgnoreCase))
                    {
                        return Fail(
                            $"A rule for '{pattern}' already exists " +
                            $"with category '{existingRule.Category}'.");
                    }

                    existingRule.Category = validCategory.Name;
                    existingRule.CategoryId = validCategory.Id;
                    existingRule.IsActive = true;

                    ruleMessage = " Existing rule retained and enabled.";
                }
                else
                {
                    _context.CategoryRules.Add(new CategoryRule
                    {
                        UserId = userId,
                        Pattern = pattern,
                        Category = validCategory.Name,
                        CategoryId = validCategory.Id,
                        Priority = 100,
                        IsActive = true,
                        CreatedUtc = DateTime.UtcNow
                    });

                    ruleMessage = $" Rule saved for '{pattern}'.";
                }
            }

            foreach (var transaction in transactions)
            {
                transaction.Category = validCategory.Name;
                transaction.CategoryId = validCategory.Id;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"{transactions.Count} transactions categorized " +
                $"as {validCategory.Name}." +
                ruleMessage;

            return RedirectToAction(
                nameof(Index),
                new { categoryFilter, tag });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AutoCategorize()
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var transactions = await _context.Transactions
                .Where(t =>
                    t.Account.UserId == userId &&
                    (t.Category == null ||
                     t.Category.Trim() == "" ||
                     t.Category.Trim() == "Uncategorized"))
                .ToListAsync();

            var categorizedCount = 0;

            foreach (var transaction in transactions)
            {
                var category = await _categoryService.CategorizeAsync(
                    userId,
                    transaction.Description);

                if (category is null)
                {
                    continue;
                }

                transaction.Category = category.Name;
                transaction.CategoryId = category.Id;

                categorizedCount++;
            }

            if (categorizedCount > 0)
            {
                await _context.SaveChangesAsync();
            }

            var remainingCount =
                transactions.Count - categorizedCount;

            TempData["Success"] =
                $"Automatically categorized {categorizedCount:N0} " +
                $"transactions. {remainingCount:N0} remain uncategorized.";

            return RedirectToAction(
                nameof(Index),
                new { categoryFilter = "Uncategorized" });
        }

        private async Task<Category?> GetCategoryAsync(
    string userId,
    string? categoryName)
        {
            if (string.IsNullOrWhiteSpace(categoryName))
            {
                return null;
            }

            categoryName = categoryName.Trim();

            return await _context.Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.UserId == userId &&
                    c.IsActive &&
                    c.Name == categoryName);
        }

        private static bool IsUncategorized(string? category)
        {
            return string.IsNullOrWhiteSpace(category) ||
                string.Equals(
                    category.Trim(),
                    "Uncategorized",
                    StringComparison.OrdinalIgnoreCase);
        }

        private async Task<ReconcileTransactionsViewModel?>
    GetReconciliationPairAsync(
        string userId,
        int[]? ids)
        {
            if (ids is null ||
                ids.Length != 2 ||
                ids.Distinct().Count() != 2)
            {
                return null;
            }

            var transactions = await _context.Transactions
                .Include(t => t.Account)
                .Include(t => t.Tags)
                .Include(t => t.ImportHashes)
                .AsSplitQuery()
                .Where(t =>
                    t.Account.UserId == userId &&
                    ids.Contains(t.Id))
                .ToListAsync();

            if (transactions.Count != 2)
            {
                return null;
            }

            if (transactions.Count(t => t.IsPending) != 1)
            {
                return null;
            }

            var pending = transactions.Single(t => t.IsPending);
            var posted = transactions.Single(t => !t.IsPending);

            if (pending.AccountId != posted.AccountId ||
                pending.Amount != posted.Amount ||
                Math.Abs(
                    (pending.Date.Date - posted.Date.Date).TotalDays) > 7)
            {
                return null;
            }

            if (pending.Source != TransactionSource.FileImport ||
                posted.Source != TransactionSource.FileImport)
            {
                return null;
            }

            return new ReconcileTransactionsViewModel
            {
                Pending = pending,
                Posted = posted
            };
        }

        [HttpGet]
        public async Task<IActionResult> Reconcile(int[]? ids)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var model = await GetReconciliationPairAsync(
                userId,
                ids);

            if (model is null)
            {
                TempData["Error"] =
                    "Select one pending and one posted " +
                    "imported transaction with matching " +
                    "accounts, amounts and compatible dates.";

                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmReconciliation(int pendingId, int postedId)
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

            var model = await GetReconciliationPairAsync(
                userId,
                new[] { pendingId, postedId });

            if (model is null ||
                model.Pending.Id != pendingId ||
                model.Posted.Id != postedId)
            {
                TempData["Error"] =
                    "The transactions are no longer eligible " +
                    "for reconciliation.";

                return RedirectToAction(nameof(Index));
            }

            var pending = model.Pending;
            var posted = model.Posted;

            IActionResult Fail(string message)
            {
                ModelState.AddModelError(string.Empty, message);

                return View("Reconcile", model);
            }

            // Ensure legacy category assignments have been migrated.
            if ((pending.CategoryId is null &&
                 !IsUncategorized(pending.Category)) ||
                (posted.CategoryId is null &&
                 !IsUncategorized(posted.Category)))
            {
                return Fail(
                    "One or more category assignments " +
                    "have not been migrated.");
            }

            // Never silently discard conflicting categories.
            if (pending.CategoryId.HasValue &&
                posted.CategoryId.HasValue &&
                pending.CategoryId != posted.CategoryId)
            {
                return Fail(
                    "The transactions have different categories. " +
                    "Resolve the category conflict before merging.");
            }

            var categoryId =
                posted.CategoryId ?? pending.CategoryId;

            Category? category = null;

            if (categoryId.HasValue)
            {
                category = await _context.Categories
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c =>
                        c.Id == categoryId.Value &&
                        c.UserId == userId);

                if (category is null)
                {
                    return Fail("The assigned category is invalid.");
                }
            }

            // Merge tags without introducing duplicates.
            var combinedTags = posted.Tags
                .Select(t => t.Name)
                .Concat(pending.Tags.Select(t => t.Name))
                .DistinctBy(TransactionTagNames.Normalize)
                .ToList();

            if (combinedTags.Count > 10)
            {
                return Fail(
                    "The combined transactions exceed " +
                    "the maximum of 10 tags.");
            }

            // Preserve notes from both transactions.
            var combinedNotes = string.Join(
                Environment.NewLine,
                new[] { posted.Notes, pending.Notes }
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Select(n => n!)
                    .Distinct(StringComparer.Ordinal));

            if (combinedNotes.Length > 500)
            {
                return Fail(
                    "The combined notes exceed 500 characters. " +
                    "Edit the notes before reconciling.");
            }

            // All validation is complete.
            posted.CategoryId = category?.Id;
            posted.Category = category?.Name;

            posted.Notes = string.IsNullOrWhiteSpace(combinedNotes)
                ? null
                : combinedNotes;

            posted.IsRecurring =
                posted.IsRecurring || pending.IsRecurring;

            if (string.IsNullOrWhiteSpace(posted.Merchant))
            {
                posted.Merchant = pending.Merchant;
            }

            TransactionTagNames.Apply(posted, combinedTags);

            // Transfer all historical hashes to the
            // surviving posted transaction.
            foreach (var importHash in pending.ImportHashes.ToList())
            {
                importHash.Transaction = posted;
                importHash.TransactionId = posted.Id;
            }

            // Synchronize the tracked relationships
            // before deleting the pending transaction.
            _context.ChangeTracker.DetectChanges();

            _context.Transactions.Remove(pending); TransactionTagNames.Apply(posted, combinedTags);

            // Transfer all historical hashes to the
            // surviving posted transaction.
            foreach (var importHash in pending.ImportHashes.ToList())
            {
                importHash.Transaction = posted;
                importHash.TransactionId = posted.Id;
            }

            // Synchronize the tracked relationships
            // before deleting the pending transaction.
            _context.ChangeTracker.DetectChanges();

            _context.Transactions.Remove(pending);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"Transactions #{pendingId} and #{postedId} " +
                $"successfully reconciled. " +
                $"Transaction #{postedId} retained.";

            return RedirectToAction(nameof(Index));
        }

    }
}
using Microsoft.EntityFrameworkCore;
using TheAccountant.Web.Data;
using TheAccountant.Web.Interfaces;
using TheAccountant.Web.Models;
using TheAccountant.Web.Models.Enums;
using TheAccountant.Web.Models.Reporting;
using TheAccountant.Web.Models.ViewModels;

namespace TheAccountant.Web.Services
{
    public class ReportingService : IReportingService
    {
        private readonly ApplicationDbContext _context;

        public ReportingService(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<FinancialReportViewModel> BuildAsync(
            string userId,
            ReportFilter filter)
        {
            var transactions = await BuildQuery(
                    userId,
                    filter)
                .Include(t => t.Account)
                .Include(t => t.CategoryDefinition)
                .Include(t => t.Tags)
                .ToListAsync();

            var classified = transactions
                .Select(t => new
                {
                    Transaction = t,
                    Kind = TransactionClassifier.Classify(t)
                })
                .ToList();

            var spending = classified
                .Where(x => x.Kind == CashFlowKind.Spending)
                .Select(x => x.Transaction)
                .ToList();

            var income = classified
                .Where(x => x.Kind == CashFlowKind.Income)
                .Select(x => x.Transaction)
                .ToList();

            var model = new FinancialReportViewModel
            {
                Filter = filter,

                Income = income.Sum(t => t.Amount),

                Spending = spending.Sum(t =>
                    Math.Abs(t.Amount)),

                TransactionCount = transactions.Count,

                SpendingTransactionCount = spending.Count,

                Months = BuildMonthlyReport(
                    filter,
                    income,
                    spending),

                Categories = BuildCategoryReport(spending),

                Tags = BuildTagReport(spending),

                SpendingTransactions = spending
                    .OrderByDescending(t => t.Date)
                    .ThenByDescending(t => t.Id)
                    .Take(50)
                    .ToList()
            };

            await PopulateFilterOptionsAsync(
                userId,
                model);

            return model;
        }

        private IQueryable<Transaction> BuildQuery(
            string userId,
            ReportFilter filter)
        {
            var start = filter.StartDate.Date;
            var end = filter.EndDate.Date;

            if (end < start ||
                end == DateTime.MaxValue.Date)
            {
                throw new ArgumentException(
                    "Invalid reporting date range.");
            }

            var endExclusive = end.AddDays(1);

            var query = _context.Transactions
                .AsNoTracking()
                .Where(t =>
                    t.Account.UserId == userId &&
                    t.Date >= start &&
                    t.Date < endExclusive);

            if (!filter.IncludePending)
            {
                query = query.Where(t => !t.IsPending);
            }

            if (filter.AccountId.HasValue)
            {
                query = query.Where(t =>
                    t.AccountId == filter.AccountId.Value);
            }

            if (filter.UncategorizedOnly)
            {
                query = query.Where(t =>
                    t.CategoryId == null);
            }
            else if (filter.CategoryId.HasValue)
            {
                query = query.Where(t =>
                    t.CategoryId == filter.CategoryId.Value);
            }

            if (filter.UntaggedOnly)
            {
                query = query.Where(t => !t.Tags.Any());
            }
            else
            {
                IQueryable<int>? matchingIds = null;

                foreach (var group in filter.TagGroups)
                {
                    var groupTags = group.Tags
                        .Select(TransactionTagNames.Normalize)
                        .Where(t => !string.IsNullOrWhiteSpace(t))
                        .Distinct()
                        .ToList();

                    if (groupTags.Count == 0)
                    {
                        continue;
                    }

                    var groupQuery = query;

                    // AND conditions within this group.
                    foreach (var groupTag in groupTags)
                    {
                        groupQuery = groupQuery.Where(t =>
                            t.Tags.Any(tag =>
                                tag.NormalizedName == groupTag));
                    }

                    var groupIds = groupQuery.Select(t => t.Id);

                    // OR conditions between groups.
                    matchingIds = matchingIds is null
                        ? groupIds
                        : matchingIds.Union(groupIds);
                }

                if (matchingIds is not null)
                {
                    query = query.Where(t =>
                        matchingIds.Contains(t.Id));
                }

                // Drill-down conditions always narrow the results.
                foreach (var drillTag in filter.DrillTags
                    .Select(TransactionTagNames.Normalize)
                    .Distinct())
                {
                    query = query.Where(t =>
                        t.Tags.Any(tag =>
                            tag.NormalizedName == drillTag));
                }
            }

            return query;
        }

        private static List<ReportMonth> BuildMonthlyReport(
            ReportFilter filter,
            List<Transaction> income,
            List<Transaction> spending)
        {
            var result = new List<ReportMonth>();

            var incomeByMonth = income
                .GroupBy(t => (t.Date.Year, t.Date.Month))
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(t => t.Amount));

            var spendingByMonth = spending
                .GroupBy(t => (t.Date.Year, t.Date.Month))
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(t => Math.Abs(t.Amount)));

            var month = new DateTime(
                filter.StartDate.Year,
                filter.StartDate.Month,
                1);

            var lastMonth = new DateTime(
                filter.EndDate.Year,
                filter.EndDate.Month,
                1);

            while (month <= lastMonth)
            {
                var key = (month.Year, month.Month);

                result.Add(new ReportMonth(
                    month,
                    incomeByMonth.GetValueOrDefault(key),
                    spendingByMonth.GetValueOrDefault(key)));

                if (month == lastMonth)
                {
                    break;
                }

                month = month.AddMonths(1);
            }

            return result;
        }

        private static List<ReportCategory> BuildCategoryReport(
            List<Transaction> spending)
        {
            return spending
                .GroupBy(t => new
                {
                    t.CategoryId,

                    Name = t.CategoryDefinition?.Name
                        ?? "Uncategorized"
                })
                .Select(g => new ReportCategory(
                    g.Key.CategoryId,
                    g.Key.Name,
                    g.Sum(t => Math.Abs(t.Amount)),
                    g.Count()))
                .OrderByDescending(c => c.Amount)
                .ThenBy(c => c.Name)
                .ToList();
        }

        private static List<ReportTag> BuildTagReport(
            List<Transaction> spending)
        {
            var result = spending
                .SelectMany(t => t.Tags
                    .Select(tag => new
                    {
                        tag.NormalizedName,
                        tag.Name,
                        Transaction = t
                    }))
                .GroupBy(x => x.NormalizedName)
                .Select(g => new ReportTag(
                    g.Key,
                    g.First().Name,
                    g.Sum(x =>
                        Math.Abs(x.Transaction.Amount)),
                    g.Count()))
                .ToList();

            var untagged = spending
                .Where(t => !t.Tags.Any())
                .ToList();

            if (untagged.Count > 0)
            {
                result.Add(new ReportTag(
                    null,
                    "Untagged",
                    untagged.Sum(t => Math.Abs(t.Amount)),
                    untagged.Count));
            }

            return result
                .OrderByDescending(t => t.Amount)
                .ThenBy(t => t.Name)
                .ToList();
        }

        private async Task PopulateFilterOptionsAsync(
            string userId,
            FinancialReportViewModel model)
        {
            model.AccountOptions = await _context.Accounts
                .AsNoTracking()
                .Where(a => a.UserId == userId)
                .OrderBy(a => a.InstitutionName)
                .ThenBy(a => a.AccountName)
                .Select(a => new ReportOption(
                    a.Id,
                    a.InstitutionName + " " +
                    a.AccountName +
                    (a.LastFour != null
                        ? " •••• " + a.LastFour
                        : "")))
                .ToListAsync();

            model.CategoryOptions = await _context.Categories
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .OrderBy(c => c.SortOrder)
                .ThenBy(c => c.Name)
                .Select(c => new ReportOption(
                    c.Id,
                    c.Name))
                .ToListAsync();

            var tags = await _context.TransactionTags
                .AsNoTracking()
                .Where(t =>
                    t.Transaction.Account.UserId == userId)
                .Select(t => new
                {
                    t.Name,
                    t.NormalizedName
                })
                .Distinct()
                .ToListAsync();

            model.TagOptions = tags
                .GroupBy(t => t.NormalizedName)
                .Select(g => new ReportTagOption(
                    g.Key,
                    g.OrderBy(t => t.Name).First().Name))
                .OrderBy(t => t.Name)
                .ToList();
        }
    }
}
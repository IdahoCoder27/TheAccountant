using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TheAccountant.Web.Interfaces;
using TheAccountant.Web.Models;
using TheAccountant.Web.Services;
using TheAccountant.Web.Models.Reporting;

namespace TheAccountant.Web.Controllers
{
    [Authorize]
    public class ReportsController : Controller
    {
        private readonly IReportingService _reportingService;

        private readonly UserManager<ApplicationUser> _userManager;

        public ReportsController(
            IReportingService reportingService,
            UserManager<ApplicationUser> userManager)
        {
            _reportingService = reportingService;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            [Bind(Prefix = "Filter")] ReportFilter filter)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                return BadRequest("Invalid report filters.");
            }

            filter.StartDate = filter.StartDate.Date;
            filter.EndDate = filter.EndDate.Date;

            if (filter.EndDate < filter.StartDate ||
                filter.EndDate == DateTime.MaxValue.Date)
            {
                return BadRequest("Invalid date range.");
            }

            if (filter.UncategorizedOnly)
            {
                filter.CategoryId = null;
            }

            if (filter.UntaggedOnly)
            {
                filter.TagGroups.Clear();
                filter.DrillTags.Clear();
            }
            else
            {
                filter.TagGroups = filter.TagGroups
                    .Where(group => group is not null)
                    .Select(group => new ReportTagGroup
                    {
                        Tags = NormalizeTags(group.Tags)
                    })
                    .Where(group => group.Tags.Count > 0)
                    .ToList();

                filter.DrillTags = NormalizeTags(filter.DrillTags);

                if (filter.TagGroups.Count > 10 ||
                    filter.TagGroups
                        .SelectMany(g => g.Tags)
                        .Concat(filter.DrillTags)
                        .Count() > 30)
                {
                    return BadRequest(
                        "Use up to 10 groups and 30 tag conditions.");
                }

                if (filter.TagGroups
                    .SelectMany(g => g.Tags)
                    .Concat(filter.DrillTags)
                    .Any(t => t.Length > 80))
                {
                    return BadRequest("Invalid tag filter.");
                }
            }

            ModelState.Clear();

            var model = await _reportingService.BuildAsync(
                userId,
                filter);

            return View(model);
        }

        private static List<string> NormalizeTags(
                IEnumerable<string>? tags)
        {
            return (tags ?? Enumerable.Empty<string>())
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Select(TransactionTagNames.Normalize)
                .Distinct(StringComparer.Ordinal)
                .ToList();
        }
    }
}
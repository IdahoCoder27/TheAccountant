using TheAccountant.Web.Models.Reporting;
using TheAccountant.Web.Models.ViewModels;

namespace TheAccountant.Web.Interfaces
{
    public interface IReportingService
    {
        Task<FinancialReportViewModel> BuildAsync(
            string userId,
            ReportFilter filter);
    }
}
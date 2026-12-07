using TheAccountant.Web.Models.Reporting;

namespace TheAccountant.Web.Models.ViewModels
{
    public class FinancialReportViewModel
    {
        public ReportFilter Filter { get; set; } = new();

        public decimal Income { get; set; }

        public decimal Spending { get; set; }

        public decimal NetCashFlow => Income - Spending;

        public int TransactionCount { get; set; }

        public int SpendingTransactionCount { get; set; }

        public List<ReportMonth> Months { get; set; } = new();

        public List<ReportCategory> Categories { get; set; } = new();

        public List<ReportTag> Tags { get; set; } = new();

        public List<ReportOption> AccountOptions { get; set; } = new();

        public List<ReportOption> CategoryOptions { get; set; } = new();

        public List<ReportTagOption> TagOptions { get; set; } = new();

        public List<Transaction> SpendingTransactions
        { get; set; } = new();
    }

    public record ReportMonth(
        DateTime MonthStart,
        decimal Income,
        decimal Spending)
    {
        public decimal NetCashFlow => Income - Spending;

        public string Label => MonthStart.ToString("MMM yyyy");
    }

    public record ReportCategory(
        int? CategoryId,
        string Name,
        decimal Amount,
        int TransactionCount);

    public record ReportTag(
        string? NormalizedName,
        string Name,
        decimal Amount,
        int TransactionCount);

    public record ReportOption(
        int Id,
        string Name);

    public record ReportTagOption(
        string NormalizedName,
        string Name);
}
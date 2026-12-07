using System.ComponentModel.DataAnnotations;

namespace TheAccountant.Web.Models.Reporting
{
    public class ReportFilter
    {
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; } =
            new DateTime(
                DateTime.Today.Year,
                DateTime.Today.Month,
                1).AddMonths(-5);

        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; } =
            DateTime.Today;

        public int? AccountId { get; set; }

        public int? CategoryId { get; set; }

        public List<ReportTagGroup> TagGroups { get; set; } = new();

        public List<string> DrillTags { get; set; } = new();

        public bool UncategorizedOnly { get; set; }

        public bool UntaggedOnly { get; set; }

        public bool IncludePending { get; set; }
    }
}
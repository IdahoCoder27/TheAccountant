namespace TheAccountant.Web.Models.ViewModels
{
    public class CategoryListItemViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int SortOrder { get; set; }

        public bool IsActive { get; set; }

        public int TransactionCount { get; set; }

        public int RuleCount { get; set; }
    }
}
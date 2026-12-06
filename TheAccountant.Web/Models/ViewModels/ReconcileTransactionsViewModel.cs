namespace TheAccountant.Web.Models.ViewModels
{
    public class ReconcileTransactionsViewModel
    {
        public Transaction Pending { get; set; } = null!;

        public Transaction Posted { get; set; } = null!;
    }
}
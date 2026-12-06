using System.ComponentModel.DataAnnotations;

namespace TheAccountant.Web.Models
{
    public class TransactionImportHash
    {
        public int Id { get; set; }

        public int TransactionId { get; set; }

        public Transaction Transaction { get; set; } = null!;

        [Required]
        [StringLength(64)]
        public string Hash { get; set; } = string.Empty;

        public DateTime CreatedUtc { get; set; }
            = DateTime.UtcNow;
    }
}
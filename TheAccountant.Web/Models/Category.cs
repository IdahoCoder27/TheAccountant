using System.ComponentModel.DataAnnotations;

namespace TheAccountant.Web.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public ApplicationUser User { get; set; } = null!;

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public int SortOrder { get; set; } = 100;

        public DateTime CreatedUtc { get; set; }
            = DateTime.UtcNow;
    }
}
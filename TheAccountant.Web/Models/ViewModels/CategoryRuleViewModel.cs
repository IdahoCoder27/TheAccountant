using System.ComponentModel.DataAnnotations;

namespace TheAccountant.Web.Models.ViewModels
{
    public class CategoryRuleViewModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200, MinimumLength = 3)]
        [Display(Name = "Description Pattern")]
        public string Pattern { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Category { get; set; } = string.Empty;

        [Range(0, 10000)]
        public int Priority { get; set; } = 100;

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}
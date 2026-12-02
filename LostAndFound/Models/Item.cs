using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LostAndFound.Models
{
    [Table("Items")]
    public class Item
    {
        [Key]
        public int ItemId { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(100, ErrorMessage = "Title cannot exceed 100 characters")]
        [Display(Name = "Item Title")]
        public string Title { get; set; }

        [Required(ErrorMessage = "Description is required")]
        [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Item type is required")]
        [StringLength(10)]
        [Display(Name = "Item Type")]
        public string ItemType { get; set; }

        [Required(ErrorMessage = "Date is required")]
        [StringLength(20)]
        public string Date { get; set; }

        [Required(ErrorMessage = "Status is required")]
        [StringLength(20)]
        [Display(Name = "Status")]
        public string Status { get; set; }

        [StringLength(260)]
        [Display(Name = "Image")]
        public string ImagePath { get; set; }

        [Required(ErrorMessage = "Reporter name is required")]
        [StringLength(100)]
        [Display(Name = "Reporter Name")]
        public string ReporterName { get; set; }

        [Required(ErrorMessage = "Reporter email is required")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address")]
        [StringLength(150)]
        [Display(Name = "Reporter Email")]
        public string ReporterEmail { get; set; }

        public int UserId { get; set; }

        [Required(ErrorMessage = "Category is required")]
        [Display(Name = "Category")]
        public int? CategoryId { get; set; }

        [Required(ErrorMessage = "Location is required")]
        [Display(Name = "Location")]
        public int? LocationId { get; set; }
    }
}

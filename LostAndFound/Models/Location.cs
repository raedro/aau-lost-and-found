using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LostAndFound.Models
{
    [Table("Locations")]
    public class Location
    {
        [Key]
        public int LocationId { get; set; }

        [Required(ErrorMessage = "Location name is required")]
        [StringLength(100)]
        [Display(Name = "Location Name")]
        public string LocationName { get; set; }
    }
}

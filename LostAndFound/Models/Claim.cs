using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LostAndFound.Models
{
    [Table("Claims")]
    public class Claim
    {
        [Key]
        public int ClaimId { get; set; }

        [Required]
        public int ItemId { get; set; }

        [Required]
        public int UserId { get; set; }

        public DateTime ClaimDate { get; set; }

        [Required]
        [StringLength(20)]
        [Display(Name = "Status")]
        public string Status { get; set; }

        [NotMapped] public string ItemTitle    { get; set; }
        [NotMapped] public string ClaimantName { get; set; }
    }
}

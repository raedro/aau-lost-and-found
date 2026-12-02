using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LostAndFound.Models
{
    [Table("Messages")]
    public class Message
    {
        [Key]
        public int MessageId { get; set; }

        [Required]
        public int SenderId { get; set; }

        [Required]
        public int ReceiverId { get; set; }

        [Required]
        public int ItemId { get; set; }

        [Required(ErrorMessage = "Message text is required")]
        [StringLength(2000, ErrorMessage = "Message cannot exceed 2000 characters")]
        [Display(Name = "Message")]
        public string MessageText { get; set; }

        public DateTime Date { get; set; }

        [NotMapped] public string SenderName   { get; set; }
        [NotMapped] public string ReceiverName { get; set; }
        [NotMapped] public string ItemTitle    { get; set; }
    }
}

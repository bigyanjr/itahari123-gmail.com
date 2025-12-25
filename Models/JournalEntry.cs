using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UsersApp.Models
{
    public class JournalEntry
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime EntryDate { get; set; }

        [Required]
        public string Content { get; set; } // Changed from StringLength to support longer content

        [StringLength(200)]
        public string? Title { get; set; }

        public bool IsMarkdown { get; set; } = false; // Indicates if content is markdown

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }

        [ForeignKey("UserId")]
        public virtual Users? User { get; set; }

        // Many-to-many relationship with Tags
        public virtual ICollection<Tag> Tags { get; set; } = new List<Tag>();
    }
}


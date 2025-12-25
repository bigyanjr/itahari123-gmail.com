using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UsersApp.Models
{
    public class UserTheme
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [StringLength(50)]
        public string ThemeName { get; set; } = "light"; // light, dark, custom

        [StringLength(7)]
        public string PrimaryColor { get; set; } = "#667eea";

        [StringLength(7)]
        public string SecondaryColor { get; set; } = "#764ba2";

        [StringLength(7)]
        public string BackgroundColor { get; set; } = "#ffffff";

        [StringLength(7)]
        public string TextColor { get; set; } = "#000000";

        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        [ForeignKey("UserId")]
        public virtual Users? User { get; set; }
    }
}


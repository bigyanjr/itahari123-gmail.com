using System.ComponentModel.DataAnnotations;

namespace UsersApp.ViewModels
{
    public class JournalEntryViewModel
    {
        public int? Id { get; set; }

        [Required(ErrorMessage = "Date is required")]
        [DataType(DataType.Date)]
        public DateTime EntryDate { get; set; } = DateTime.Today;

        [StringLength(200)]
        public string? Title { get; set; }

        [Required(ErrorMessage = "Content is required")]
        public string Content { get; set; } = string.Empty;

        public bool IsMarkdown { get; set; } = false;

        public List<int> TagIds { get; set; } = new List<int>();

        public List<TagViewModel> AvailableTags { get; set; } = new List<TagViewModel>();
    }

    public class TagViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = "#667eea";
        public bool IsSelected { get; set; }
    }

    public class JournalSearchViewModel
    {
        public string? SearchTerm { get; set; }
        public List<int>? TagIds { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? SortBy { get; set; } = "date_desc";
    }
}


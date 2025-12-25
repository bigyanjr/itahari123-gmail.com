using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;
using UsersApp.Data;
using UsersApp.Models;
using UsersApp.ViewModels;

namespace UsersApp.Controllers
{
    [Authorize]
    public class JournalController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<Users> _userManager;

        public JournalController(AppDbContext context, UserManager<Users> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Calendar view with search and filter
        public async Task<IActionResult> Index(int? year, int? month, JournalSearchViewModel? searchModel)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var targetDate = DateTime.Now;
            if (year.HasValue && month.HasValue)
            {
                targetDate = new DateTime(year.Value, month.Value, 1);
            }

            var startDate = new DateTime(targetDate.Year, targetDate.Month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            // Build query with search and filters
            var query = _context.JournalEntries
                .Include(e => e.Tags)
                .Where(e => e.UserId == user.Id && e.EntryDate >= startDate && e.EntryDate <= endDate);

            if (searchModel != null)
            {
                if (!string.IsNullOrEmpty(searchModel.SearchTerm))
                {
                    query = query.Where(e => 
                        e.Title.Contains(searchModel.SearchTerm) || 
                        e.Content.Contains(searchModel.SearchTerm));
                }

                if (searchModel.TagIds != null && searchModel.TagIds.Any())
                {
                    query = query.Where(e => e.Tags.Any(t => searchModel.TagIds.Contains(t.Id)));
                }

                if (searchModel.StartDate.HasValue)
                {
                    query = query.Where(e => e.EntryDate >= searchModel.StartDate.Value);
                }

                if (searchModel.EndDate.HasValue)
                {
                    query = query.Where(e => e.EntryDate <= searchModel.EndDate.Value);
                }

                // Sorting
                switch (searchModel.SortBy)
                {
                    case "date_asc":
                        query = query.OrderBy(e => e.EntryDate);
                        break;
                    case "title_asc":
                        query = query.OrderBy(e => e.Title ?? "");
                        break;
                    case "title_desc":
                        query = query.OrderByDescending(e => e.Title ?? "");
                        break;
                    default:
                        query = query.OrderByDescending(e => e.EntryDate);
                        break;
                }
            }
            else
            {
                query = query.OrderByDescending(e => e.EntryDate);
            }

            var entries = await query.ToListAsync();

            ViewBag.Year = targetDate.Year;
            ViewBag.Month = targetDate.Month;
            ViewBag.MonthName = targetDate.ToString("MMMM yyyy");
            ViewBag.PrevMonth = startDate.AddMonths(-1);
            ViewBag.NextMonth = startDate.AddMonths(1);
            ViewBag.EntriesByDate = entries.GroupBy(e => e.EntryDate.Date).ToDictionary(g => g.Key, g => g.ToList());
            
            // Get all tags for filter
            var allTags = await _context.Tags
                .Where(t => t.UserId == user.Id)
                .ToListAsync();
            ViewBag.AllTags = allTags;

            return View(entries);
        }

        // Search action
        [HttpPost]
        public async Task<IActionResult> Search(JournalSearchViewModel searchModel)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var query = _context.JournalEntries
                .Include(e => e.Tags)
                .Where(e => e.UserId == user.Id);

            if (!string.IsNullOrEmpty(searchModel.SearchTerm))
            {
                query = query.Where(e => 
                    e.Title.Contains(searchModel.SearchTerm) || 
                    e.Content.Contains(searchModel.SearchTerm));
            }

            if (searchModel.TagIds != null && searchModel.TagIds.Any())
            {
                query = query.Where(e => e.Tags.Any(t => searchModel.TagIds.Contains(t.Id)));
            }

            if (searchModel.StartDate.HasValue)
            {
                query = query.Where(e => e.EntryDate >= searchModel.StartDate.Value);
            }

            if (searchModel.EndDate.HasValue)
            {
                query = query.Where(e => e.EntryDate <= searchModel.EndDate.Value);
            }

            switch (searchModel.SortBy)
            {
                case "date_asc":
                    query = query.OrderBy(e => e.EntryDate);
                    break;
                case "title_asc":
                    query = query.OrderBy(e => e.Title ?? "");
                    break;
                case "title_desc":
                    query = query.OrderByDescending(e => e.Title ?? "");
                    break;
                default:
                    query = query.OrderByDescending(e => e.EntryDate);
                    break;
            }

            var entries = await query.ToListAsync();
            var allTags = await _context.Tags.Where(t => t.UserId == user.Id).ToListAsync();
            
            ViewBag.AllTags = allTags;
            ViewBag.SearchModel = searchModel;

            return View("SearchResults", entries);
        }

        // View entry for a specific date
        public async Task<IActionResult> ViewEntry(DateTime? date, int? id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            JournalEntry? entry = null;

            if (id.HasValue)
            {
                entry = await _context.JournalEntries
                    .Include(e => e.Tags)
                    .FirstOrDefaultAsync(e => e.Id == id.Value && e.UserId == user.Id);
            }
            else if (date.HasValue)
            {
                entry = await _context.JournalEntries
                    .Include(e => e.Tags)
                    .FirstOrDefaultAsync(e => e.UserId == user.Id && e.EntryDate.Date == date.Value.Date);
            }

            if (entry == null)
            {
                return RedirectToAction("Create", new { date = date ?? DateTime.Today });
            }

            var viewModel = new JournalEntryViewModel
            {
                Id = entry.Id,
                EntryDate = entry.EntryDate,
                Title = entry.Title,
                Content = entry.Content,
                IsMarkdown = entry.IsMarkdown,
                TagIds = entry.Tags.Select(t => t.Id).ToList()
            };

            ViewBag.EntryTags = entry.Tags.ToList();

            return View(viewModel);
        }

        // Create new entry
        public async Task<IActionResult> Create(DateTime? date)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var availableTags = await _context.Tags
                .Where(t => t.UserId == user.Id)
                .Select(t => new TagViewModel
                {
                    Id = t.Id,
                    Name = t.Name,
                    Color = t.Color,
                    IsSelected = false
                })
                .ToListAsync();

            var viewModel = new JournalEntryViewModel
            {
                EntryDate = date ?? DateTime.Today,
                AvailableTags = availableTags
            };
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(JournalEntryViewModel viewModel)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return RedirectToAction("Login", "Account");

                var entry = new JournalEntry
                {
                    UserId = user.Id,
                    EntryDate = viewModel.EntryDate,
                    Title = viewModel.Title,
                    Content = viewModel.Content,
                    IsMarkdown = viewModel.IsMarkdown,
                    CreatedAt = DateTime.Now
                };

                // Add tags
                if (viewModel.TagIds != null && viewModel.TagIds.Any())
                {
                    var tags = await _context.Tags
                        .Where(t => viewModel.TagIds.Contains(t.Id) && t.UserId == user.Id)
                        .ToListAsync();
                    entry.Tags = tags;
                }

                _context.JournalEntries.Add(entry);
                await _context.SaveChangesAsync();

                return RedirectToAction("Index", new { year = viewModel.EntryDate.Year, month = viewModel.EntryDate.Month });
            }

            var userForTags = await _userManager.GetUserAsync(User);
            if (userForTags != null)
            {
                viewModel.AvailableTags = await _context.Tags
                    .Where(t => t.UserId == userForTags.Id)
                    .Select(t => new TagViewModel
                    {
                        Id = t.Id,
                        Name = t.Name,
                        Color = t.Color,
                        IsSelected = viewModel.TagIds != null && viewModel.TagIds.Contains(t.Id)
                    })
                    .ToListAsync();
            }

            return View(viewModel);
        }

        // Edit entry
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var entry = await _context.JournalEntries
                .Include(e => e.Tags)
                .FirstOrDefaultAsync(e => e.Id == id && e.UserId == user.Id);

            if (entry == null)
            {
                return NotFound();
            }

            var availableTags = await _context.Tags
                .Where(t => t.UserId == user.Id)
                .Select(t => new TagViewModel
                {
                    Id = t.Id,
                    Name = t.Name,
                    Color = t.Color,
                    IsSelected = entry.Tags.Any(et => et.Id == t.Id)
                })
                .ToListAsync();

            var viewModel = new JournalEntryViewModel
            {
                Id = entry.Id,
                EntryDate = entry.EntryDate,
                Title = entry.Title,
                Content = entry.Content,
                IsMarkdown = entry.IsMarkdown,
                TagIds = entry.Tags.Select(t => t.Id).ToList(),
                AvailableTags = availableTags
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(JournalEntryViewModel viewModel)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null) return RedirectToAction("Login", "Account");

                var entry = await _context.JournalEntries
                    .Include(e => e.Tags)
                    .FirstOrDefaultAsync(e => e.Id == viewModel.Id && e.UserId == user.Id);

                if (entry == null)
                {
                    return NotFound();
                }

                entry.Title = viewModel.Title;
                entry.Content = viewModel.Content;
                entry.EntryDate = viewModel.EntryDate;
                entry.IsMarkdown = viewModel.IsMarkdown;
                entry.UpdatedAt = DateTime.Now;

                // Update tags
                entry.Tags.Clear();
                if (viewModel.TagIds != null && viewModel.TagIds.Any())
                {
                    var tags = await _context.Tags
                        .Where(t => viewModel.TagIds.Contains(t.Id) && t.UserId == user.Id)
                        .ToListAsync();
                    entry.Tags = tags;
                }

                _context.Update(entry);
                await _context.SaveChangesAsync();

                return RedirectToAction("Index", new { year = viewModel.EntryDate.Year, month = viewModel.EntryDate.Month });
            }

            var userForTags = await _userManager.GetUserAsync(User);
            if (userForTags != null)
            {
                viewModel.AvailableTags = await _context.Tags
                    .Where(t => t.UserId == userForTags.Id)
                    .Select(t => new TagViewModel
                    {
                        Id = t.Id,
                        Name = t.Name,
                        Color = t.Color,
                        IsSelected = viewModel.TagIds != null && viewModel.TagIds.Contains(t.Id)
                    })
                    .ToListAsync();
            }

            return View(viewModel);
        }

        // Delete entry
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var entry = await _context.JournalEntries
                .FirstOrDefaultAsync(e => e.Id == id && e.UserId == user.Id);

            if (entry != null)
            {
                _context.JournalEntries.Remove(entry);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }

        // Export functionality
        public async Task<IActionResult> Export(string format = "json")
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var entries = await _context.JournalEntries
                .Include(e => e.Tags)
                .Where(e => e.UserId == user.Id)
                .OrderByDescending(e => e.EntryDate)
                .ToListAsync();

            return format.ToLower() switch
            {
                "json" => ExportJson(entries),
                "csv" => ExportCsv(entries),
                "txt" => ExportTxt(entries),
                _ => ExportJson(entries)
            };
        }

        private IActionResult ExportJson(List<JournalEntry> entries)
        {
            var data = entries.Select(e => new
            {
                e.Id,
                e.Title,
                e.Content,
                e.EntryDate,
                e.CreatedAt,
                e.UpdatedAt,
                Tags = e.Tags.Select(t => new { t.Name, t.Color }).ToList()
            });

            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            var bytes = Encoding.UTF8.GetBytes(json);
            return File(bytes, "application/json", $"journal_export_{DateTime.Now:yyyyMMdd}.json");
        }

        private IActionResult ExportCsv(List<JournalEntry> entries)
        {
            var csv = new StringBuilder();
            csv.AppendLine("Date,Title,Content,Tags,Created At,Updated At");

            foreach (var entry in entries)
            {
                var tags = string.Join(";", entry.Tags.Select(t => t.Name));
                var content = entry.Content.Replace("\"", "\"\"").Replace("\n", " ").Replace("\r", " ");
                csv.AppendLine($"\"{entry.EntryDate:yyyy-MM-dd}\",\"{entry.Title ?? ""}\",\"{content}\",\"{tags}\",\"{entry.CreatedAt:yyyy-MM-dd HH:mm:ss}\",\"{entry.UpdatedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? ""}\"");
            }

            var bytes = Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"journal_export_{DateTime.Now:yyyyMMdd}.csv");
        }

        private IActionResult ExportTxt(List<JournalEntry> entries)
        {
            var txt = new StringBuilder();
            txt.AppendLine("JOURNAL EXPORT");
            txt.AppendLine($"Exported on: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            txt.AppendLine(new string('=', 50));

            foreach (var entry in entries)
            {
                txt.AppendLine();
                txt.AppendLine($"Date: {entry.EntryDate:yyyy-MM-dd}");
                txt.AppendLine($"Title: {entry.Title ?? "Untitled"}");
                if (entry.Tags.Any())
                {
                    txt.AppendLine($"Tags: {string.Join(", ", entry.Tags.Select(t => t.Name))}");
                }
                txt.AppendLine(new string('-', 50));
                txt.AppendLine(entry.Content);
                txt.AppendLine(new string('=', 50));
            }

            var bytes = Encoding.UTF8.GetBytes(txt.ToString());
            return File(bytes, "text/plain", $"journal_export_{DateTime.Now:yyyyMMdd}.txt");
        }
    }
}

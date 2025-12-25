using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UsersApp.Data;
using UsersApp.Models;

namespace UsersApp.Controllers
{
    [Authorize]
    public class TagController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<Users> _userManager;

        public TagController(AppDbContext context, UserManager<Users> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Get all tags for current user (AJAX)
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new List<object>());

            var tags = await _context.Tags
                .Where(t => t.UserId == user.Id)
                .OrderBy(t => t.Name)
                .Select(t => new { t.Id, t.Name, t.Color })
                .ToListAsync();

            return Json(tags);
        }

        // Create tag
        [HttpPost]
        public async Task<IActionResult> Create(string name, string color)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            if (string.IsNullOrWhiteSpace(name))
            {
                return Json(new { success = false, message = "Tag name is required" });
            }

            // Check if tag already exists
            var existingTag = await _context.Tags
                .FirstOrDefaultAsync(t => t.UserId == user.Id && t.Name.ToLower() == name.ToLower());

            if (existingTag != null)
            {
                return Json(new { success = false, message = "Tag already exists" });
            }

            var tag = new Tag
            {
                Name = name.Trim(),
                Color = color ?? "#667eea",
                UserId = user.Id,
                CreatedAt = DateTime.Now
            };

            _context.Tags.Add(tag);
            await _context.SaveChangesAsync();

            return Json(new { success = true, tag = new { tag.Id, tag.Name, tag.Color } });
        }

        // Update tag
        [HttpPost]
        public async Task<IActionResult> Update(int id, string name, string color)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            var tag = await _context.Tags
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == user.Id);

            if (tag == null)
            {
                return Json(new { success = false, message = "Tag not found" });
            }

            tag.Name = name.Trim();
            tag.Color = color ?? tag.Color;

            _context.Update(tag);
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }

        // Delete tag
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            var tag = await _context.Tags
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == user.Id);

            if (tag == null)
            {
                return Json(new { success = false, message = "Tag not found" });
            }

            _context.Tags.Remove(tag);
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }
    }
}


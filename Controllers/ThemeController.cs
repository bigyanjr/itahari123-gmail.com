using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UsersApp.Data;
using UsersApp.Models;

namespace UsersApp.Controllers
{
    [Authorize]
    public class ThemeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<Users> _userManager;

        public ThemeController(AppDbContext context, UserManager<Users> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Get current user theme
        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { themeName = "light" });

            var theme = await _context.UserThemes
                .FirstOrDefaultAsync(t => t.UserId == user.Id);

            if (theme == null)
            {
                // Create default theme
                theme = new UserTheme
                {
                    UserId = user.Id,
                    ThemeName = "light",
                    PrimaryColor = "#667eea",
                    SecondaryColor = "#764ba2",
                    BackgroundColor = "#ffffff",
                    TextColor = "#000000"
                };
                _context.UserThemes.Add(theme);
                await _context.SaveChangesAsync();
            }

            return Json(new
            {
                themeName = theme.ThemeName,
                primaryColor = theme.PrimaryColor,
                secondaryColor = theme.SecondaryColor,
                backgroundColor = theme.BackgroundColor,
                textColor = theme.TextColor
            });
        }

        // Update theme
        [HttpPost]
        public async Task<IActionResult> Update(string themeName, string? primaryColor = null, string? secondaryColor = null, string? backgroundColor = null, string? textColor = null)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            var theme = await _context.UserThemes
                .FirstOrDefaultAsync(t => t.UserId == user.Id);

            if (theme == null)
            {
                theme = new UserTheme
                {
                    UserId = user.Id,
                    ThemeName = themeName,
                    PrimaryColor = primaryColor ?? "#667eea",
                    SecondaryColor = secondaryColor ?? "#764ba2",
                    BackgroundColor = backgroundColor ?? "#ffffff",
                    TextColor = textColor ?? "#000000",
                    UpdatedAt = DateTime.Now
                };
                _context.UserThemes.Add(theme);
            }
            else
            {
                theme.ThemeName = themeName;
                if (primaryColor != null) theme.PrimaryColor = primaryColor;
                if (secondaryColor != null) theme.SecondaryColor = secondaryColor;
                if (backgroundColor != null) theme.BackgroundColor = backgroundColor;
                if (textColor != null) theme.TextColor = textColor;
                theme.UpdatedAt = DateTime.Now;
                _context.Update(theme);
            }

            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }
    }
}


using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Mcp;

namespace VetClinic.Controllers
{
    [Authorize]
    public class McpTokenController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public McpTokenController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        // GET: /McpToken
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            ViewData["HasToken"] = user.McpTokenHash != null;
            return View();
        }

        // POST: /McpToken/Generate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generate()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var token = McpTokenHelper.Generate();
            user.McpTokenHash = McpTokenHelper.Hash(token);
            await _userManager.UpdateAsync(user);

            // Shown ONCE: we don't store the token itself, so we can't show it again later
            TempData["NewToken"] = token;
            return RedirectToAction(nameof(Index));
        }

        // POST: /McpToken/Revoke
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Revoke()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            user.McpTokenHash = null;
            await _userManager.UpdateAsync(user);

            TempData["Message"] = "Your token was revoked. AI assistants using it can no longer access your data.";
            return RedirectToAction(nameof(Index));
        }
    }
}
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ECommerceApp.Data;
using ECommerceApp.Models;
using ECommerceApp.ViewModels;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Collections.Generic;
using System.Linq;
using ECommerceApp.Services;

namespace ECommerceApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;

        public AccountController(ApplicationDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                if (await _context.Utilisateurs.AnyAsync(u => u.Email == model.Email))
                {
                    ModelState.AddModelError("Email", "Cet email est déjà utilisé");
                    return View(model);
                }

                var salt = GenerateSalt();
                var hashedPassword = HashPassword(model.MotDePasse, salt);

                var utilisateur = new Utilisateur
                {
                    Nom = model.Nom,
                    Prenom = model.Prenom,
                    Email = model.Email,
                    Telephone = model.Telephone,
                    MotDePasseHache = hashedPassword,
                    SelMotDePasse = salt,
                    Role = "Client",
                    EstActif = true
                };

                _context.Utilisateurs.Add(utilisateur);
                await _context.SaveChangesAsync();

                await SignInUser(utilisateur);

                // Rediriger les admins vers le dashboard admin
                if (utilisateur.Role == "Admin")
                {
                    return Redirect("/Admin/Dashboard");
                }

                return RedirectToAction("Index", "Home");
            }

            return View(model);
        }

        public IActionResult Login(string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (ModelState.IsValid)
            {
                var utilisateur = await _context.Utilisateurs
                    .FirstOrDefaultAsync(u => u.Email == model.Email);

                if (utilisateur != null && utilisateur.EstActif)
                {
                    var hashedPassword = HashPassword(model.MotDePasse, utilisateur.SelMotDePasse);

                    if (hashedPassword == utilisateur.MotDePasseHache)
                    {
                        await SignInUser(utilisateur);

                        // Rediriger les admins vers le dashboard admin
                        if (utilisateur.Role == "Admin")
                        {
                            return Redirect("/Admin/Dashboard");
                        }

                        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                        {
                            return Redirect(returnUrl);
                        }

                        return RedirectToAction("Index", "Home");
                    }
                }

                ModelState.AddModelError("", "Email ou mot de passe incorrect");
            }

            return View(model);
        }

        // GET: Forgot password page (enter email)
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // POST: Forgot password - generate token and show link in TempData (no email configured)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var utilisateur = await _context.Utilisateurs.FirstOrDefaultAsync(u => u.Email == model.Email);
            if (utilisateur != null)
            {
                // generate secure token
                var tokenBytes = new byte[32];
                using (var rng = RandomNumberGenerator.Create())
                {
                    rng.GetBytes(tokenBytes);
                }
                var token = Convert.ToBase64String(tokenBytes).Replace("+", "-").Replace("/", "_");

                utilisateur.PasswordResetToken = token;
                utilisateur.PasswordResetTokenExpiry = DateTime.UtcNow.AddHours(1);
                await _context.SaveChangesAsync();

                // generate URL to reset password
                var resetUrl = Url.Action("ResetPassword", "Account", new { token = token }, Request.Scheme);
                
                // Send email
                try 
                {
                    var message = $"Pour réinitialiser votre mot de passe, cliquez sur ce lien : <a href='{resetUrl}'>Réinitialiser le mot de passe</a>";
                    await _emailService.SendEmailAsync(model.Email, "Réinitialisation de mot de passe", message);
                }
                catch (Exception ex)
                {
                    // Log error (in a real app)
                    // For now, inform user
                    ModelState.AddModelError("", "Erreur lors de l'envoi de l'email : " + ex.Message);
                    return View(model);
                }
            }

            // Always show the same message to avoid account enumeration
            TempData["InfoMessage"] = "Si cet email existe, vous recevrez un lien pour réinitialiser votre mot de passe.";

            return RedirectToAction("ForgotPassword");
        }

        // GET: show reset password form (token in query)
        public IActionResult ResetPassword(string token = null)
        {
            if (string.IsNullOrEmpty(token))
            {
                TempData["ErrorMessage"] = "Token manquant.";
                return RedirectToAction("Login");
            }

            ViewBag.Token = token;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPasswordPost()
        {
            var token = Request.Form["token"].FirstOrDefault();
            var nouveau = Request.Form["NouveauMotDePasse"].FirstOrDefault();
            var confirm = Request.Form["ConfirmNouveauMotDePasse"].FirstOrDefault();

            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(nouveau) || string.IsNullOrEmpty(confirm))
            {
                TempData["ErrorMessage"] = "Veuillez remplir tous les champs.";
                return RedirectToAction("ResetPassword", new { token });
            }

            if (nouveau != confirm)
            {
                TempData["ErrorMessage"] = "Les mots de passe ne correspondent pas.";
                return RedirectToAction("ResetPassword", new { token });
            }

            var utilisateur = await _context.Utilisateurs.FirstOrDefaultAsync(u => u.PasswordResetToken == token && u.PasswordResetTokenExpiry != null && u.PasswordResetTokenExpiry > DateTime.UtcNow);
            if (utilisateur == null)
            {
                TempData["ErrorMessage"] = "Token invalide ou expiré.";
                return RedirectToAction("ForgotPassword");
            }

            // update password
            var salt = GenerateSalt();
            utilisateur.SelMotDePasse = salt;
            utilisateur.MotDePasseHache = HashPassword(nouveau, salt);
            utilisateur.PasswordResetToken = null;
            utilisateur.PasswordResetTokenExpiry = null;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Mot de passe réinitialisé avec succès. Veuillez vous connecter.";
            return RedirectToAction("Login");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Profile()
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Login");
            }

            var userId = GetUserId();
            var utilisateur = await _context.Utilisateurs
                .Include(u => u.Adresses)
                .Include(u => u.Commandes)
                    .ThenInclude(c => c.Lignes)
                        .ThenInclude(l => l.Variante)
                            .ThenInclude(v => v.Produit)
                .FirstOrDefaultAsync(u => u.IdUtilisateur == userId);

            if (utilisateur == null)
            {
                return NotFound();
            }

            ViewBag.CartCount = await GetCartCount();
            return View(utilisateur);
        }

        public async Task<IActionResult> EditProfile()
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Login");
            }

            var userId = GetUserId();
            var utilisateur = await _context.Utilisateurs.FindAsync(userId);

            if (utilisateur == null)
            {
                return NotFound();
            }

            var model = new EditProfileViewModel
            {
                Nom = utilisateur.Nom,
                Prenom = utilisateur.Prenom,
                Email = utilisateur.Email,
                Telephone = utilisateur.Telephone
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(EditProfileViewModel model)
        {
            if (ModelState.IsValid)
            {
                var userId = GetUserId();
                var utilisateur = await _context.Utilisateurs.FindAsync(userId);

                if (utilisateur == null)
                {
                    return NotFound();
                }

                utilisateur.Nom = model.Nom;
                utilisateur.Prenom = model.Prenom;
                utilisateur.Telephone = model.Telephone;

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Profil mis à jour avec succès";
                return RedirectToAction("Profile");
            }

            return View(model);
        }

        private async Task SignInUser(Utilisateur utilisateur)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, utilisateur.IdUtilisateur.ToString()),
                new Claim(ClaimTypes.Email, utilisateur.Email),
                new Claim(ClaimTypes.Name, $"{utilisateur.Prenom} {utilisateur.Nom}"),
                new Claim(ClaimTypes.Role, utilisateur.Role)
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);
        }

        private string GenerateSalt()
        {
            byte[] saltBytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(saltBytes);
            }
            return Convert.ToBase64String(saltBytes);
        }

        private string HashPassword(string password, string salt)
        {
            using (var sha256 = SHA256.Create())
            {
                var saltedPassword = password + salt;
                byte[] saltedPasswordBytes = Encoding.UTF8.GetBytes(saltedPassword);
                byte[] hashBytes = sha256.ComputeHash(saltedPasswordBytes);
                return Convert.ToBase64String(hashBytes);
            }
        }

        private int GetUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim != null)
            {
                return int.Parse(userIdClaim.Value);
            }
            return 0;
        }

        private async Task<int> GetCartCount()
        {
            if (User.Identity.IsAuthenticated)
            {
                var userId = GetUserId();
                if (userId > 0)
                {
                    var panier = await _context.Paniers
                        .Include(p => p.Articles)
                        .FirstOrDefaultAsync(p => p.IdUtilisateur == userId);

                    return panier?.Articles.Sum(a => a.Quantite) ?? 0;
                }
            }
            return 0;
        }
    }
}
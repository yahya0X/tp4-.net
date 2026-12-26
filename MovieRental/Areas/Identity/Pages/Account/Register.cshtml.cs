using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ICustomerService _customerService;
        private readonly ILogger<RegisterModel> _logger;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ICustomerService customerService,
            ILogger<RegisterModel> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _customerService = customerService;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? ReturnUrl { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "L'e-mail est obligatoire.")]
            [EmailAddress(ErrorMessage = "Adresse e-mail invalide.")]
            [Display(Name = "E-mail")]
            public string Email { get; set; } = "";

            [Required(ErrorMessage = "La ville est obligatoire.")]
            [StringLength(100, ErrorMessage = "La ville ne peut pas dépasser 100 caractères.")]
            [Display(Name = "Ville")]
            public string City { get; set; } = "";

            [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
            [DataType(DataType.Password)]
            [Display(Name = "Mot de passe")]
            public string Password { get; set; } = "";

            [DataType(DataType.Password)]
            [Compare(nameof(Password), ErrorMessage = "Les mots de passe ne correspondent pas.")]
            [Display(Name = "Confirmation")]
            public string ConfirmPassword { get; set; } = "";
        }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
                return Page();

            var user = new ApplicationUser
            {
                UserName = Input.Email,
                Email = Input.Email,
                City = Input.City
            };

            var result = await _userManager.CreateAsync(user, Input.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);
                return Page();
            }

            await _userManager.AddToRoleAsync(user, AppRoles.Customer);

            try
            {
                await _customerService.EnsureCustomerAsync(user.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Client non créé pour {UserId}, il le sera à la première location.", user.Id);
            }

            await _signInManager.SignInAsync(user, isPersistent: false);
            return LocalRedirect(ReturnUrl ?? "~/");
        }
    }
}

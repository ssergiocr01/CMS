using CMS.Domain.Entities;
using CMS.Web.Models.Cuenta;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Web.Controllers
{
    public class CuentaController : Controller
    {
        private const string CredencialesInvalidas = "Usuario o contraseña incorrectos.";

        private readonly UserManager<Usuario> _userManager;
        private readonly SignInManager<Usuario> _signInManager;

        public CuentaController(UserManager<Usuario> userManager, SignInManager<Usuario> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(LoginViewModel modelo, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(modelo);

            var usuario = await _userManager.FindByNameAsync(modelo.Usuario)
                          ?? await _userManager.FindByEmailAsync(modelo.Usuario);

            if (usuario is null || !usuario.Activo)
            {
                ModelState.AddModelError(string.Empty, CredencialesInvalidas);
                return View(modelo);
            }

            var resultado = await _signInManager.PasswordSignInAsync(
                usuario, modelo.Contrasena, modelo.Recordarme, lockoutOnFailure: true);

            if (resultado.Succeeded)
            {
                if (Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);

                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError(string.Empty, resultado.IsLockedOut
                ? "La cuenta está bloqueada por demasiados intentos fallidos. Intente de nuevo en 15 minutos."
                : CredencialesInvalidas);

            return View(modelo);
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccesoDenegado() => View();
    }
}

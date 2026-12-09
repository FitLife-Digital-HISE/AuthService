using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace AuthService.Pages
{
    public class LoginModel : PageModel
    {
        private readonly IHttpClientFactory _clientFactory;

        public LoginModel(IHttpClientFactory clientFactory)
        {
            _clientFactory = clientFactory;
        }
        
        [BindProperty]
        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        [BindProperty]
        [Required]
        public string Password { get; set; } = "";
        
        
        
        public void OnGet()
        {var login = new
{
    Email = Email,
    Password = Password
};
        }
        
        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
                return Page();
            
            using HttpClient client = _clientFactory.CreateClient("FitLifeGateway");

            var login = new
            {
                Email = Email,
                Password = Password
            };

            try
            {

                var response = await client.PostAsJsonAsync("auth/api/Auth/login", login);
                if (!response.IsSuccessStatusCode)
                {
                    ModelState.AddModelError(string.Empty, "Login failed");
                    return Page();
                }

                var result = await response.Content.ReadFromJsonAsync<LoginResponse>();

                if (result == null || string.IsNullOrEmpty(result.Token))
                {
                    ModelState.AddModelError(string.Empty, "No token received");
                    return Page();
                }

                return Redirect("/");
            }
            catch (Exception)
            {
                ModelState.AddModelError(string.Empty,
                    "Unable to complete login.");

                return Page();
            }

        }
        
        private class LoginResponse
        {
            public string Token { get; set; } = "";
        }
    }
}

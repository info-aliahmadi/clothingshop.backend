namespace Hydra.Auth.Models
{
    public class GoogleLoginModel
    {
        /// <summary>
        /// Google ID token (JWT) from the OAuth sign-in flow.
        /// </summary>
        public string IdToken { get; set; } = string.Empty;


        /// <summary>
        /// When true, issues a long-lived access token (~6 months).
        /// </summary>
        public bool RememberMe { get; set; } = true;
    }
}

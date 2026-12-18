namespace Rozetka.Application.Common
{
    /// <summary>Wrong credentials, a rejected external token or a locked-out account (HTTP 401).</summary>
    public sealed class AuthenticationFailedException : Exception
    {
        public AuthenticationFailedException(string message) : base(message)
        {
        }
    }

    /// <summary>The account is blocked by an admin (HTTP 403).</summary>
    public sealed class AccountBlockedException : Exception
    {
        public AccountBlockedException() : base("Обліковий запис заблоковано. Зверніться до адміністратора.")
        {
        }
    }

    /// <summary>An external service (email, etc.) failed (HTTP 503).</summary>
    public sealed class ExternalServiceException : Exception
    {
        public ExternalServiceException(string message) : base(message)
        {
        }
    }
}

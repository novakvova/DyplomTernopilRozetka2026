namespace Rozetka.Domain.Exceptions
{
    public abstract class DomainException : Exception
    {
        protected DomainException(string message) : base(message)
        {
        }
    }

    public sealed class DomainValidationException : DomainException
    {
        public DomainValidationException(string message) : base(message)
        {
        }
    }

    public sealed class EntityNotFoundException : DomainException
    {
        public EntityNotFoundException(string entityName, object key)
            : base($"{entityName} with identifier '{key}' was not found.")
        {
        }
    }

    public sealed class DuplicateEntityException : DomainException
    {
        public DuplicateEntityException(string message) : base(message)
        {
        }
    }
}

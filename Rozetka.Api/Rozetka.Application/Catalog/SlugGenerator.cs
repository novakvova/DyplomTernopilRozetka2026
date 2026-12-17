using System.Text;

namespace Rozetka.Application.Catalog
{
    public static class SlugGenerator
    {
        /// <summary>
        /// Normalizes a raw string or name into a lowercase, hyphen-separated URL slug.
        /// </summary>
        public static string Generate(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            var trimmed = input.Trim().ToLowerInvariant();
            var builder = new StringBuilder(trimmed.Length);
            var previousWasHyphen = false;

            foreach (var ch in trimmed)
            {
                if (char.IsLetterOrDigit(ch))
                {
                    builder.Append(ch);
                    previousWasHyphen = false;
                }
                else if ((char.IsWhiteSpace(ch) || ch == '-' || ch == '_' || ch == '/') && !previousWasHyphen && builder.Length > 0)
                {
                    builder.Append('-');
                    previousWasHyphen = true;
                }
            }

            return builder.ToString().Trim('-');
        }
    }
}

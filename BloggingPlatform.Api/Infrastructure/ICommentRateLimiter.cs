
using System.Threading.Tasks;

namespace BloggingPlatform.Api.Infrastructure;

public interface ICommentRateLimiter
{
    /// <summary>
    /// Returnerer true hvis brugeren stadig må poste en kommentar.
    /// </summary>
    Task<bool> CanPostCommentAsync(string userId);
}

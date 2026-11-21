using System.Threading;
using System.Threading.Tasks;

namespace CMIBills.Shared.Fatourati
{
    /// <summary>
    /// Resolves Fatourati MAC secret keys per payment system triplet
    /// (AquereurID, TypeCanal, ModeID). Implementations cache encrypted blobs
    /// in-memory and decrypt on demand.
    /// </summary>
    public interface IFatouratiSecretKeyResolver
    {
        /// <summary>
        /// Returns the PLAIN secret key for the given triplet.
        /// Throws <see cref="FatouratiKeyNotFoundException"/> when the key
        /// does not exist or is inactive.
        /// </summary>
        Task<string> ResolveAsync(
            string aquereurID,
            string typeCanal,
            string modeID,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Invalidate the local cache entry for the given triplet.
        /// </summary>
        Task InvalidateAsync(
            string aquereurID,
            string typeCanal,
            string modeID);
    }
}

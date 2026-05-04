using System.Threading;
using System.Threading.Tasks;

namespace BibliotecaApp.Core.Interfaces
{
    /// <summary>
    /// Servicio de sincronización entre base de datos local y Supabase (nube).
    /// </summary>
    public interface ISyncService
    {
        Task<bool> VerificarConexionInternetAsync();
        Task SincronizarLocalANubeAsync(CancellationToken cancellationToken = default);
        Task SincronizarNubeALocalAsync(CancellationToken cancellationToken = default);
        Task SincronizarBidireccionalAsync(CancellationToken cancellationToken = default);
    }
}

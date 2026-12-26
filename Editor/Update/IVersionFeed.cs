using System.Threading;
using System.Threading.Tasks;

namespace DTech.InAppFlex.Editor.Update
{
    internal interface IVersionFeed
    {
        Task<UpdateTarget> FetchLatestAsync(CancellationToken cancellationToken);
    }
}

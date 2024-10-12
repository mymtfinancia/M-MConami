using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Database;

namespace taurus_data.Repositories.Core
{
    public interface IFileDataRepository : IRepository<FileData>
    {
        Task UploadFile(FileData file);
        Task<FileData> RetriveFileData(int id);
        Task<IEnumerable<FileData>> RetriveMultipleFileData(Guid belongsToId);
        Task<IEnumerable<FileData>> RetriveCedulasPorClientes(Guid belongsToId);
        Task DeleteFile(int id);
    }
}

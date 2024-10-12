using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using taurus_data.Models.Database;

namespace taurus_data.Repositories.Core
{
    public class FileDataRepository : Repository<FileData>, IFileDataRepository
    {
        private readonly ILogger _logger;
        public FileDataRepository(credit_managerContext _dbContext, IHttpContextAccessor _accessor, ILogger logger)
            : base(_dbContext, _accessor)
        {
            _logger = logger;
        }

        public Task<IEnumerable<FileData>> RetriveCedulasPorClientes(Guid belongsToId)
        {
            throw new NotImplementedException();
        }

        public async Task<FileData> RetriveFileData(int id)
        {
            FileData data = new();

            try
            {
                //data = await _dbContext.FileData.Where(a => a.FileDataId == id)
                //    .Include(a => a.FileDataExtension)
                //    .FirstOrDefaultAsync();
                data = await _dbContext.FileData.Where(a => a.FileDataId == id).FirstOrDefaultAsync();
                if (data != null)
                    data.FileDataExtension = await _dbContext.FileDataExtension.Where(a => a.FileDataId == id).ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en la obtencion de un file data");
                throw;
            }

            return data;
        }

        public async Task<IEnumerable<FileData>> RetriveMultipleFileData(Guid belongsToId)
        {
            return await _dbContext.FileData.Where(a => a.BelongsToGuidId == belongsToId).ToListAsync();
        }
        
        public async Task UploadFile(FileData file)
        {
            try
            {
                if (file != null)
                {
                    file.CreatedByUserId = _userId;
                    file.ModifiedByUserId = _userId;
                    file.CreatedOn = DateTime.Now;
                    file.ModifiedOn = DateTime.Now;
                    file.StatusId = 1;

                    await _dbContext.FileData.AddAsync(file);
                }                
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en la carga de archivos");
                throw;
            }
        }

        public async Task DeleteFile(int id)
        {
            try
            {
                FileData file = await _dbContext.FileData.Where(a => a.FileDataId == id).FirstOrDefaultAsync();

                if (file != null)
                {
                    FileDataExtension extension = await _dbContext.FileDataExtension
                        .Where(a => a.FileDataId == file.FileDataId)
                        .FirstOrDefaultAsync();

                    if (extension != null)
                    {
                        _dbContext.FileDataExtension.Remove(extension);
                        _dbContext.FileData.Remove(file);
                    }
                }

                await _dbContext.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en la eliminacion de archivos");
                throw;
            }
        }
    }
}

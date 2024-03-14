using Microsoft.AspNetCore.Mvc;
using taurus_cm.Utils;
using taurus_cm.Utils.Injections;
using taurus_data.Interfaces;
using taurus_data.Models.Database;

namespace taurus_cm.Areas.Core.Controllers
{
    [SecurityFilter]
    [Area("Core")]
    public class FileDataController : BaseController
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IImageSharpDependency _imageSharp;
        private readonly ILogger _logger;

        public FileDataController(IUnitOfWork unitOfWork, IImageSharpDependency imageSharp, ILogger<FileDataController> logger,
            IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _unitOfWork = unitOfWork;
            _imageSharp = imageSharp;
            _logger = logger;
        }


        public async Task<IActionResult> UploadFile(Guid belongsToId, string description, int sectionId, int processId)
        {
            try
            {
                foreach (var file in Request.Form.Files)
                {
                    if (file.Length > 0)
                    {
                        FileData fileData = new()
                        {
                            SystemProcessId = processId,
                            BelongsToGuidId = belongsToId,
                            BelongsToId = 0,
                            SectionId = sectionId,
                            Extension = Path.GetExtension(file.FileName)[1..],
                            MimeType = file.ContentType,
                            Description = description,
                            FileSize = (int)file.Length
                        };

                        var filename = Path.GetFileNameWithoutExtension(file.FileName);
                        fileData.FileName = filename.Length > 100 ? filename[0..99] : filename;

                        using Stream stream = file.OpenReadStream();
                        using MemoryStream imageStream = (MemoryStream)await _imageSharp.GetStreamAsync(stream);

                        fileData.FileDataExtension.Add(new FileDataExtension()
                        {
                            FileDataId = fileData.FileDataId,
                            FileDataContent = imageStream.ToArray()
                        });

                        await _unitOfWork.FileData.UploadFile(fileData);
                        await _unitOfWork.SaveChangesAsync();
                    }
                }
                
                return Json(new { Success = true });
            }
            catch
            {
                Response.StatusCode = StatusCodes.Status500InternalServerError;
                return Json(new { Success = false });
            }
        }
        public async Task<IActionResult> GetFile(int id)
        {
            try
            {
                var file = await _unitOfWork.FileData.RetriveFileData(id);

                if (file is null || file.FileDataExtension is null)
                    return NotFound();

                //Imagen por defecto
                byte[] fileBytes = (file.FileDataExtension.First()).FileDataContent;
                string fileName = (file.FileName + "." + file.Extension);
                string mimeType = file.MimeType;

                return File(fileBytes, mimeType, fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener imagen {id}", id);
                return StatusCode(StatusCodes.Status408RequestTimeout);
            }
        }
        public async Task<IActionResult> SimpleFileList(Guid belongsToId, Guid? secondBelongsToId = null)
        {
            List<FileData> fullFileList = new();

            fullFileList.AddRange(await _unitOfWork.FileData.RetriveMultipleFileData(belongsToId));

            if(secondBelongsToId.HasValue)
                fullFileList.AddRange(await _unitOfWork.FileData.RetriveMultipleFileData(secondBelongsToId.Value));

            return PartialView("~/Areas/Core/Views/_SimpleFileList.cshtml", fullFileList);
        }
        public async Task<IActionResult> EliminarFoto(int id)
        {
            try
            {
                await _unitOfWork.FileData.DeleteFile(id);
                _unitOfWork.Dispose();
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar una foto");
                return Json(new { success = false });
            }
        }
    }
}

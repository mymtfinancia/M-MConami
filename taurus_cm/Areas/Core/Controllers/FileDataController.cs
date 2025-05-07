using DocumentFormat.OpenXml.Vml;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using taurus_cm.Utils.Injections;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using static taurus_cm.Utils.Services.ImageSharpServiceExtensions;

namespace taurus_cm.Areas.Core.Controllers
{
    [Area("Core")]
    public class FileDataController : BaseController
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IImageSharpDependency _imageSharp;
        private readonly FileSystemBaseUrlProviderOptions _imageSharpSettings;
        private readonly ILogger _logger;

        public FileDataController(IUnitOfWork unitOfWork, IImageSharpDependency imageSharp, IOptions<FileSystemBaseUrlProviderOptions> imageSharpOptions, ILogger<FileDataController> logger,
            IHttpContextAccessor accessor, IConfiguration configuration) : base(accessor, configuration)
        {
            _unitOfWork = unitOfWork;
            _imageSharp = imageSharp;
            _imageSharpSettings = imageSharpOptions.Value;
            _logger = logger;
        }


        public async Task<IActionResult> UploadFile(Guid belongsToId, string description, int sectionId, int processId)
        {
            try
            {
                string outputDirectory = _imageSharpSettings.RootPath;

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
                            Extension = System.IO.Path.GetExtension(file.FileName)[1..],
                            MimeType = file.ContentType,
                            Description = description,
                            FileSize = (int)file.Length
                        };

                        var filename = System.IO.Path.GetFileNameWithoutExtension(file.FileName);
                        fileData.FileName = filename.Length > 100 ? filename[0..99] : filename;

                        await _unitOfWork.FileData.UploadFile(fileData);
                        await _unitOfWork.SaveChangesAsync();


                        //Guardar foto en el directorio
                        if (!Directory.Exists(outputDirectory))
                            Directory.CreateDirectory(outputDirectory);

                        using Stream stream = file.OpenReadStream();
                        using MemoryStream imageStream = (MemoryStream)await _imageSharp.GetStreamAsync(stream);
                        string filePath = System.IO.Path.Combine(outputDirectory, (fileData.FileDataId + ""));
                        filePath += $".{fileData.Extension}";

                        System.IO.File.WriteAllBytes(filePath, imageStream.ToArray());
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

        public async Task<IActionResult> SimpleFileList(Guid belongsToId, Guid? secondBelongsToId = null)
        {
            var fullFileList = new List<FileData>(await _unitOfWork.FileData.RetriveMultipleFileData(belongsToId));


            if (secondBelongsToId.HasValue)
                fullFileList.AddRange(await _unitOfWork.FileData.RetriveMultipleFileData(secondBelongsToId.Value));

            return PartialView("~/Areas/Core/Views/_SimpleFileList.cshtml", fullFileList);
        }
        public async Task<IActionResult> EliminarFoto(int id,string extencion)
        {
            try
            {
                extencion = "." + extencion;
                string fileName = id.ToString() + extencion;

                // Construir la ruta completa del archivo
                string filePath = System.IO.Path.Combine(_imageSharpSettings.RootPath, fileName);

                // Verificar si el archivo existe y eliminarlo
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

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

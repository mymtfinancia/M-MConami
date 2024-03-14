using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace taurus_cm.Utils.Injections
{
    public interface IImageSharpDependency
    {
        public Task<Stream> GetStreamAsync(Stream stream);

        public Task<string> SaveToDirectoryAsync(Stream stream, string path);
    }

    public class ImageSharpDependency : IImageSharpDependency
    {
        public async Task<Stream> GetStreamAsync(Stream stream)
        {
            //Abriendo imagen.
            Image image = await Image.LoadAsync(stream);
            stream.Position = 0;
            Task<IImageFormat> formatTask = Image.DetectFormatAsync(stream);

            using (image)
            {
                //Eliminando metadata.
                image.Metadata.ExifProfile = null;
                image.Metadata.XmpProfile = null;

                //Redimencionando imagen.
                if (image.Width > 2048)
                    image.Mutate(x => x.Resize(2048, 0));
                if (image.Height > 2048)
                    image.Mutate(x => x.Resize(0, 2048));

                //Estableciendo valor de compresión.
                IImageEncoder? encoder = null;
                
                switch ((await formatTask).FileExtensions.FirstOrDefault())
                {
                    case "png":
                        encoder = new PngEncoder
                        {
                            CompressionLevel = PngCompressionLevel.BestCompression,
                            SkipMetadata = true,
                        };
                        break;
                    case "jpg":
                        encoder = new JpegEncoder()
                        {
                            Quality = 60
                        };
                        break;
                }

                //Obteniendo bytes y devolviendolos.
                var memory = new MemoryStream();

                if (encoder is null)
                    await image.SaveAsPngAsync(memory);
                else
                    await image.SaveAsync(memory, encoder);

                memory.Position = 0;
                return memory;
            }
        }

        public async Task<string> SaveToDirectoryAsync(Stream stream, string path)
        {
            //Creando directorio si no existe.
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);

            //Abriendo imagen.
            IImageFormat format = await Image.DetectFormatAsync(stream);
            stream.Position = 0;
            Image<Rgba32> image = await Image.LoadAsync<Rgba32>(stream);

            using (image)
            {
                //Eliminando metadata.
                image.Metadata.ExifProfile = null;
                image.Metadata.XmpProfile = null;

                //Redimencionando imagen.
                if (image.Width > 2048)
                    image.Mutate(x => x.Resize(2048, 0));
                if (image.Height > 2048)
                    image.Mutate(x => x.Resize(0, 2048));

                //Estableciendo valor de compresión.
                IImageEncoder? encoder = null;

                switch (format.FileExtensions.FirstOrDefault())
                {
                    case "png":
                        encoder = new PngEncoder
                        {
                            CompressionLevel = PngCompressionLevel.Level9,
                            SkipMetadata = true,
                        };
                        break;
                    case "jpg":
                        encoder = new JpegEncoder()
                        {
                            Quality = 60
                        };
                        break;
                }

                //Obteniendo nombre del fichero.
                string filename = $"{Path.GetRandomFileName()}.{format.FileExtensions.FirstOrDefault()}";

                //Construtendo ruta completa.
                string fullpath = Path.Combine(path, filename);

                //Guardando imagen.
                if (encoder is null)
                    await image.SaveAsync(fullpath);
                else
                    await image.SaveAsync(fullpath, encoder);

                //Devolviendo nombre de la imagen.
                return filename;
            }
        }
    }
}

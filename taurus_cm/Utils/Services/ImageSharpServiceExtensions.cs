using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Web.Caching;
using SixLabors.ImageSharp.Web.Commands;
using SixLabors.ImageSharp.Web.DependencyInjection;
using SixLabors.ImageSharp.Web.Processors;
using SixLabors.ImageSharp.Web.Providers;

namespace taurus_cm.Utils.Services
{
    public static class ImageSharpServiceExtensions
    {
        public static IImageSharpBuilder ConfigureImageSharpDefaults(this IServiceCollection service, IConfiguration configuration)
        {
            return service.AddImageSharp(opt =>
            {
                opt.Configuration = new Configuration(
                    new WebpConfigurationModule(),
                    new PngConfigurationModule(),
                    new JpegConfigurationModule()
                );

                opt.OnParseCommandsAsync = context =>
                {
                    if (context.Commands.Count == 0)
                        return Task.CompletedTask;

                    var width = context.Parser.ParseValue<uint>(
                        context.Commands.GetValueOrDefault(ResizeWebProcessor.Width),
                        context.Culture);

                    var height = context.Parser.ParseValue<uint>(
                        context.Commands.GetValueOrDefault(ResizeWebProcessor.Height),
                        context.Culture);

                    if (width <= 4000 && height <= 4000) return Task.CompletedTask;

                    context.Commands.Remove(ResizeWebProcessor.Width);
                    context.Commands.Remove(ResizeWebProcessor.Height);

                    return Task.CompletedTask;
                };

                //All images are unique names, so we can cache them for a long time.
                opt.BrowserMaxAge = TimeSpan.FromDays(30);
            })
                .Configure<PhysicalFileSystemCacheOptions>(opt =>
                {
                    var path = configuration["AppSettings:ImageSharp:CachePath"] ??
                               throw new InvalidOperationException("Cache folder path not found.");
                    if (!Directory.Exists(path))
                        Directory.CreateDirectory(path);

                    opt.CacheFolder = Path.GetFileName(path);
                    opt.CacheRootPath = Path.GetDirectoryName(path);

                })
                .Configure<FileSystemBaseUrlProviderOptions>(opt =>
                {
                    opt.ProcessingBehavior = ProcessingBehavior.All;
                    opt.BaseUrl = configuration["AppSettings:ImageSharp:BaseUrl"] ??
                                  throw new InvalidOperationException("Base URL not found.");
                    opt.RootPath = configuration["AppSettings:ImageSharp:RootPath"] ??
                                   throw new InvalidOperationException("Root path not found.");
                })
                .ClearProviders()
                .ClearProcessors()
                .SetCache<PhysicalFileSystemCache>()
                .AddProvider<FileSystemBaseUrlProvider>()
                .AddProvider<WebRootImageProvider>()
                .AddProcessor<FormatWebProcessor>()
                .AddProcessor<ResizeWebProcessor>();
        }

        public class FileSystemBaseUrlProviderOptions
        {
            public ProcessingBehavior ProcessingBehavior { get; set; }
            public  string BaseUrl { get; set; }
            public string RootPath { get; set; }
        }
    }
}


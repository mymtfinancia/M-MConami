using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp.Web.Providers;
using SixLabors.ImageSharp.Web.Resolvers;
using static taurus_cm.Utils.Services.ImageSharpServiceExtensions;

internal class FileSystemBaseUrlProvider : IImageProvider
{
    private readonly IOptions<FileSystemBaseUrlProviderOptions> _options;
    private readonly IWebHostEnvironment _environment;
    private readonly FormatUtilities _formatUtilities;

    public ProcessingBehavior ProcessingBehavior { get; }
    public Func<HttpContext, bool> Match { get; set; }

    public FileSystemBaseUrlProvider(
        IOptions<FileSystemBaseUrlProviderOptions> options,
        IWebHostEnvironment environment,
        FormatUtilities formatUtilities)
    {
        _options = options;
        _environment = environment;
        _formatUtilities = formatUtilities;

        ProcessingBehavior = _options.Value.ProcessingBehavior;

        Match = (context) =>
            context.Request.Method == "GET" &&
            context.Request.Path.StartsWithSegments(_options.Value.BaseUrl);
    }

    public virtual bool IsValidRequest(HttpContext context)
        => _formatUtilities.TryGetExtensionFromUri(context.Request.GetDisplayUrl(), out _);

    public Task<IImageResolver?> GetAsync(HttpContext context)
    {
        var path = context.Request.Path.Value?[_options.Value.BaseUrl.Length..];
        if (path is null) return Task.FromResult<IImageResolver?>(null);

        var fileInfo = new PhysicalFileProvider(GetAbsolutePath(_options.Value.RootPath)).GetFileInfo(path);
        return fileInfo.Exists
            ? Task.FromResult<IImageResolver?>(new FileProviderImageResolver(fileInfo))
            : Task.FromResult<IImageResolver?>(null);
    }

    private string GetAbsolutePath(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            throw new InvalidOperationException(
                "The provider root path cannot be determined, make sure it's explicitly configured or the webroot is set.");
        }

        if (!Path.IsPathFullyQualified(path))
        {
            path = Path.GetFullPath(path, _environment.ContentRootPath);
        }

        return path.EndsWith('/') ? path : path + "/";
    }
}

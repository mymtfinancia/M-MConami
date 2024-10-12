using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using NuGet.Packaging.Signing;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Web;
using SixLabors.ImageSharp.Web.Caching;
using SixLabors.ImageSharp.Web.DependencyInjection;
using SixLabors.ImageSharp.Web.Middleware;
using SixLabors.ImageSharp.Web.Processors;
using SixLabors.ImageSharp.Web.Providers;
using SixLabors.ImageSharp.Web.Resolvers;
using System;
using System.Security.Policy;
using taurus_data.Interfaces;
using taurus_data.Models.Database;
using taurus_data.Repositories.Core;

namespace taurus_cm.Utils.Services
{
    public static class ImageSharpServiceExtensions
    {
        public static IImageSharpBuilder ConfigureDefaults(this IImageSharpBuilder service, IConfiguration configuration)
        {
            return service.Configure<PhysicalFileSystemCacheOptions>(options =>
                {
                    string key = "AppSettings:ImageSharp:Cache";
                    options.CacheFolder = configuration[$"{key}:Name"];
                    options.CacheRootPath = configuration[$"{key}:Path"];
                })
                .ClearProviders()
                .ClearProcessors()
                .SetCache<PhysicalFileSystemCache>()
                .AddProvider<UploadsProvider>()
                .AddProvider<WebRootImageProvider>()
                .AddProcessor<ResizeWebProcessor>();
        }

        internal class UploadsProvider : IImageProvider
        {
            private readonly FormatUtilities formatUtilities;
            private readonly string _connString;
            private const string BASE_URL = "/Core/FileData/GetFile";

            public ProcessingBehavior ProcessingBehavior { get; } = ProcessingBehavior.All;
            public Func<HttpContext, bool> Match { get; set; } = (context) =>
                context.Request.Path.StartsWithSegments(BASE_URL);

            public UploadsProvider(IConfiguration configuration, FormatUtilities formatUtilities)
            {
                _connString = configuration.GetConnectionString("DefaultConnection");
                this.formatUtilities = formatUtilities;
            }
            public bool IsValidRequest(HttpContext context)
            => formatUtilities.TryGetExtensionFromUri(context.Request.GetDisplayUrl(), out _);

            public async Task<IImageResolver> GetAsync(HttpContext context)
            {
                string imageName = context.Request.Path.Value.Remove(1, BASE_URL.Length);

                var file = GetImage(Convert.ToInt32(Path.GetFileNameWithoutExtension(imageName)), _connString);
                if (file is null || file.FileDataExtension is null)
                    return null;

                return new SqlServerImageResolver(file, _connString);
            }

            private static FileData? GetImage(int id, string connString)
            {
                using SqlConnection conn = new(connString);
                using SqlCommand command = conn.CreateCommand();

                command.CommandText = @"SELECT FileDataId, Extension, FileSize, ModifiedOn 
                                        FROM Core.FileData WITH(NOLOCK)
                                        WHERE FileDataId = @FileId;";
                command.Parameters.AddWithValue("@FileId", id);

                conn.Open();
                using SqlDataReader reader = command.ExecuteReader();
                if (reader.HasRows && reader.Read())
                {
                    return new FileData
                    {
                        FileDataId = id,
                        Extension = reader.GetString(1),
                        FileSize = reader.GetInt32(2),
                        ModifiedOn = reader.GetDateTime(3),
                    };
                }

                return null;
            }
        }
    }

    internal class SqlServerImageResolver : IImageResolver
    {
        private readonly FileData _file;
        private readonly string _connString;

        public SqlServerImageResolver(FileData file, string connString)
        {
            _file = file;
            _connString = connString;
        }

        public Task<ImageMetadata> GetMetaDataAsync()
        {
            return Task.FromResult(new ImageMetadata(_file.ModifiedOn.ToUniversalTime(), _file.FileSize));
        }

        public async Task<Stream> OpenReadAsync()
        {
            return (await GetImageBytes()) ?? Stream.Null;
        }

        private async Task<Stream?> GetImageBytes()
        {
            using SqlConnection conn = new(_connString);
            using SqlCommand command = conn.CreateCommand();

            command.CommandText = @"SELECT FileDataContent 
                                    FROM Core.FileDataExtension WITH(NOLOCK)
                                    WHERE FileDataId = @FileId";
            command.Parameters.AddWithValue("@FileId", _file.FileDataId);

            conn.Open();
            using SqlDataReader reader = await command.ExecuteReaderAsync();
            if (reader.HasRows && reader.Read())
                return reader.GetStream(0);

            return null;
        }
    }
}


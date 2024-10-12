using Serilog;

namespace taurus_cm.Utils.Services
{
    public class ExceptionLoggerMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IHostEnvironment _environment;

        public ExceptionLoggerMiddleware(RequestDelegate next, IHostEnvironment environment)
        {
            _next = next;
            _environment = environment;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next.Invoke(context);
            }
            catch(Exception ex) {
                Log.Error(ex, "Ha ocurrido un error inesperado: {Msg}", ex.Message);
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;

                if (_environment.IsDevelopment())
                    throw;
            }
        }
    }
}

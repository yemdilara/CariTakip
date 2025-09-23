
using System.Net;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CariTakip.WebApi.Middleware
{
    public class DbExceptionMappingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<DbExceptionMappingMiddleware> _logger;

        public DbExceptionMappingMiddleware(RequestDelegate next, ILogger<DbExceptionMappingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task Invoke(HttpContext ctx)
        {
            try
            {
                await _next(ctx);
            }
            catch (DbUpdateException ex)
            {
                var pg = ex.InnerException as PostgresException
                         ?? ex.GetBaseException() as PostgresException;

                if (pg != null)
                {
                    switch (pg.SqlState)
                    {
                        case PostgresErrorCodes.UniqueViolation:            
                            ctx.Response.StatusCode = (int)HttpStatusCode.Conflict;
                            await ctx.Response.WriteAsJsonAsync(new
                            {
                                title = "Benzersiz kayıt kısıtı ihlali",
                                detail = pg.Detail ?? pg.MessageText
                            });
                            return;

                        case PostgresErrorCodes.ForeignKeyViolation:        
                            ctx.Response.StatusCode = (int)HttpStatusCode.Conflict;
                            await ctx.Response.WriteAsJsonAsync(new
                            {
                                title = "İlişkisel bütünlük ihlali (FK)",
                                detail = pg.Detail ?? pg.MessageText
                            });
                            return;

                        case PostgresErrorCodes.NotNullViolation:            
                        case PostgresErrorCodes.InvalidTextRepresentation:   
                            ctx.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                            await ctx.Response.WriteAsJsonAsync(new
                            {
                                title = "Geçersiz veri",
                                detail = pg.Detail ?? pg.MessageText
                            });
                            return;
                    }
                }

                _logger.LogError(ex, "DbUpdateException yakalandı");
                ctx.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                await ctx.Response.WriteAsJsonAsync(new { title = "Veritabanı hatası" });
            }
        }
    }
}

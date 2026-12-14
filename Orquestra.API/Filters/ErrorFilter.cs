using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Orquestra.API.Filters.Base;
using Orquestra.Application.UseCases.Logs.Create;
using Orquestra.Domain.Entities;
using Orquestra.Domain.Enums;
using static Orquestra.Utils.Fixtures.Get;

namespace Orquestra.API.Filters;

public sealed class ErrorFilter(ILogger<ErrorFilter> logger, ICreateLog createLog) : ExceptionFilterAttribute
{
    private readonly ILogger _logger = logger;
    private readonly ICreateLog _createLog = createLog;

    public override async Task OnExceptionAsync(ExceptionContext context)
    {
        Exception ex = context.Exception;

        int statusCode = ex switch
        {
            ArgumentException => StatusCodes.Status400BadRequest,
            KeyNotFoundException => StatusCodes.Status404NotFound,
            UnauthorizedAccessException => StatusCodes.Status403Forbidden,
            InvalidOperationException => StatusCodes.Status400BadRequest,
            _ => StatusCodes.Status500InternalServerError
        };

        string endpoint = context.ActionDescriptor.AttributeRouteInfo?.Template ?? context.ActionDescriptor.DisplayName ?? string.Empty;
        string errorDetailed = $"Ocorreu um erro ao processar sua requisição. Data: {GetDateDetails()}. Endpoint: {endpoint}. {(!string.IsNullOrEmpty(ex.InnerException?.Message) ? $"Mais informações: {ex.InnerException.Message}" : $"Mais informações: {ex.Message}")}";
        string errorSimple = statusCode < StatusCodes.Status500InternalServerError ? ex.Message : "Ocorreu um erro interno ao processar sua solicitação.";

        ObjectResult result = new(new
        {
            Code = statusCode,
            Date = GetDateDetails(),
            Path = endpoint,
            Messages = new string[] { errorSimple },
            HasError = true
        })
        {
            StatusCode = statusCode
        };

        (Guid? userId, string _, UserRoleEnum[] _) = new BaseFilter().GetUserInfo(context);
        await CreateLog(context, errorSimple, errorDetailed, userId, statusCode);
        Logger(ex, errorDetailed, context.HttpContext.TraceIdentifier);

        context.Result = result;
        context.ExceptionHandled = true;
    }

    private async Task CreateLog(ExceptionContext context, string errorSimple, string errorDetailed, Guid? userId, int statusCode)
    {
        Log log = new()
        {
            LogType = LogTypeEnum.Exception,
            RequestType = context.HttpContext.Request.Method ?? string.Empty,
            Endpoint = context.ActionDescriptor.AttributeRouteInfo?.Template ?? context.ActionDescriptor.DisplayName ?? string.Empty,
            Parameters = string.Empty,
            Exception = errorSimple,
            Description = errorDetailed,
            Status = statusCode,
            UserId = userId is null || userId == Guid.Empty ? null : userId
        };

        await _createLog.Execute(log);
    }

    private void Logger(Exception ex, string error, string requestId)
    {
        _logger.LogError(ex, "{Error} RequestId: {RequestId}", error, requestId);
    }
}
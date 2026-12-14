namespace Orquestra.API.Middlewares;

/// <summary>
/// Middleware de validação de Origin para proteção contra CSRF.
/// Requests mutantes exigem uma origem permitida ou same-origin.
/// O webhook do Mercado Pago é isento aqui porque valida assinatura própria.
/// </summary>
public sealed class CsrfOriginMiddleware(RequestDelegate next, IConfiguration configuration)
{
    private readonly RequestDelegate _next = next;

    /// <summary>
    /// Lista de origins permitidas.
    ///
    /// Apenas requests vindas desses frontends
    /// poderão executar operações que alteram dados.
    /// </summary>
    private readonly string[] _allowedOrigins = GetAllowedOrigins(configuration);

    /// <summary>
    /// Métodos HTTP considerados mutáveis.
    ///
    /// Esses métodos podem:
    /// - criar
    /// - editar
    /// - remover
    /// dados.
    ///
    /// Por isso precisam de proteção CSRF.
    /// </summary>
    private static readonly HashSet<string> MutateMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        "POST",
        "PUT",
        "DELETE",
        "PATCH"
    };

    /// <summary>
    /// Middleware principal.
    ///
    /// Responsabilidades:
    /// - validar Origin
    /// - bloquear requests suspeitas
    /// - permitir apenas frontends confiáveis
    /// </summary>
    public async Task InvokeAsync(HttpContext context)
    {
        /// <summary>
        /// Apenas métodos mutáveis precisam
        /// de validação CSRF.
        ///
        /// GET normalmente não altera estado.
        /// </summary>
        if (MutateMethods.Contains(context.Request.Method))
        {
            if (context.Request.Path.Equals("/api/CompanyInvoice/MercadoPago/Webhook", StringComparison.OrdinalIgnoreCase))
            {
                await _next(context);
                return;
            }

            /// <summary>
            /// Header Origin enviado pelo browser.
            ///
            /// Exemplo:
            /// https://meusite.com
            /// </summary>
            string? origin = context.Request.Headers.Origin.ToString();

            /// <summary>
            /// Ausência de Origin também é bloqueada para evitar mutações sem prova de origem.
            /// </summary>
            string sameOrigin = $"{context.Request.Scheme}://{context.Request.Host}";
            bool isAllowedOrigin = !string.IsNullOrWhiteSpace(origin) && (_allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase) || string.Equals(origin, sameOrigin, StringComparison.OrdinalIgnoreCase));

            if (!isAllowedOrigin)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync("{\"Messages\":[\"Origem da requisição ausente ou não permitida.\"]}");

                return;
            }
        }

        /// <summary>
        /// Continua pipeline normalmente.
        /// </summary>
        await _next(context);
    }

    /// <summary>
    /// Carrega lista de origins permitidas
    /// a partir do appsettings/environment.
    /// </summary>
    private static string[] GetAllowedOrigins(IConfiguration configuration)
    {
        return
        [
            configuration["Urls:Development:Frontend"] ?? string.Empty,
            configuration["Urls:Production:Frontend"] ?? string.Empty,
            configuration["Urls:Production:Frontend_2"] ?? string.Empty
        ];
    }
}
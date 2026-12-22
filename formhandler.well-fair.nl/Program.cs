var builder = WebApplication.CreateBuilder(args);

// Secrets (connection string) live in a file one folder above the app folder:
// outside httpdocs, outside source control, and untouched by a publish.
// It overrides appsettings.json; environment variables still override it.
var secretsFile = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "appsettings.formhandler.secrets.json"));
builder.Configuration.AddJsonFile(secretsFile, optional: true, reloadOnChange: false);

// Add services to the container.

builder.Services.AddControllers();

// Per form: has the caller moved the token from the URL into the posted body? Stored next to the secrets file.
var tokenSwitchFile = Path.Combine(Path.GetDirectoryName(secretsFile)!, "formhandler.token-in-body.json");
builder.Services.AddSingleton(sp => new formhandler.well_fair.nl.FormTokenSwitch(
    tokenSwitchFile, sp.GetRequiredService<ILogger<formhandler.well_fair.nl.FormTokenSwitch>>()));
#if DEBUG
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
#endif

var app = builder.Build();

if (string.IsNullOrEmpty(app.Configuration.GetConnectionString("MainConnection")))
{
    app.Logger.LogError("No ConnectionStrings:MainConnection found. Expected it in {SecretsFile}", secretsFile);
}

// Configure the HTTP request pipeline.
#if DEBUG
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
#endif

// Only the addresses in "AllowedIPs" (plus localhost) may call the app; everyone else gets 403.
// An empty or missing list blocks everything except localhost.
var allowedIps = (app.Configuration.GetSection("AllowedIPs").Get<string[]>() ?? [])
    .Select(ip => System.Net.IPAddress.TryParse(ip.Trim(), out var a) ? a : null)
    .OfType<System.Net.IPAddress>()
    .Select(a => a.IsIPv4MappedToIPv6 ? a.MapToIPv4() : a)
    .ToHashSet();
app.Logger.LogInformation("Allowed IPs: {AllowedIPs} (+ localhost)", string.Join(", ", allowedIps));

app.Use(async (context, next) =>
{
    var remote = context.Connection.RemoteIpAddress;
    if (remote is not null && remote.IsIPv4MappedToIPv6) remote = remote.MapToIPv4();

    if (remote is null || !(System.Net.IPAddress.IsLoopback(remote) || allowedIps.Contains(remote)))
    {
        app.Logger.LogInformation("Blocked {RemoteIp} {Method} {Path}", remote, context.Request.Method, context.Request.Path);
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }
    await next();
});

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

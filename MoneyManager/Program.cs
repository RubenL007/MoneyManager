using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.UI;
using MoneyManager.Data.Interface;
using MoneyManager.Data.Interface.Investments;
using MoneyManager.Data.Interface.Subscriptions;
using MoneyManager.Data.Services;
using MoneyManager.Data.Services.Configuration;
using MoneyManager.Data.Services.Investments;
using MoneyManager.Data.Services.Subscriptions;
using MoneyManager.Shared;
using MoneyManager.Shared.Demo;
using MoneyManager.Shared.UserAuthentication;
using MongoDB.Driver;
using Radzen;
using IConfiguration = MoneyManager.Data.Interface.Configuration.IConfiguration;

var builder = WebApplication.CreateBuilder(args);

#region Connect Azure AD
// CreateBuilder loads configuration files and environment variables (standard names override JSON).

// Add Authentication services using the "AzureAd" section
var azureAd = builder.Configuration.GetSection("AzureAd");
if (!Uri.TryCreate(azureAd["Authority"], UriKind.Absolute, out var authority)
    || authority.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(authority.UserInfo)
    || string.IsNullOrWhiteSpace(authority.Host))
    throw new InvalidOperationException("Invalid or missing AzureAd:Authority.");
if (!Guid.TryParse(azureAd["ClientId"], out var clientId) || clientId == Guid.Empty)
    throw new InvalidOperationException("Invalid or missing AzureAd:ClientId.");

builder.Services.AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
                .AddMicrosoftIdentityWebApp(azureAd);

builder.Services.AddControllersWithViews().AddMicrosoftIdentityUI();
#endregion

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = options.DefaultPolicy;
});

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();
builder.Services.AddMicrosoftIdentityConsentHandler();
builder.Services.AddScoped<IMonthSheet, MonthSheetService>();
builder.Services.AddScoped<ICategory, CategoryService>();
builder.Services.AddScoped<ISeller, SellerService>();
builder.Services.AddScoped<IAccount, AccountService>();
builder.Services.AddScoped<IConfiguration, ConfigurationService>();
builder.Services.AddScoped<IBalance, BalanceService>();
builder.Services.AddScoped<IInvestment, InvestmentService>();
builder.Services.AddScoped<ISubscription, SubscriptionService>();
builder.Services.AddScoped<UserAuthenticationService>();
builder.Services.AddScoped<DemoSession>();
builder.Services.AddScoped<IUserAuthentication>(sp => sp.GetRequiredService<DemoSession>());
builder.Services.AddScoped<IMongoDatabase>(sp => sp.GetRequiredService<DemoSession>().Database);

builder.Services.AddScoped<TooltipService>();
builder.Services.AddRadzenComponents();
builder.Services.AddScoped<ServiceOperation>();

#region Connect with DB
// Load MongoDB settings from configuration
builder.Services.AddOptions<MongoDbSettings>()
    .BindConfiguration("MongoDB")
    .Validate(settings => settings.HasValidConnectionString(), "Invalid or missing MongoDB:ConnectionString.")
    .Validate(settings => settings.HasValidDatabaseName(), "Invalid or missing MongoDB:DatabaseName.")
    .ValidateOnStart();

builder.Services.AddSingleton<IMongoClient>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
    return new MongoClient(settings.ConnectionString);
});
#endregion

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.MapBlazorHub(options => options.CloseOnAuthenticationExpiration = true);
app.MapFallbackToPage("/_Host");

app.Run();

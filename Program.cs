using MedicalReimbursement.Cache;
using MedicalReimbursement.Data;
using MedicalReimbursement.Helpers;
using MedicalReimbursement.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Login configuration (appsettings.json -> "Auth")
builder.Services.Configure<AuthSettings>(builder.Configuration.GetSection(AuthSettings.SectionName));

builder.Services.AddDbContext<DataContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Koneksi")));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "MedicalReimbursement_AuthCookie";
        options.LoginPath = "/Access/Login";
        options.LogoutPath = "/Access/Logout";
        options.AccessDeniedPath = "/Access/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromDays(1);
});

// Add services to the container.
builder.Services.AddControllersWithViews()
    .AddRazorOptions(options =>
    {
        // Controller memakai [Area("MedicalReimbursement")], tetapi view berada di /Views/{Controller}
        options.AreaViewLocationFormats.Add("/Views/{1}/{0}.cshtml");
        options.AreaViewLocationFormats.Add("/Views/Shared/{0}.cshtml");
    })
    .AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = null);

builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddScoped<ICacheService, CacheService>();
builder.Services.AddScoped<CacheService>();

// Admin services
builder.Services.AddScoped<RoleService>();
builder.Services.AddScoped<ConfigService>();
builder.Services.AddScoped<MenuService>();
builder.Services.AddScoped<UserService>();

// HR - Medical Reimbursement services
builder.Services.AddScoped<CostCodeService>();
builder.Services.AddScoped<FamilyRelationService>();
builder.Services.AddScoped<MedicalProviderService>();
builder.Services.AddScoped<ReimbursementLimitService>();
builder.Services.AddScoped<ReimbursementRequestService>();
builder.Services.AddScoped<ReimbursementRecapService>();
builder.Services.AddScoped<ReportReimbursementService>();
builder.Services.AddScoped<DataRoleService>();
builder.Services.AddScoped<EmployeeService>();
builder.Services.AddScoped<EmployeeFamilyService>();
builder.Services.AddScoped<MedicalBudgetService>();
builder.Services.AddScoped<CoverageConfigService>();
builder.Services.AddScoped<GlassesBenefitConfigService>();
builder.Services.AddScoped<RoomEntitlementConfigService>();
builder.Services.AddScoped<GradeService>();
builder.Services.AddScoped<DiseaseCategoryService>();
builder.Services.AddScoped<DiagnoseService>();
builder.Services.AddScoped<ExpatriatService>();
builder.Services.AddScoped<GuaranteeLetterService>();

var app = builder.Build();

// Buat database/tabel otomatis & seed data master (DiseaseCategory, Diagnose, MedicalProvider, FamilyRelation, CostCode)
DataSeeder.Seed(app.Services, args);
if (args.Contains("--seed-only"))
{
    return;
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Access/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseSession();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapAreaControllerRoute(
    name: "medical_reimbursement",
    areaName: "MedicalReimbursement",
    pattern: "MedicalReimbursement/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Access}/{action=Login}/{id?}");


app.Run();

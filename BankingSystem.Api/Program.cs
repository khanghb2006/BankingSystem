using System.Text;

using BankingSystem.Api.Data;
using Microsoft.AspNetCore.Mvc;
using BankingSystem.Api.Common;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;

using BankingSystem.Api.Features.Auth;
using BankingSystem.Api.Features.Auth.Account;
using BankingSystem.Api.Features.Auth.Password;
using BankingSystem.Api.Features.Auth.Registration;

using BankingSystem.Api.Features.Users.Customers;

using BankingSystem.Api.Features.Users.Employees;

using BankingSystem.Api.Features.Branches;

using BankingSystem.Api.Features.Accounts;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(options =>
     {
         options.JsonSerializerOptions.Converters.Add(new DecimalAsStringConverter());
         options.JsonSerializerOptions.Converters.Add(new DateTimeNoOffsetConverter());
     })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var invalidFields = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .Select(entry => string.IsNullOrEmpty(entry.Key) ? "body" : entry.Key);

            var message = "Invalid input: " + string.Join(", ", invalidFields);
            var error = new ApiError(StatusCodes.Status400BadRequest, "validation");

            return new BadRequestObjectResult(ApiResponse<object>.Fail(message, error));
        };
    });

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Register the global handler so exceptions become the standard JSON evenlope
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<StoredProcedureExecutor>();


// Scoped : on instance per HTTP Request
builder.Services.AddScoped<BranchRepository>();
builder.Services.AddScoped<IBranchService, BranchService>();
builder.Services.AddScoped<AuthRepository>();
builder.Services.AddScoped<IRegistrationService, RegistrationService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IPasswordService, PasswordService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser , CurrentUser>();
builder.Services.AddScoped<CustomerRepository>();
builder.Services.AddScoped<EmployeeRepository>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();

builder.Services.AddScoped<BankingAccountRepository>();
builder.Services.AddScoped<IBankingAccountService , BankingAccountService>();


// Same secret AuthService signs with; failing at startup beats failing on the first request
var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Missing configuration `Jwt:Secret`");


builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Keep claim names exactly as AuthService writes them ("sub" , "username" , "role")
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),


            // Only the algorith we sign with; reject "alg: none" and algorithms swap
            ValidAlgorithms = new [] {SecurityAlgorithms.HmacSha256},


            // Issuer and validator are the same server so no clock drift to telerate
            ClockSkew = TimeSpan.Zero,

            NameClaimType = "username",
            RoleClaimType = "role"
        };


        options.Events = new JwtBearerEvents
        {
            // Missing or invalid token : answer with the standart envelope instead of an empty 401
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.Headers.WWWAuthenticate = "Bearer";

                var error = new ApiError(StatusCodes.Status401Unauthorized , "auth");

                await context.Response.WriteAsJsonAsync(
                    ApiResponse<object>.Fail("Authentication required" , error)
                );
            },

            // Signed in but the role is not allowed : envelope instead of an empty 403
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;

                var error = new ApiError (StatusCodes.Status403Forbidden , "auth");

                await context.Response.WriteAsJsonAsync (
                    ApiResponse<object>.Fail("You do not have permisssion to perform this action" , error)
                );  
            }
        };

    });

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    
    // UI for testing API endpoints
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "BankingSystem API v1"));
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();


public partial class Program {}

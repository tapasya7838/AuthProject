using AuthProject.Data;
using AuthProject.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AuthProject.Helpers;
using AuthProject.Dto;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin());
});

var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key not set");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "AuthProject";
var keyBytes = Encoding.UTF8.GetBytes(jwtKey);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
            ValidateLifetime = true
        };

        options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
        {
            OnChallenge = context =>
            {
                // Skip the default behavior
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                var payload = System.Text.Json.JsonSerializer.Serialize(new { error = "Unauthorized" });
                return context.Response.WriteAsync(payload);
            },
            OnForbidden = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                var payload = System.Text.Json.JsonSerializer.Serialize(new { error = "Forbidden" });
                return context.Response.WriteAsync(payload);
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    var conn = db.Database.GetDbConnection();
    try
    {
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA table_info('Products');";
        using var reader = cmd.ExecuteReader();
        var hasImage = false;
        while (reader.Read())
        {
            var name = reader.GetString(reader.GetOrdinal("name"));
            if (string.Equals(name, "ImageUrl", StringComparison.OrdinalIgnoreCase)) { hasImage = true; break; }
        }
        reader.Close();
        if (!hasImage)
        {
            using var alter = conn.CreateCommand();
            alter.CommandText = "ALTER TABLE Products ADD COLUMN ImageUrl TEXT;";
            alter.ExecuteNonQuery();
        }
    }
    finally
    {
        try { conn.Close(); } catch { }
    }

    var desiredProducts = new List<Product>
    {
        new Product { Name = "T-Shirt", Description = "Comfortable cotton t-shirt", Price = 19.99m, ImageUrl = ProductHelpers.ImageFor("T-Shirt") },
        new Product { Name = "Sneakers", Description = "Stylish running shoes", Price = 79.99m, ImageUrl = ProductHelpers.ImageFor("Sneakers") },
        new Product { Name = "Coffee Mug", Description = "Ceramic mug", Price = 9.50m, ImageUrl = ProductHelpers.ImageFor("Coffee Mug") },
        new Product { Name = "Wireless Headphones", Description = "Noise-cancelling over-ear headphones", Price = 129.99m, ImageUrl = ProductHelpers.ImageFor("Wireless Headphones") },
        new Product { Name = "Backpack", Description = "Water-resistant travel backpack with laptop sleeve", Price = 59.99m, ImageUrl = ProductHelpers.ImageFor("Backpack") },
        new Product { Name = "Smart Watch", Description = "Fitness tracking and notifications", Price = 199.00m, ImageUrl = ProductHelpers.ImageFor("Smart Watch") },
        new Product { Name = "Sunglasses", Description = "Polarized lenses with UV protection", Price = 49.99m, ImageUrl = ProductHelpers.ImageFor("Sunglasses") },
        new Product { Name = "Water Bottle", Description = "Insulated stainless steel bottle", Price = 24.50m, ImageUrl = ProductHelpers.ImageFor("Water Bottle") },
        new Product { Name = "Bluetooth Speaker", Description = "Portable speaker with deep bass", Price = 89.00m, ImageUrl = ProductHelpers.ImageFor("Bluetooth Speaker") },
        new Product { Name = "Notebook", Description = "Hardcover notebook with dot grid pages", Price = 14.25m, ImageUrl = ProductHelpers.ImageFor("Notebook") }
    };

    var existingNames = db.Products.Select(p => p.Name).ToHashSet();
    var toAdd = desiredProducts.Where(p => !existingNames.Contains(p.Name)).ToList();
    if (toAdd.Any())
    {
        db.Products.AddRange(toAdd);
        db.SaveChanges();
    }

    var productsMissingImages = db.Products.Where(p => string.IsNullOrEmpty(p.ImageUrl)).ToList();
    if (productsMissingImages.Any())
    {
        foreach (var p in productsMissingImages)
        {
            p.ImageUrl = ProductHelpers.ImageFor(p.Name);
        }
        db.SaveChanges();
    }

    if (!db.Users.Any())
    {
        var pass = BCrypt.Net.BCrypt.HashPassword("password123");
        db.Users.Add(new User { Name = "Demo User", Email = "demo@example.com", PasswordHash = pass });
        db.SaveChanges();
    }

    try
    {
        var count = db.Products.Count();
        Console.WriteLine($"[Startup] Products in DB: {count}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Startup] Failed to count products: {ex.Message}");
    }
}

app.MapPost("/api/auth/register", async (RegisterDto dto, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
        return Results.BadRequest(new { message = "Email and password required" });

    if (db.Users.Any(u => u.Email == dto.Email))
        return Results.Conflict(new { message = "Email already in use" });

    var user = new User
    {
        Email = dto.Email,
        Name = dto.Name ?? dto.Email,
        PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password)
    };

    db.Users.Add(user);
    await db.SaveChangesAsync();
    return Results.Created($"/api/users/{user.Id}", new { user.Id, user.Email, user.Name });
});

app.MapPost("/api/auth/login", async (LoginDto dto, AppDbContext db) =>
{
    var user = await db.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
    if (user == null) return Results.Unauthorized();

    if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash)) return Results.Unauthorized();

    var claims = new[] { new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()), new Claim("email", user.Email), new Claim("name", user.Name) };
    var signingKey = new SymmetricSecurityKey(keyBytes);
    var creds = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
    var token = new JwtSecurityToken(
        issuer: jwtIssuer,
        audience: null,
        claims: claims,
        expires: DateTime.UtcNow.AddDays(7),
        signingCredentials: creds);

    var tokenStr = new JwtSecurityTokenHandler().WriteToken(token);
    return Results.Ok(new { token = tokenStr, user = new { user.Id, user.Email, user.Name } });
});

app.MapGet("/api/products", async (AppDbContext db) =>
{
    var products = await db.Products
        .Select(p => new { p.Id, p.Name, p.Description, p.Price })
        .ToListAsync();
    return Results.Ok(products);
}).RequireAuthorization();

app.MapGet("/", () => Results.Redirect("/ClientApp/index.html"));

app.UseStaticFiles();

app.Run();

using ISRPO_Pr4.Classes;
using ISRPO_Pr4.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;

using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ZZZMarketplaceContext>();

var hasher = new PasswordHasher<Users>();

// Ключ подписи JWT
var key = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));

var validation = new TokenValidationParameters
{
    ValidateIssuer = true,
    ValidIssuer = "ZZZMarketplace",
    ValidateAudience = true,
    ValidAudience = "ZZZMarketplaceApi",
    ValidateIssuerSigningKey = true,
    IssuerSigningKey = key,
    ValidateLifetime = true,
    ClockSkew = TimeSpan.Zero,
    NameClaimType = "name",
    RoleClaimType = "role"
};

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = validation;
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireAuthenticatedUser().RequireRole("Admin"));
});

var app = builder.Build();

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(
        Path.Combine(builder.Environment.ContentRootPath, "images")),
    RequestPath = "/images"
});

//app.MapControllers();
app.UseAuthentication();
app.UseAuthorization();

// Вспомогательная функция получения ID текущего пользователя из токена
int GetUserId(ClaimsPrincipal user) => int.Parse(user.FindFirst("sub")!.Value);

// Вспомогательная функция генерации JWT
string CreateToken(Users user, string roleName)
{
    var claims = new[]
    {
        new Claim("sub", user.ID.ToString()),
        new Claim("name", user.Login),
        new Claim("role", roleName)
    };

    var token = new JwtSecurityToken(
        issuer: "ZZZMarketplace",
        audience: "ZZZMarketplaceApi",
        claims: claims,
        expires: DateTime.UtcNow.AddHours(2),
        signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

    return new JwtSecurityTokenHandler().WriteToken(token);
}

// ============================================================================
// АВТОРИЗАЦИЯ И РЕГИСТРАЦИЯ
// ============================================================================

app.MapPost("/api/auth/register", async (ZZZMarketplaceContext context, RegisterRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrWhiteSpace(request.Password))
        return Results.BadRequest(new { message = "Логин и пароль обязательны" });

    if (request.Password != request.ConfirmPassword)
        return Results.BadRequest(new { message = "Пароли не совпадают" });

    if (await context.Users.AnyAsync(u => u.Login == request.Login))
        return Results.BadRequest(new { message = "Пользователь с таким логином уже существует" });

    var userRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == "User");
    if (userRole == null)
        return Results.Problem("Роль User не найдена в базе данных");

    var newUser = new Users
    {
        Login = request.Login,
        RoleID = userRole.ID
    };
    newUser.PasswordHash = hasher.HashPassword(newUser, request.Password);

    context.Users.Add(newUser);
    await context.SaveChangesAsync();

    return Results.Ok(new
    {
        access_token = CreateToken(newUser, userRole.Name),
        token_type = "Bearer"
    });
}).AllowAnonymous();

app.MapPost("/api/auth/login", async (ZZZMarketplaceContext context, LoginRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrWhiteSpace(request.Password))
        return Results.BadRequest(new { message = "Введите логин и пароль" });

    var user = await context.Users
        .Include(u => u.Role)
        .FirstOrDefaultAsync(u => u.Login == request.Login);

    if (user == null)
        return Results.Unauthorized();

    var result = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
    if (result == PasswordVerificationResult.Failed)
        return Results.Unauthorized();

    return Results.Ok(new
    {
        access_token = CreateToken(user, user.Role.Name),
        token_type = "Bearer"
    });
}).AllowAnonymous();

app.MapGet("/api/me", (ClaimsPrincipal user) =>
{
    return Results.Ok(new
    {
        id = user.FindFirst("sub")?.Value,
        login = user.Identity?.Name,
        role = user.FindFirst("role")?.Value
    });
}).RequireAuthorization();

// ============================================================================
// КАТАЛОГ ТОВАРОВ (Гость, Пользователь, Админ)
// ============================================================================

// Получить список товаров с поиском, фильтрацией по категории и цене + расчет средней оценки
app.MapGet("/api/products", async (
    ZZZMarketplaceContext context,
    string? search,
    int? categoryId,
    decimal? minPrice,
    decimal? maxPrice) =>
{
    var query = context.Products
        .Include(p => p.Category)
        .Include(p => p.Reviews)
        .AsQueryable();

    if (!string.IsNullOrWhiteSpace(search))
        query = query.Where(p => p.Name.Contains(search));

    if (categoryId.HasValue)
        query = query.Where(p => p.CategoryID == categoryId.Value);

    if (minPrice.HasValue)
        query = query.Where(p => p.Price >= minPrice.Value);

    if (maxPrice.HasValue)
        query = query.Where(p => p.Price <= maxPrice.Value);

    var products = await query.Select(p => new ProductDto(
        p.ID,
        p.Name,
        p.Price,
        p.Description,
        p.CategoryID,
        p.Category.Name,
        p.ImagePath,
        p.StockCount,
        p.PackageQuantity,
        p.IsAvailable,
        p.Reviews.Any() ? Math.Round(p.Reviews.Average(r => r.Rating), 2) : 0.0,
        p.Reviews.Count
    )).ToListAsync();

    return Results.Ok(products);
}).AllowAnonymous();

// Получить подробную информацию о товаре
app.MapGet("/api/products/{id}", async (ZZZMarketplaceContext context, int id) =>
{
    var p = await context.Products
        .Include(x => x.Category)
        .Include(x => x.Reviews)
        .FirstOrDefaultAsync(x => x.ID == id);

    if (p == null)
        return Results.NotFound(new { message = "Товар не найден" });

    var dto = new ProductDto(
        p.ID,
        p.Name,
        p.Price,
        p.Description,
        p.CategoryID,
        p.Category.Name,
        p.ImagePath,
        p.StockCount,
        p.PackageQuantity,
        p.IsAvailable,
        p.Reviews.Any() ? Math.Round(p.Reviews.Average(r => r.Rating), 2) : 0.0,
        p.Reviews.Count
    );

    return Results.Ok(dto);
}).AllowAnonymous();

// Добавить товар (Админ)
app.MapPost("/api/products", async (ZZZMarketplaceContext context, CreateProductRequest req) =>
{
    if (!await context.Categories.AnyAsync(c => c.ID == req.CategoryId))
        return Results.BadRequest(new { message = "Указанная категория не существует" });

    var product = new Products
    {
        Name = req.Name,
        Price = req.Price,
        Description = req.Description,
        CategoryID = req.CategoryId,
        ImagePath = req.ImagePath,
        StockCount = req.StockCount,
        PackageQuantity = req.PackageQuantity,
        IsAvailable = req.IsAvailable
    };

    context.Products.Add(product);
    await context.SaveChangesAsync();

    return Results.Created($"/api/products/{product.ID}", new { product.ID });
}).RequireAuthorization("AdminOnly");

// Редактировать товар (Админ)
app.MapPut("/api/products/{id}", async (ZZZMarketplaceContext context, int id, UpdateProductRequest req) =>
{
    var product = await context.Products.FindAsync(id);
    if (product == null)
        return Results.NotFound(new { message = "Товар не найден" });

    if (!await context.Categories.AnyAsync(c => c.ID == req.CategoryId))
        return Results.BadRequest(new { message = "Указанная категория не существует" });

    product.Name = req.Name;
    product.Price = req.Price;
    product.Description = req.Description;
    product.CategoryID = req.CategoryId;
    product.ImagePath = req.ImagePath;
    product.StockCount = req.StockCount;
    product.PackageQuantity = req.PackageQuantity;
    product.IsAvailable = req.IsAvailable;

    await context.SaveChangesAsync();
    return Results.Ok(new { message = "Товар обновлён" });
}).RequireAuthorization("AdminOnly");

// ============================================================================
// КАТЕГОРИИ
// ============================================================================

app.MapGet("/api/categories", async (ZZZMarketplaceContext context) =>
{
    var categories = await context.Categories
        .Select(c => new { c.ID, c.Name })
        .ToListAsync();
    return Results.Ok(categories);
}).RequireAuthorization("AdminOnly");

app.MapPost("/api/categories", async (ZZZMarketplaceContext context, CategoryRequest req) =>
{
    if (string.IsNullOrWhiteSpace(req.Name))
        return Results.BadRequest(new { message = "Название категории не может быть пустым" });

    var category = new Categories { Name = req.Name };
    context.Categories.Add(category);
    await context.SaveChangesAsync();
    return Results.Created($"/api/categories/{category.ID}", new { category.ID, category.Name });
}).RequireAuthorization("AdminOnly");

app.MapPut("/api/categories/{id}", async (ZZZMarketplaceContext context, int id, CategoryRequest req) =>
{
    var category = await context.Categories.FindAsync(id);
    if (category == null)
        return Results.NotFound(new { message = "Категория не найдена" });

    if (string.IsNullOrWhiteSpace(req.Name))
        return Results.BadRequest(new { message = "Название категории не может быть пустым" });

    category.Name = req.Name;
    await context.SaveChangesAsync();
    return Results.Ok(new { category.ID, category.Name });
}).RequireAuthorization("AdminOnly");

// ============================================================================
// ПУНКТЫ ВЫДАЧИ ЗАКАЗОВ (ПВЗ)
// ============================================================================

app.MapGet("/api/pickup-points", async (ZZZMarketplaceContext context) =>
{
    var points = await context.PickupPoints
        .Select(p => new { p.ID, p.Name, p.Address })
        .ToListAsync();
    return Results.Ok(points);
}).RequireAuthorization();

app.MapPost("/api/pickup-points", async (ZZZMarketplaceContext context, PickupPointRequest req) =>
{
    if (string.IsNullOrWhiteSpace(req.Address))
        return Results.BadRequest(new { message = "Адрес ПВЗ обязателен" });

    var point = new PickupPoints { Address = req.Address, Name = req.Name };
    context.PickupPoints.Add(point);
    await context.SaveChangesAsync();
    return Results.Created($"/api/pickup-points/{point.ID}", new { point.ID, point.Name, point.Address });
}).RequireAuthorization("AdminOnly");

app.MapPut("/api/pickup-points/{id}", async (ZZZMarketplaceContext context, int id, PickupPointRequest req) =>
{
    var point = await context.PickupPoints.FindAsync(id);
    if (point == null)
        return Results.NotFound(new { message = "ПВЗ не найден" });

    point.Address = req.Address;
    point.Name = req.Name;
    await context.SaveChangesAsync();
    return Results.Ok(new { point.ID, point.Name, point.Address });
}).RequireAuthorization("AdminOnly");

app.MapDelete("/api/pickup-points/{id}", async (ZZZMarketplaceContext context, int id) =>
{
    var point = await context.PickupPoints.FindAsync(id);
    if (point == null)
        return Results.NotFound(new { message = "ПВЗ не найден" });

    context.PickupPoints.Remove(point);
    await context.SaveChangesAsync();
    return Results.Ok(new { message = "ПВЗ удалён" });
}).RequireAuthorization("AdminOnly");

// ============================================================================
// ОТЗЫВЫ И ОЦЕНКИ
// ============================================================================

// Читать отзывы к товару (доступно всем)
app.MapGet("/api/products/{productId}/reviews", async (ZZZMarketplaceContext context, int productId) =>
{
    var reviews = await context.Reviews
        .Include(r => r.User)
        .Where(r => r.ProductID == productId)
        .OrderByDescending(r => r.CreatedAt)
        .Select(r => new
        {
            r.ID,
            r.UserID,
            UserLogin = r.User.Login,
            r.Rating,
            r.Comment,
            r.CreatedAt
        })
        .ToListAsync();

    return Results.Ok(reviews);
}).AllowAnonymous();

// Оставить отзыв (только авторизованный пользователь)
app.MapPost("/api/products/{productId}/reviews", async (
    ZZZMarketplaceContext context,
    ClaimsPrincipal user,
    int productId,
    CreateReviewRequest req) =>
{
    if (req.Rating < 1 || req.Rating > 5)
        return Results.BadRequest(new { message = "Оценка должна быть от 1 до 5" });

    var product = await context.Products.FindAsync(productId);
    if (product == null)
        return Results.NotFound(new { message = "Товар не найден" });

    var review = new Reviews
    {
        ProductID = productId,
        UserID = GetUserId(user),
        Rating = req.Rating,
        Comment = req.Comment ?? string.Empty,
        CreatedAt = DateTime.Now
    };

    context.Reviews.Add(review);
    await context.SaveChangesAsync();
    return Results.Created($"/api/products/{productId}/reviews/{review.ID}", new { review.ID });
}).RequireAuthorization();

// Удалить некорректный отзыв (Админ)
app.MapDelete("/api/reviews/{id}", async (ZZZMarketplaceContext context, int id) =>
{
    var review = await context.Reviews.FindAsync(id);
    if (review == null)
        return Results.NotFound(new { message = "Отзыв не найден" });

    context.Reviews.Remove(review);
    await context.SaveChangesAsync();
    return Results.Ok(new { message = "Отзыв удалён" });
}).RequireAuthorization("AdminOnly");

// ============================================================================
// ИЗБРАННОЕ (Авторизованный пользователь)
// ============================================================================

app.MapGet("/api/favorites", async (ZZZMarketplaceContext context, ClaimsPrincipal user) =>
{
    int userId = GetUserId(user);
    var favorites = await context.Favorites
        .Include(f => f.Product)
        .Where(f => f.UserID == userId)
        .Select(f => new
        {
            f.ProductID,
            f.Product.Name,
            f.Product.Price,
            f.Product.ImagePath,
            f.Product.IsAvailable,
            f.Product.StockCount
        })
        .ToListAsync();

    return Results.Ok(favorites);
}).RequireAuthorization();

app.MapPost("/api/favorites/{productId}", async (ZZZMarketplaceContext context, ClaimsPrincipal user, int productId) =>
{
    int userId = GetUserId(user);
    if (!await context.Products.AnyAsync(p => p.ID == productId))
        return Results.NotFound(new { message = "Товар не найден" });

    if (await context.Favorites.AnyAsync(f => f.UserID == userId && f.ProductID == productId))
        return Results.BadRequest(new { message = "Товар уже в избранном" });

    context.Favorites.Add(new Favorites { UserID = userId, ProductID = productId });
    await context.SaveChangesAsync();
    return Results.Ok(new { message = "Добавлено в избранное" });
}).RequireAuthorization();

app.MapDelete("/api/favorites/{productId}", async (ZZZMarketplaceContext context, ClaimsPrincipal user, int productId) =>
{
    int userId = GetUserId(user);
    var fav = await context.Favorites.FirstOrDefaultAsync(f => f.UserID == userId && f.ProductID == productId);
    if (fav == null)
        return Results.NotFound(new { message = "Товар не найден в избранном" });

    context.Favorites.Remove(fav);
    await context.SaveChangesAsync();
    return Results.Ok(new { message = "Удалено из избранного" });
}).RequireAuthorization();

// Перенести товар из избранного в корзину
app.MapPost("/api/favorites/{productId}/move-to-cart", async (ZZZMarketplaceContext context, ClaimsPrincipal user, int productId) =>
{
    int userId = GetUserId(user);
    var fav = await context.Favorites.FirstOrDefaultAsync(f => f.UserID == userId && f.ProductID == productId);
    if (fav == null)
        return Results.NotFound(new { message = "Товар не найден в избранном" });

    var product = await context.Products.FindAsync(productId);
    if (product == null || !product.IsAvailable || product.StockCount < 1)
        return Results.BadRequest(new { message = "Товар недоступен для покупки" });

    var cartItem = await context.Cart.FirstOrDefaultAsync(c => c.UserID == userId && c.ProductID == productId);
    if (cartItem != null)
    {
        if (cartItem.Quantity + 1 > product.StockCount)
            return Results.BadRequest(new { message = "Недостаточно товара на складе" });
        cartItem.Quantity += 1;
    }
    else
    {
        context.Cart.Add(new Cart { UserID = userId, ProductID = productId, Quantity = 1 });
    }

    context.Favorites.Remove(fav);
    await context.SaveChangesAsync();
    return Results.Ok(new { message = "Товар перенесён в корзину" });
}).RequireAuthorization();

// ============================================================================
// КОРЗИНА (Авторизованный пользователь)
// ============================================================================

app.MapGet("/api/cart", async (ZZZMarketplaceContext context, ClaimsPrincipal user) =>
{
    int userId = GetUserId(user);
    var items = await context.Cart
        .Include(c => c.Product)
        .Where(c => c.UserID == userId)
        .Select(c => new
        {
            c.ProductID,
            c.Product.Name,
            c.Product.Price,
            c.Product.ImagePath,
            c.Quantity,
            ItemTotal = c.Product.Price * c.Quantity,
            c.Product.IsAvailable,
            c.Product.StockCount
        })
        .ToListAsync();

    decimal totalSum = items.Sum(i => i.ItemTotal);

    return Results.Ok(new { items, totalSum });
}).RequireAuthorization();

// Добавить в корзину
app.MapPost("/api/cart", async (ZZZMarketplaceContext context, ClaimsPrincipal user, CartItemRequest req) =>
{
    if (req.Quantity <= 0)
        return Results.BadRequest(new { message = "Количество должно быть больше 0" });

    var product = await context.Products.FindAsync(req.ProductId);
    if (product == null || !product.IsAvailable || product.StockCount <= 0)
        return Results.BadRequest(new { message = "Товар недоступен для покупки" });

    int userId = GetUserId(user);
    var cartItem = await context.Cart.FirstOrDefaultAsync(c => c.UserID == userId && c.ProductID == req.ProductId);

    int targetQty = (cartItem?.Quantity ?? 0) + req.Quantity;
    if (targetQty > product.StockCount)
        return Results.BadRequest(new { message = $"На складе доступно только {product.StockCount} шт." });

    if (cartItem == null)
        context.Cart.Add(new Cart { UserID = userId, ProductID = req.ProductId, Quantity = req.Quantity });
    else
        cartItem.Quantity = targetQty;

    await context.SaveChangesAsync();
    return Results.Ok(new { message = "Корзина обновлена" });
}).RequireAuthorization();

// Изменить корзину (колво товара)
app.MapPut("/api/cart/{productId}", async (ZZZMarketplaceContext context, ClaimsPrincipal user, int productId, int quantity) =>
{
    if (quantity <= 0)
        return Results.BadRequest(new { message = "Количество должно быть больше 0. Для удаления используйте DELETE" });

    int userId = GetUserId(user);
    var cartItem = await context.Cart.FirstOrDefaultAsync(c => c.UserID == userId && c.ProductID == productId);
    if (cartItem == null)
        return Results.NotFound(new { message = "Товар не найден в корзине" });

    var product = await context.Products.FindAsync(productId);
    if (product == null || !product.IsAvailable || quantity > product.StockCount)
        return Results.BadRequest(new { message = "Недостаточно товара на складе или товар недоступен" });

    cartItem.Quantity = quantity;
    await context.SaveChangesAsync();
    return Results.Ok(new { message = "Количество изменено" });
}).RequireAuthorization();

app.MapDelete("/api/cart/{productId}", async (ZZZMarketplaceContext context, ClaimsPrincipal user, int productId) =>
{
    int userId = GetUserId(user);
    var cartItem = await context.Cart.FirstOrDefaultAsync(c => c.UserID == userId && c.ProductID == productId);
    if (cartItem == null)
        return Results.NotFound(new { message = "Товар не найден в корзине" });

    context.Cart.Remove(cartItem);
    await context.SaveChangesAsync();
    return Results.Ok(new { message = "Товар удалён из корзины" });
}).RequireAuthorization();

// ============================================================================
// ЗАКАЗЫ (Оформление, История, Управление статусами)
// ============================================================================

// Вспомогательная проверка условий доставки по ТЗ (до 600 руб - только ПВЗ)
async Task<string?> ValidateDeliveryAsync(
    ZZZMarketplaceContext context,
    decimal totalSum,
    int deliveryTypeId,
    int? pickupPointId,
    string? deliveryAddress)
{
    var deliveryType = await context.DeliveryTypes.FindAsync(deliveryTypeId);
    if (deliveryType == null)
        return "Неверный тип доставки";

    // ID 1 = ПВЗ, ID 2 = Доставка по адресу (согласно скрипту БД)
    if (totalSum < 600m && deliveryType.Name != "ПВЗ")
        return "При сумме заказа меньше 600 рублей доступен только самовывоз из ПВЗ";

    if (deliveryType.Name == "ПВЗ")
    {
        if (!pickupPointId.HasValue || !await context.PickupPoints.AnyAsync(p => p.ID == pickupPointId.Value))
            return "Необходимо выбрать существующий ПВЗ";
    }
    else if (deliveryType.Name == "Доставка по адресу")
    {
        if (string.IsNullOrWhiteSpace(deliveryAddress))
            return "Необходимо указать адрес доставки";
    }

    return null;
}

// 1. Оформить заказ из всей корзины
app.MapPost("/api/orders/checkout-cart", async (
    ZZZMarketplaceContext context,
    ClaimsPrincipal user,
    CreateOrderFromCartRequest req) =>
{
    int userId = GetUserId(user);
    var cartItems = await context.Cart
        .Include(c => c.Product)
        .Where(c => c.UserID == userId)
        .ToListAsync();

    if (!cartItems.Any())
        return Results.BadRequest(new { message = "Корзина пуста" });

    // Проверка наличия и доступности всех товаров
    foreach (var item in cartItems)
    {
        if (!item.Product.IsAvailable || item.Product.StockCount < item.Quantity)
            return Results.BadRequest(new { message = $"Товар «{item.Product.Name}» недоступен или отсутствует в нужном количестве" });
    }

    decimal totalSum = cartItems.Sum(c => c.Product.Price * c.Quantity);

    var validationError = await ValidateDeliveryAsync(context, totalSum, req.DeliveryTypeId, req.PickupPointId, req.DeliveryAddress);
    if (validationError != null)
        return Results.BadRequest(new { message = validationError });

    var initialStatus = await context.OrderStatuses.FirstOrDefaultAsync(s => s.Name == "Оформлен");
    if (initialStatus == null)
        return Results.Problem("Начальный статус заказа не найден в БД");

    var order = new Orders
    {
        UserID = userId,
        OrderDate = DateTime.Now,
        StatusID = initialStatus.ID,
        DeliveryTypeID = req.DeliveryTypeId,
        PickupPointID = req.PickupPointId,
        DeliveryAddress = req.DeliveryAddress,
        TotalSum = totalSum
    };

    foreach (var item in cartItems)
    {
        // Фиксируем цену на момент покупки (PriceAtPurchase)
        order.OrderDetails.Add(new OrderDetails
        {
            ProductID = item.ProductID,
            Quantity = item.Quantity,
            PriceAtPurchase = item.Product.Price
        });

        // Списываем остаток со склада
        item.Product.StockCount -= item.Quantity;
        if (item.Product.StockCount == 0)
            item.Product.IsAvailable = false;
    }

    context.Orders.Add(order);
    context.Cart.RemoveRange(cartItems);
    await context.SaveChangesAsync();

    return Results.Created($"/api/orders/{order.ID}", new { order.ID, order.TotalSum });
}).RequireAuthorization();

// 2. Купить один товар сразу ("Купить сейчас")
app.MapPost("/api/orders/buy-now", async (
    ZZZMarketplaceContext context,
    ClaimsPrincipal user,
    BuyNowRequest req) =>
{
    if (req.Quantity <= 0)
        return Results.BadRequest(new { message = "Количество должно быть больше 0" });

    var product = await context.Products.FindAsync(req.ProductId);
    if (product == null || !product.IsAvailable || product.StockCount < req.Quantity)
        return Results.BadRequest(new { message = "Товар недоступен для покупки или недостаточно на складе" });

    decimal totalSum = product.Price * req.Quantity;

    var validationError = await ValidateDeliveryAsync(context, totalSum, req.DeliveryTypeId, req.PickupPointId, req.DeliveryAddress);
    if (validationError != null)
        return Results.BadRequest(new { message = validationError });

    var initialStatus = await context.OrderStatuses.FirstOrDefaultAsync(s => s.Name == "Оформлен");
    if (initialStatus == null)
        return Results.Problem("Начальный статус заказа не найден в БД");

    var order = new Orders
    {
        UserID = GetUserId(user),
        OrderDate = DateTime.Now,
        StatusID = initialStatus.ID,
        DeliveryTypeID = req.DeliveryTypeId,
        PickupPointID = req.PickupPointId,
        DeliveryAddress = req.DeliveryAddress,
        TotalSum = totalSum
    };

    order.OrderDetails.Add(new OrderDetails
    {
        ProductID = product.ID,
        Quantity = req.Quantity,
        PriceAtPurchase = product.Price
    });

    product.StockCount -= req.Quantity;
    if (product.StockCount == 0)
        product.IsAvailable = false;

    context.Orders.Add(order);
    await context.SaveChangesAsync();

    return Results.Created($"/api/orders/{order.ID}", new { order.ID, order.TotalSum });
}).RequireAuthorization();

// История заказов пользователя (с сортировкой sort = "newest" | "oldest")
app.MapGet("/api/orders/my", async (
    ZZZMarketplaceContext context,
    ClaimsPrincipal user,
    string? sort) =>
{
    int userId = GetUserId(user);
    var query = context.Orders
        .Include(o => o.Status)
        .Include(o => o.DeliveryType)
        .Include(o => o.PickupPoint)
        .Where(o => o.UserID == userId);

    query = sort?.ToLower() == "oldest"
        ? query.OrderBy(o => o.OrderDate)
        : query.OrderByDescending(o => o.OrderDate);

    var orders = await query.Select(o => new
    {
        o.ID,
        o.OrderDate,
        Status = o.Status.Name,
        DeliveryType = o.DeliveryType.Name,
        PickupPoint = o.PickupPoint != null ? o.PickupPoint.Name + " (" + o.PickupPoint.Address + ")" : null,
        o.DeliveryAddress,
        o.TotalSum
    }).ToListAsync();

    return Results.Ok(orders);
}).RequireAuthorization();

// Детали конкретного заказа (для владельца заказа или Админа)
app.MapGet("/api/orders/{id}", async (ZZZMarketplaceContext context, ClaimsPrincipal user, int id) =>
{
    int userId = GetUserId(user);
    bool isAdmin = user.IsInRole("Admin");

    var order = await context.Orders
        .Include(o => o.Status)
        .Include(o => o.DeliveryType)
        .Include(o => o.PickupPoint)
        .Include(o => o.OrderDetails)
            .ThenInclude(od => od.Product)
        .FirstOrDefaultAsync(o => o.ID == id);

    if (order == null)
        return Results.NotFound(new { message = "Заказ не найден" });

    if (!isAdmin && order.UserID != userId)
        return Results.Forbid();

    return Results.Ok(new
    {
        order.ID,
        order.OrderDate,
        Status = order.Status.Name,
        DeliveryType = order.DeliveryType.Name,
        PickupPoint = order.PickupPoint != null ? new { order.PickupPoint.ID, order.PickupPoint.Name, order.PickupPoint.Address } : null,
        order.DeliveryAddress,
        order.TotalSum,
        Items = order.OrderDetails.Select(od => new
        {
            od.ProductID,
            ProductName = od.Product.Name,
            od.Quantity,
            od.PriceAtPurchase,
            Subtotal = od.PriceAtPurchase * od.Quantity
        })
    });
}).RequireAuthorization();

// Все заказы (Админ)
app.MapGet("/api/admin/orders", async (ZZZMarketplaceContext context) =>
{
    var orders = await context.Orders
        .Include(o => o.User)
        .Include(o => o.Status)
        .Include(o => o.DeliveryType)
        .OrderByDescending(o => o.OrderDate)
        .Select(o => new
        {
            o.ID,
            UserLogin = o.User.Login,
            o.OrderDate,
            Status = o.Status.Name,
            DeliveryType = o.DeliveryType.Name,
            o.TotalSum
        })
        .ToListAsync();

    return Results.Ok(orders);
}).RequireAuthorization("AdminOnly");

// Справочник статусов заказов
app.MapGet("/api/order-statuses", async (ZZZMarketplaceContext context) =>
{
    return Results.Ok(await context.OrderStatuses.Select(s => new { s.ID, s.Name }).ToListAsync());
}).AllowAnonymous();

// Справочник статусов заказов
app.MapGet("/api/delivery-types", async (ZZZMarketplaceContext context) =>
{
    return Results.Ok(await context.DeliveryTypes.Select(s => new { s.ID, s.Name }).ToListAsync());
}).AllowAnonymous();

// Изменить статус заказа (Админ)
app.MapPut("/api/admin/orders/{id}/status", async (
    ZZZMarketplaceContext context,
    int id,
    UpdateOrderStatusRequest req) =>
{
    var order = await context.Orders.FindAsync(id);
    if (order == null)
        return Results.NotFound(new { message = "Заказ не найден" });

    if (!await context.OrderStatuses.AnyAsync(s => s.ID == req.StatusId))
        return Results.BadRequest(new { message = "Указанный статус не существует" });

    order.StatusID = req.StatusId;
    await context.SaveChangesAsync();
    return Results.Ok(new { message = "Статус заказа обновлён" });
}).RequireAuthorization("AdminOnly");



app.Run();
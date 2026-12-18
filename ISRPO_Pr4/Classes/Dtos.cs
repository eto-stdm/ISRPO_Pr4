namespace ISRPO_Pr4.Classes;

// Авторизация и регистрация
public record RegisterRequest(string Login, string Password, string ConfirmPassword);
public record LoginRequest(string Login, string Password);

// Товары
public record ProductDto(
    int Id,
    string Name,
    decimal Price,
    string Description,
    int CategoryId,
    string CategoryName,
    string ImagePath,
    int StockCount,
    int? PackageQuantity,
    bool IsAvailable,
    double AverageRating,
    int ReviewsCount
);

public record CreateProductRequest(
    string Name,
    decimal Price,
    string Description,
    int CategoryId,
    string ImagePath,
    int StockCount,
    int? PackageQuantity,
    bool IsAvailable
);

public record UpdateProductRequest(
    string Name,
    decimal Price,
    string Description,
    int CategoryId,
    string ImagePath,
    int StockCount,
    int? PackageQuantity,
    bool IsAvailable
);

// Категории и ПВЗ
public record CategoryRequest(string Name);
public record PickupPointRequest(string Address, string? Name);

// Корзина
public record CartItemRequest(int ProductId, int Quantity);

// Заказы
public record CreateOrderFromCartRequest(int DeliveryTypeId, int? PickupPointId, string? DeliveryAddress);
public record BuyNowRequest(int ProductId, int Quantity, int DeliveryTypeId, int? PickupPointId, string? DeliveryAddress);
public record UpdateOrderStatusRequest(int StatusId);

// Отзывы
public record CreateReviewRequest(int Rating, string Comment);

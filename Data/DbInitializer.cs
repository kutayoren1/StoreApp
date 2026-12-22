using Microsoft.EntityFrameworkCore;
using StoreApp.Models;
using StoreApp.Services;

namespace StoreApp.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasherService>();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

            try
            {
                await context.Database.MigrateAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Veritabanı migration uygulanırken hata oluştu.");
                throw;
            }

            // 1. Seed default categories
            if (!await context.Categories.AnyAsync())
            {
                var categories = new List<Category>
                {
                    new() { Name = "Sneaker & Günlük", Slug = "sneaker-gunluk", Description = "İkonik sokak stili ve günlük konfor odaklı sneaker modelleri.", Icon = "bi-lightning-charge", DisplayOrder = 1, IsActive = true },
                    new() { Name = "Futbol & Krampon", Slug = "futbol-krampon", Description = "Sahada maksimum hız ve top kontrolü için performans kramponları.", Icon = "bi-dribbble", DisplayOrder = 2, IsActive = true },
                    new() { Name = "Koşu & Antrenman", Slug = "kosu-antrenman", Description = "Hafif yastıklama ve yüksek enerji dönüşümü sunan performans ayakkabıları.", Icon = "bi-activity", DisplayOrder = 3, IsActive = true },
                    new() { Name = "Basketbol", Slug = "basketbol", Description = "Yüksek bilek desteği ve üstün zemin tutuşu sağlayan basketbol serileri.", Icon = "bi-trophy", DisplayOrder = 4, IsActive = true },
                    new() { Name = "Aksesuar & Bakım", Slug = "aksesuar-bakim", Description = "Sneaker koruyucu spreyler, temizlik kitleri ve spor çorapları.", Icon = "bi-bag-heart", DisplayOrder = 5, IsActive = true }
                };
                context.Categories.AddRange(categories);
                await context.SaveChangesAsync();
            }

            var allCategories = await context.Categories.ToListAsync();
            var sneakerCat = allCategories.FirstOrDefault(c => c.Slug == "sneaker-gunluk") ?? allCategories.First();
            var footballCat = allCategories.FirstOrDefault(c => c.Slug == "futbol-krampon") ?? sneakerCat;
            var runningCat = allCategories.FirstOrDefault(c => c.Slug == "kosu-antrenman") ?? sneakerCat;

            // 2. Hash any legacy plaintext user passwords & ensure Admin exists
            var existingUsers = await context.Users.ToListAsync();
            bool usersChanged = false;
            foreach (var u in existingUsers)
            {
                if (!u.PasswordHash.StartsWith("PBKDF2$SHA256$", StringComparison.Ordinal))
                {
                    u.PasswordHash = hasher.HashPassword(u.PasswordHash);
                    usersChanged = true;
                }
            }

            if (!existingUsers.Any(u => u.Role == "Admin"))
            {
                var existingAdmin = existingUsers.FirstOrDefault(u => u.Username.Equals("admin", StringComparison.OrdinalIgnoreCase));
                if (existingAdmin != null)
                {
                    existingAdmin.Role = "Admin";
                    existingAdmin.IsActive = true;
                    existingAdmin.FullName ??= "StoreApp Yöneticisi";
                    existingAdmin.Email ??= "admin@storeapp.com.tr";
                    usersChanged = true;
                }
                else
                {
                    context.Users.Add(new User
                    {
                        Username = "admin",
                        PasswordHash = hasher.HashPassword("Admin123!"),
                        FullName = "StoreApp Yöneticisi",
                        Email = "admin@storeapp.com.tr",
                        Role = "Admin",
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    });
                    usersChanged = true;
                }
            }

            if (!existingUsers.Any(u => u.Username.Equals("editor", StringComparison.OrdinalIgnoreCase)))
            {
                context.Users.Add(new User
                {
                    Username = "editor",
                    PasswordHash = hasher.HashPassword("Editor123!"),
                    FullName = "Katalog Editörü",
                    Email = "editor@storeapp.com.tr",
                    Role = "Editor",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                });
                usersChanged = true;
            }

            if (usersChanged)
            {
                await context.SaveChangesAsync();
            }

            // 3. Seed promo coupons
            if (!await context.Coupons.AnyAsync())
            {
                context.Coupons.AddRange(
                    new Coupon
                    {
                        Code = "WELCOME10",
                        Description = "İlk alışverişe özel tüm ürünlerde %10 indirim",
                        DiscountPercent = 10,
                        MinOrderAmount = 500,
                        IsActive = true,
                        ExpiresAt = DateTime.UtcNow.AddMonths(6)
                    },
                    new Coupon
                    {
                        Code = "SPORT20",
                        Description = "3.000 ₺ üzeri siparişlerde %20 sezon indirimi",
                        DiscountPercent = 20,
                        MinOrderAmount = 3000,
                        IsActive = true,
                        ExpiresAt = DateTime.UtcNow.AddMonths(3)
                    });
                await context.SaveChangesAsync();
            }

            // 4. Enrich existing products without overwriting user titles/prices/images, or seed starter catalog if empty
            var existingProducts = await context.Products.ToListAsync();
            if (existingProducts.Count == 0)
            {
                var starterProducts = new List<Product>
                {
                    new()
                    {
                        Name = "Nike Air Force 1 '07 Classic",
                        Brand = "Nike",
                        Sku = "NK-AF1-001",
                        Description = "Zamansız basketbol ikonu. Pürüzsüz deri üst yüzey, Air yastıklama birimi ve dayanıklı kauçuk taban ile gün boyu premium konfor sunar.",
                        Price = 4499.00m,
                        OriginalPrice = 5299.00m,
                        Stock = 18,
                        ImageUrl = "/ProductImages/nike_air_force_image.jpg",
                        CategoryId = sneakerCat.Id,
                        IsFeatured = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow.AddDays(-12)
                    },
                    new()
                    {
                        Name = "Nike Air Zoom Mercurial Vapor 15",
                        Brand = "Nike",
                        Sku = "NK-AZM-015",
                        Description = "Futbola özel Zoom Air birimi ve dokulu Vaporposite+ üst yüzey ile patlayıcı hız, keskin dönüşler ve hassas top teması sağlar.",
                        Price = 6299.00m,
                        OriginalPrice = 7199.00m,
                        Stock = 9,
                        ImageUrl = "/ProductImages/air_zoom_15_image.jpg",
                        CategoryId = footballCat.Id,
                        IsFeatured = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow.AddDays(-9)
                    },
                    new()
                    {
                        Name = "Air Force 1 Sand Drift Edition",
                        Brand = "Nike",
                        Sku = "NK-AF1-024",
                        Description = "Doğal kum tonları ve ikonik dairesel pivot taban deseniyle şehir stiline sıcak ve sofistike bir dokunuş katar.",
                        Price = 4799.00m,
                        OriginalPrice = 5499.00m,
                        Stock = 4,
                        ImageUrl = "/ProductImages/2a53f02e-4f36-4c13-a165-006187210e3d.jpg",
                        CategoryId = sneakerCat.Id,
                        IsFeatured = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow.AddDays(-6)
                    },
                    new()
                    {
                        Name = "Pulse Knit Stealth Runner",
                        Brand = "StoreLab",
                        Sku = "SL-PKR-088",
                        Description = "Çok katmanlı darbe emici taban geometrisi ve nefes alan örgü gövdesi ile uzun mesafe koşularda maksimum denge sağlar.",
                        Price = 3899.00m,
                        OriginalPrice = 4399.00m,
                        Stock = 14,
                        ImageUrl = "/ProductImages/6de34db0-003c-40ed-8e37-2b633f5e589b.jpg",
                        CategoryId = runningCat.Id,
                        IsFeatured = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow.AddDays(-4)
                    },
                    new()
                    {
                        Name = "Triple White Court Low",
                        Brand = "Nike",
                        Sku = "NK-TWC-042",
                        Description = "Minimalist bembeyaz silüeti ve güçlendirilmiş dikiş detaylarıyla her kombine zahmetsizce uyum sağlayan klasik kort sneaker'ı.",
                        Price = 4199.00m,
                        Stock = 22,
                        ImageUrl = "/ProductImages/6e2fdf84-c7df-49ca-b763-303b16b98013.jpg",
                        CategoryId = sneakerCat.Id,
                        IsFeatured = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow.AddDays(-2)
                    }
                };
                context.Products.AddRange(starterProducts);
                await context.SaveChangesAsync();
                existingProducts = starterProducts;
            }
            else
            {
                bool productsUpdated = false;
                foreach (var p in existingProducts)
                {
                    if (p.CategoryId == null)
                    {
                        var lower = (p.Name + " " + p.Description).ToLowerInvariant();
                        if (lower.Contains("zoom") || lower.Contains("krampon") || lower.Contains("mercurial") || lower.Contains("halı") || lower.Contains("futbol"))
                        {
                            p.CategoryId = footballCat.Id;
                        }
                        else if (lower.Contains("run") || lower.Contains("koşu") || lower.Contains("pegasus"))
                        {
                            p.CategoryId = runningCat.Id;
                        }
                        else
                        {
                            p.CategoryId = sneakerCat.Id;
                        }
                        productsUpdated = true;
                    }

                    if (string.IsNullOrWhiteSpace(p.Brand))
                    {
                        var nameLower = p.Name.ToLowerInvariant();
                        if (nameLower.Contains("nike") || nameLower.Contains("air")) p.Brand = "Nike";
                        else if (nameLower.Contains("adidas")) p.Brand = "Adidas";
                        else if (nameLower.Contains("puma")) p.Brand = "Puma";
                        else if (nameLower.Contains("new balance")) p.Brand = "New Balance";
                        else p.Brand = "StoreApp Select";
                        productsUpdated = true;
                    }

                    if (string.IsNullOrWhiteSpace(p.Sku))
                    {
                        p.Sku = $"STR-{p.Id:D4}";
                        productsUpdated = true;
                    }
                }

                if (productsUpdated)
                {
                    await context.SaveChangesAsync();
                }
            }

            // 5. Seed sample reviews if empty so product detail pages look rich immediately
            if (!await context.ProductReviews.AnyAsync() && existingProducts.Count > 0)
            {
                var first = existingProducts[0];
                var second = existingProducts.Count > 1 ? existingProducts[1] : first;
                context.ProductReviews.AddRange(
                    new ProductReview
                    {
                        ProductId = first.Id,
                        AuthorName = "Emre Yılmaz",
                        Rating = 5,
                        Comment = "Kutu paketlemesi ve teslimat hızı harikaydı. Ürün %100 orijinal ve tam kalıp, kesinlikle tavsiye ederim.",
                        CreatedAt = DateTime.UtcNow.AddDays(-5)
                    },
                    new ProductReview
                    {
                        ProductId = first.Id,
                        AuthorName = "Selin Kaya",
                        Rating = 5,
                        Comment = "Günlük kullanımda inanılmaz rahat. Aynı gün kargoya verildi, ertesi gün elimdeydi.",
                        CreatedAt = DateTime.UtcNow.AddDays(-2)
                    },
                    new ProductReview
                    {
                        ProductId = second.Id,
                        AuthorName = "Mert Demir",
                        Rating = 4,
                        Comment = "Hafifliği ve taban tutuşu beklediğimden iyi çıktı. Yarım numara büyük tercih edilebilir.",
                        CreatedAt = DateTime.UtcNow.AddDays(-3)
                    });
                await context.SaveChangesAsync();
            }

            // 6. Seed sample historical orders if Orders table is empty so CMS Dashboard analytics charts render with data
            if (!await context.Orders.AnyAsync() && existingProducts.Count > 0)
            {
                var p1 = existingProducts[0];
                var p2 = existingProducts.Count > 1 ? existingProducts[1] : p1;
                var p3 = existingProducts.Count > 2 ? existingProducts[2] : p1;

                var demoOrders = new List<Order>
                {
                    new()
                    {
                        OrderNumber = "STR-2026-1001",
                        CustomerName = "Ahmet Arslan",
                        CustomerEmail = "ahmet.arslan@example.com",
                        CustomerPhone = "0532 411 22 33",
                        ShippingAddress = "Bağdat Cad. No:142 D:6, Kadıköy",
                        City = "İstanbul",
                        PaymentMethod = "Kredi / Banka Kartı",
                        SubTotal = p1.Price,
                        ShippingCost = 0,
                        DiscountAmount = 0,
                        TotalAmount = p1.Price,
                        Status = OrderStatus.Delivered,
                        CreatedAt = DateTime.UtcNow.AddDays(-5),
                        Items = new List<OrderItem>
                        {
                            new() { ProductId = p1.Id, ProductName = p1.Name, ProductImageUrl = p1.ImageUrl, UnitPrice = p1.Price, Quantity = 1 }
                        }
                    },
                    new()
                    {
                        OrderNumber = "STR-2026-1002",
                        CustomerName = "Zeynep Aksoy",
                        CustomerEmail = "zeynep.aksoy@example.com",
                        CustomerPhone = "0544 820 19 04",
                        ShippingAddress = "Tunalı Hilmi Cad. No:78, Çankaya",
                        City = "Ankara",
                        PaymentMethod = "Kredi / Banka Kartı",
                        SubTotal = p1.Price + p2.Price,
                        DiscountAmount = Math.Round((p1.Price + p2.Price) * 0.10m, 2),
                        CouponCode = "WELCOME10",
                        ShippingCost = 0,
                        TotalAmount = Math.Round((p1.Price + p2.Price) * 0.90m, 2),
                        Status = OrderStatus.Shipped,
                        CreatedAt = DateTime.UtcNow.AddDays(-2),
                        Items = new List<OrderItem>
                        {
                            new() { ProductId = p1.Id, ProductName = p1.Name, ProductImageUrl = p1.ImageUrl, UnitPrice = p1.Price, Quantity = 1 },
                            new() { ProductId = p2.Id, ProductName = p2.Name, ProductImageUrl = p2.ImageUrl, UnitPrice = p2.Price, Quantity = 1 }
                        }
                    },
                    new()
                    {
                        OrderNumber = "STR-2026-1003",
                        CustomerName = "Burak Çelik",
                        CustomerEmail = "burak.celik@example.com",
                        CustomerPhone = "0555 310 64 12",
                        ShippingAddress = "Kıbrıs Şehitleri Cad. No:45, Konak",
                        City = "İzmir",
                        PaymentMethod = "Kapıda Ödeme",
                        SubTotal = p3.Price,
                        ShippingCost = 0,
                        DiscountAmount = 0,
                        TotalAmount = p3.Price,
                        Status = OrderStatus.Pending,
                        CreatedAt = DateTime.UtcNow.AddHours(-6),
                        Items = new List<OrderItem>
                        {
                            new() { ProductId = p3.Id, ProductName = p3.Name, ProductImageUrl = p3.ImageUrl, UnitPrice = p3.Price, Quantity = 1 }
                        }
                    }
                };

                context.Orders.AddRange(demoOrders);
                await context.SaveChangesAsync();
            }

            // 7. Seed one welcome contact message if empty
            if (!await context.ContactMessages.AnyAsync())
            {
                context.ContactMessages.Add(new ContactMessage
                {
                    Name = "Deniz Aydın",
                    Email = "deniz.aydin@example.com",
                    Phone = "0533 901 44 55",
                    Subject = "Numara ve Stok Bilgisi",
                    Message = "Merhaba, yeni sezon krampon modellerinde 43 numara stok yenilemesi ne zaman yapılacak?",
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow.AddHours(-4)
                });
                await context.SaveChangesAsync();
            }
        }
    }
}

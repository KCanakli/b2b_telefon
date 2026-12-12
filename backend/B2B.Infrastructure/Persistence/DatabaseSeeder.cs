using B2B.Application.Interfaces;
using B2B.Domain.Constants;
using B2B.Domain.Entities;
using B2B.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace B2B.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        IB2BDbContext db,
        IPasswordHashService passwordHasher,
        CancellationToken cancellationToken = default)
    {
        await SeedRolesAsync(db, cancellationToken);
        await SeedCategoriesAsync(db, cancellationToken);
        await SeedPhoneBrandsAsync(db, cancellationToken);
        await SeedCargoCompaniesAsync(db, cancellationToken);
        await SeedUsersAndDealersAsync(db, passwordHasher, cancellationToken);
        await SeedProductsAsync(db, cancellationToken);
        await SeedDemoOrdersAsync(db, cancellationToken);
    }

    private static async Task SeedRolesAsync(IB2BDbContext db, CancellationToken ct)
    {
        string[] roleNames = [RoleNames.Admin, RoleNames.Dealer];
        foreach (string name in roleNames)
        {
            if (!await db.Roles.AnyAsync(r => r.Name == name, ct))
            {
                db.Roles.Add(new Role { Name = name });
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedCategoriesAsync(IB2BDbContext db, CancellationToken ct)
    {
        var categories = new (string Name, string Slug)[]
        {
            ("Ekran & Dokunmatik", "ekran-dokunmatik"),
            ("Batarya & Güç", "batarya-guc"),
            ("Şarj & Bağlantı Parçaları", "sarj-baglanti-parcalari"),
            ("Kılıf, Koruyucu & Aksesuar", "kilif-koruyucu-aksesuar")
        };

        foreach (var (name, slug) in categories)
        {
            if (!await db.ProductCategories.AnyAsync(c => c.Slug == slug, ct))
            {
                db.ProductCategories.Add(new ProductCategory
                {
                    Name = name,
                    Slug = slug,
                    IsActive = true
                });
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedPhoneBrandsAsync(IB2BDbContext db, CancellationToken ct)
    {
        var brands = new (string Name, string Slug, int Order)[]
        {
            ("Apple", "apple", 1),
            ("Samsung", "samsung", 2),
            ("Xiaomi", "xiaomi", 3),
            ("Huawei", "huawei", 4),
            ("Oppo", "oppo", 5),
            ("Vivo", "vivo", 6),
            ("Realme", "realme", 7),
            ("Tecno", "tecno", 8)
        };

        foreach (var (name, slug, order) in brands)
        {
            if (!await db.PhoneBrands.AnyAsync(b => b.Slug == slug, ct))
            {
                db.PhoneBrands.Add(new PhoneBrand
                {
                    Name = name,
                    Slug = slug,
                    DisplayOrder = order,
                    IsActive = true
                });
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedCargoCompaniesAsync(IB2BDbContext db, CancellationToken ct)
    {
        var companies = new (string Name, string Code, string Url)[]
        {
            ("Yurtiçi Kargo", "YURTICI", "https://www.yurticikargo.com/tr/online-servisler/gonderi-sorgula?code={trackingNumber}"),
            ("Aras Kargo", "ARAS", "https://www.araskargo.com.tr/trmobile/cargo_tracking_detail.aspx?query=1&querydetail=2&seri=&irs_no=&kargo_takip_no={trackingNumber}"),
            ("MNG Kargo", "MNG", "https://www.mngkargo.com.tr/gonderitakip?gonderino={trackingNumber}"),
            ("Sürat Kargo", "SURAT", "https://www.suratkargo.com.tr/KargoTakip/?kargotakipno={trackingNumber}"),
            ("PTT Kargo", "PTT", "https://gonderitakip.ptt.gov.tr/Track/Verify?q={trackingNumber}")
        };

        foreach (var (name, code, url) in companies)
        {
            if (!await db.CargoCompanies.AnyAsync(c => c.ProviderCode == code, ct))
            {
                db.CargoCompanies.Add(new CargoCompany
                {
                    Name = name,
                    ProviderCode = code,
                    TrackingUrlTemplate = url,
                    IsActive = true
                });
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedUsersAndDealersAsync(
        IB2BDbContext db,
        IPasswordHashService hasher,
        CancellationToken ct)
    {
        var adminRole = await db.Roles.FirstAsync(r => r.Name == RoleNames.Admin, ct);
        var dealerRole = await db.Roles.FirstAsync(r => r.Name == RoleNames.Dealer, ct);

        if (!await db.Users.AnyAsync(u => u.Email == "admin@b2btelefon.com", ct))
        {
            db.Users.Add(new User
            {
                Id = Guid.NewGuid(),
                RoleId = adminRole.Id,
                Email = "admin@b2btelefon.com",
                PasswordHash = hasher.HashPassword("Admin123!"),
                FullName = "Sistem Yöneticisi",
                IsActive = true,
                PreferredTheme = ThemeNames.CorporateNavy,
                CreatedAt = DateTime.UtcNow
            });
        }

        var demoDealers = new (string Email, string FullName, string Company, string TaxNo, string TaxOffice, string City, string Phone, string Theme)[]
        {
            ("bayi1@b2btelefon.com", "Ahmet Yılmaz", "Yılmaz GSM Toptan Ltd.", "1234567890", "Kadıköy", "İstanbul", "0216 555 01 01", ThemeNames.WarmCommerce),
            ("bayi2@b2btelefon.com", "Mehmet Demir", "Demir İletişim & Teknik Servis", "9876543210", "Çankaya", "Ankara", "0312 555 02 02", ThemeNames.TechCyan)
        };

        foreach (var d in demoDealers)
        {
            if (!await db.Users.AnyAsync(u => u.Email == d.Email, ct))
            {
                var userId = Guid.NewGuid();
                var user = new User
                {
                    Id = userId,
                    RoleId = dealerRole.Id,
                    Email = d.Email,
                    PasswordHash = hasher.HashPassword("Bayi123!"),
                    FullName = d.FullName,
                    IsActive = true,
                    PreferredTheme = d.Theme,
                    CreatedAt = DateTime.UtcNow
                };
                db.Users.Add(user);
                db.Dealers.Add(new Dealer
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    CompanyName = d.Company,
                    TaxNumber = d.TaxNo,
                    TaxOffice = d.TaxOffice,
                    City = d.City,
                    Phone = d.Phone,
                    Address = $"{d.City} Merkez Şube",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedProductsAsync(IB2BDbContext db, CancellationToken ct)
    {
        if (await db.Products.AnyAsync(ct))
        {
            return;
        }

        var catMap = await db.ProductCategories.ToDictionaryAsync(c => c.Slug, c => c.Id, ct);
        var brandMap = await db.PhoneBrands.ToDictionaryAsync(b => b.Slug, b => b.Id, ct);

        (string Code, string Name, string CategorySlug, decimal Price, string Desc, string Specs, string[] BrandSlugs)[] items =
        [
            ("B2B-SARJ-001", "USB-C Hızlı Şarj Soket Modülü", "sarj-baglanti-parcalari", 145.00m, "Orijinal kalite lehimli USB-C şarj soketi modülü.", "Tip: USB-C, Hızlı Şarj: 45W PD, Mikrofon Entegre", ["samsung", "xiaomi"]),
            ("B2B-SARJ-002", "Evrensel USB-C Şarj Soketi (10'lu Paket)", "sarj-baglanti-parcalari", 320.00m, "Teknik servisler için 10 adet çoklu uyumlu USB-C soket.", "Tip: USB-C 24 Pin, Paket: 10 Adet, Bakır Kontak", ["samsung", "xiaomi", "huawei", "oppo", "vivo", "realme"]),
            ("B2B-SARJ-003", "Lightning Şarj Soketi Flex Kablo", "sarj-baglanti-parcalari", 285.00m, "Apple iPhone 13/14 serisi uyumlu alt şarj flexi.", "Bağlantı: Lightning, Renk: Siyah, Mikrofonlu", ["apple"]),
            ("B2B-SARJ-004", "USB-C 65W GaN Hızlı Şarj Adaptörü", "sarj-baglanti-parcalari", 490.00m, "Çift çıkışlı (USB-C + USB-A) PD/QC destekli adaptör.", "Güç: 65W GaN, Giriş: USB-C PD 3.0, Koruma: Akım/Isı", ["apple", "samsung", "xiaomi", "huawei", "oppo", "vivo", "realme", "tecno"]),
            ("B2B-SARJ-005", "Örgülü USB-C - USB-C 100W Data Kablosu", "sarj-baglanti-parcalari", 165.00m, "1.5 metre naylon örgülü E-Marker çipli şarj kablosu.", "Uzunluk: 1.5m, Akım: 5A 100W, Konnektör: USB-C", ["samsung", "xiaomi", "huawei", "oppo", "realme"]),
            ("B2B-SARJ-006", "USB-C 20W PD Duvar Şarj Seti + Kablo", "sarj-baglanti-parcalari", 340.00m, "Kompakt boyutlu 20W hızlı duvar şarjı ve USB-C kablo.", "Çıkış: 20W USB-C, Kutu İçeriği: Başlık + Kablo", ["apple", "samsung", "xiaomi", "tecno"]),

            ("B2B-EKR-001", "Super AMOLED Ekran Paneli S23/S24 Serisi", "ekran-dokunmatik", 3450.00m, "Çıtalı yüksek parlaklıklı 120Hz AMOLED ekran grubu.", "Panel: AMOLED 120Hz, Çözünürlük: FHD+, Çıtalı", ["samsung"]),
            ("B2B-EKR-002", "OLED Incell Ekran Modülü iP13/14 Pro", "ekran-dokunmatik", 2890.00m, "True Tone aktarılabilir düşük güç tüketimli OLED ekran.", "Panel: Hard OLED, 6.1 inç, Oleofobik Kaplama", ["apple"]),
            ("B2B-EKR-003", "IPS LCD Dokunmatik Ekran Redmi Note Serisi", "ekran-dokunmatik", 980.00m, "Fabrika testli, ölü pikselsiz tam ekran seti.", "Panel: IPS LCD, Parlaklık: 550 nit, Soket: Presli", ["xiaomi"]),
            ("B2B-EKR-004", "Yüksek Çözünürlüklü LCD Ekran P/Nova Serisi", "ekran-dokunmatik", 1120.00m, "Renk doğruluğu yüksek yedek ekran ve dokunmatik modül.", "Panel: LTPS LCD, 6.5 inç, Full Fit", ["huawei"]),
            ("B2B-EKR-005", "AMOLED Ekran Paneli A Serisi (A34/A54)", "ekran-dokunmatik", 1850.00m, "Parmak izi destekli servis tipi AMOLED ekran.", "Panel: AMOLED, Parmak İzi: Destekli, 120Hz", ["samsung"]),
            ("B2B-EKR-006", "Incell Full Ekran Reno / Realme / Vivo Ortak", "ekran-dokunmatik", 890.00m, "6.43 inç seri uyumlu testli dokunmatik ekran paneli.", "Panel: IPS Incell, Boyut: 6.43 inç, Siyah Çerçeve", ["oppo", "vivo", "realme"]),

            ("B2B-BAT-001", "5000mAh Li-Po Servis Bataryası (BM53)", "batarya-guc", 390.00m, "Sıfır döngülü yüksek kapasiteli CE sertifikalı batarya.", "Kapasite: 5000mAh, Voltaj: 3.87V, Çift IC Koruma", ["xiaomi"]),
            ("B2B-BAT-002", "4500mAh Orijinal Çipsetli Batarya + Yapışkan", "batarya-guc", 440.00m, "Sıvı sızdırmazlık bandı dahil yüksek ömürlü pil.", "Kapasite: 4500mAh, Hücre: Li-Ion, Garanti: 12 Ay", ["samsung"]),
            ("B2B-BAT-003", "Ti Çipli Yüksek Kapasiteli Batarya (3240mAh)", "batarya-guc", 520.00m, "Pil sağlığı destekli kararlı akım çıkışlı Apple pil.", "Kapasite: 3240mAh, Bant: Dahil, Devir: 0", ["apple"]),
            ("B2B-BAT-004", "4200mAh Hızlı Şarj Uyumlu Batarya (HB436486)", "batarya-guc", 365.00m, "SuperCharge destekli termal sensörlü batarya.", "Kapasite: 4200mAh, Sensör: NTC Termistör", ["huawei"]),
            ("B2B-BAT-005", "5000mAh BLP Serisi Batarya (Oppo/Realme/Vivo)", "batarya-guc", 350.00m, "Ortak soket mimarili yüksek döngülü yedek pil.", "Kapasite: 5000mAh, Hızlı Şarj: 33W VOOC Uyumlu", ["oppo", "realme", "vivo"]),
            ("B2B-BAT-006", "10.000mAh MagSafe & USB-C PD Powerbank", "batarya-guc", 780.00m, "Manyetik kablosuz + 22.5W kablolu taşınabilir güç kaynağı.", "Kapasite: 10000mAh, USB-C PD + Kablosuz 15W", ["apple", "samsung", "xiaomi", "huawei"]),

            ("B2B-AKS-001", "9H Tam Kaplayan Seramik Hayalet Ekran Koruyucu", "kilif-koruyucu-aksesuar", 55.00m, "Kırılmaz esnek nano seramik gizlilik filtreli cam.", "Sertlik: 9H, Özellik: Anti-Spy Hayalet, Kenar: 2.5D", ["apple", "samsung", "xiaomi"]),
            ("B2B-AKS-002", "MagSafe Uyumlu Darbe Emici Şeffaf Silikon Kılıf", "kilif-koruyucu-aksesuar", 130.00m, "Sararmaya dayanıklı akrilik arka yüzey ve TPU çerçeve.", "Malzeme: TPU+PC, Mıknatıs: 38 Adet N52, Kamera Korumalı", ["apple", "samsung"]),
            ("B2B-AKS-003", "Yüzüklü Zırhlı Standlı Tank Kılıf", "kilif-koruyucu-aksesuar", 115.00m, "Araç mıknatısına uyumlu 360 derece dönebilen yüzüklü kılıf.", "Malzeme: Çift Katman TPU, Özellik: Metal Plaka", ["xiaomi", "oppo", "vivo", "realme", "tecno"]),
            ("B2B-AKS-004", "Safir Kaplamalı Kamera Lens Koruyucu Seti", "kilif-koruyucu-aksesuar", 65.00m, "Flaş yansıması önleyici alüminyum halkalı lens koruma.", "Geçirgenlik: %99.5 HD, Malzeme: Temperli Cam", ["apple", "samsung", "xiaomi", "huawei"]),
            ("B2B-AKS-005", "USB-C Dijital Ses DAC Aux & Kulaklık Dönüştürücü", "kilif-koruyucu-aksesuar", 140.00m, "3.5mm jak olmayan cihazlar için Hi-Fi DAC çipli adaptör.", "Giriş: USB-C, Çıkış: 3.5mm Aux, Çip: DAC Dijital", ["samsung", "xiaomi", "huawei", "oppo", "vivo"]),
            ("B2B-AKS-006", "Termal Bant & Ekran Yapıştırma Seti B-7000", "kilif-koruyucu-aksesuar", 95.00m, "Servis montajları için 50ml B-7000 yapıştırıcı ve spatula.", "Hacim: 50ml, Şeffaf Esnek Tutkal, Uçlu Başlık", ["apple", "samsung", "xiaomi", "huawei", "oppo", "vivo", "realme", "tecno"])
        ];

        var now = DateTime.UtcNow;
        foreach (var item in items)
        {
            var productId = Guid.NewGuid();
            var product = new Product
            {
                Id = productId,
                CategoryId = catMap[item.CategorySlug],
                Code = item.Code,
                Name = item.Name,
                Description = item.Desc,
                Specifications = item.Specs,
                Price = item.Price,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            };
            db.Products.Add(product);

            foreach (string brandSlug in item.BrandSlugs)
            {
                if (brandMap.TryGetValue(brandSlug, out int brandId))
                {
                    db.ProductPhoneBrands.Add(new ProductPhoneBrand
                    {
                        ProductId = productId,
                        PhoneBrandId = brandId
                    });
                }
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedDemoOrdersAsync(IB2BDbContext db, CancellationToken ct)
    {
        if (await db.Orders.AnyAsync(ct))
        {
            return;
        }

        List<Dealer> dealers = await db.Dealers
            .Include(d => d.User)
            .OrderBy(d => d.User.Email)
            .ToListAsync(ct);

        if (dealers.Count == 0)
        {
            return;
        }

        Dictionary<string, Product> productMap = await db.Products
            .ToDictionaryAsync(p => p.Code, p => p, ct);

        if (productMap.Count < 4)
        {
            return;
        }

        List<CargoCompany> cargoCompanies = await db.CargoCompanies
            .OrderBy(c => c.Id)
            .ToListAsync(ct);

        User? admin = await db.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Role.Name == RoleNames.Admin, ct);

        DateTime baseUtc = DateTime.UtcNow;

        var specs = new (
            string OrderNumber,
            int DealerIdx,
            OrderStatus Status,
            int DaysAgo,
            string? Note,
            string? TrackingNo,
            (string Code, int Qty)[] Lines)[]
        {
            ("ORD-DEMO-1001", 0, OrderStatus.Completed, 9, "Acil servis stoğu tamamlandı.", "YK849201945", [("B2B-EKR-001", 2), ("B2B-BAT-002", 4)]),
            ("ORD-DEMO-1002", 1, OrderStatus.Completed, 7, "Haftalık düzenli sarf siparişi.", "AR552910384", [("B2B-SARJ-002", 3), ("B2B-AKS-001", 20)]),
            ("ORD-DEMO-1003", 0, OrderStatus.Shipped, 4, "Şube teslimatı kurye ile gönderilsin.", "YK912048112", [("B2B-EKR-002", 1), ("B2B-BAT-003", 5)]),
            ("ORD-DEMO-1004", 1, OrderStatus.Preparing, 3, "Paketleme öncesi test edilsin.", null, [("B2B-EKR-003", 3), ("B2B-SARJ-001", 10)]),
            ("ORD-DEMO-1005", 0, OrderStatus.Approved, 2, null, null, [("B2B-SARJ-004", 6), ("B2B-AKS-006", 12)]),
            ("ORD-DEMO-1006", 1, OrderStatus.PendingApproval, 1, "B2B vadeli ödeme onayı bekleniyor.", null, [("B2B-BAT-001", 8), ("B2B-EKR-006", 2)]),
            ("ORD-DEMO-1007", 0, OrderStatus.New, 0, "Yeni gelen hafta içi siparişi.", null, [("B2B-SARJ-006", 5), ("B2B-AKS-002", 10)]),
            ("ORD-DEMO-1008", 1, OrderStatus.Cancelled, 5, "Yanlış model seçimi nedeniyle bayi tarafından iptal.", null, [("B2B-EKR-004", 1)])
        };

        foreach (var spec in specs)
        {
            Dealer dealer = dealers[spec.DealerIdx % dealers.Count];
            DateTime createdAt = baseUtc.AddDays(-spec.DaysAgo).AddHours(-2);
            var orderId = Guid.NewGuid();

            var order = new Order
            {
                Id = orderId,
                OrderNumber = spec.OrderNumber,
                DealerId = dealer.Id,
                Status = spec.Status,
                DealerNote = spec.Note,
                CreatedAt = createdAt,
                UpdatedAt = createdAt.AddHours(1)
            };

            decimal total = 0m;
            foreach (var (code, qty) in spec.Lines)
            {
                if (!productMap.TryGetValue(code, out Product? product))
                {
                    continue;
                }

                decimal lineTotal = product.Price * qty;
                total += lineTotal;

                order.Items.Add(new OrderItem
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    ProductId = product.Id,
                    ProductCodeSnapshot = product.Code,
                    ProductNameSnapshot = product.Name,
                    UnitPriceSnapshot = product.Price,
                    Quantity = qty,
                    LineTotal = lineTotal
                });
            }

            order.TotalAmount = total;
            order.StatusHistory.Add(new OrderStatusHistory
            {
                Id = Guid.NewGuid(),
                OrderId = orderId,
                OldStatus = OrderStatus.New,
                NewStatus = spec.Status,
                ChangedByUserId = admin?.Id ?? dealer.UserId,
                Note = "Başlangıç demo siparişi",
                ChangedAt = createdAt.AddMinutes(15)
            });

            if (spec.TrackingNo is not null && cargoCompanies.Count > 0)
            {
                CargoCompany carrier = cargoCompanies[spec.DealerIdx % cargoCompanies.Count];
                order.Shipment = new Shipment
                {
                    Id = Guid.NewGuid(),
                    OrderId = orderId,
                    CargoCompanyId = carrier.Id,
                    TrackingNumber = spec.TrackingNo,
                    ShippedAt = createdAt.AddHours(4),
                    Description = "Merkez depodan çıkış yapıldı",
                    UpdatedAt = createdAt.AddHours(4)
                };
            }

            db.Orders.Add(order);
        }

        await db.SaveChangesAsync(ct);
    }
}

namespace IplMerchandise.Infrastructure.CosmosDb;

/// <summary>Seeds a small starter catalogue without changing existing master data.</summary>
public sealed class StarterCatalogSeeder
{
    private readonly IFranchiseRepository _franchiseRepository;
    private readonly IProductRepository _productRepository;
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IShippingRateRepository _shippingRateRepository;
    private readonly ILogger<StarterCatalogSeeder> _logger;

    /// <summary>Initializes the starter catalogue seeder.</summary>
    public StarterCatalogSeeder(
        IFranchiseRepository franchiseRepository,
        IProductRepository productRepository,
        IInventoryRepository inventoryRepository,
        IShippingRateRepository shippingRateRepository,
        ILogger<StarterCatalogSeeder> logger)
    {
        _franchiseRepository = franchiseRepository;
        _productRepository = productRepository;
        _inventoryRepository = inventoryRepository;
        _shippingRateRepository = shippingRateRepository;
        _logger = logger;
    }

    /// <summary>Adds missing starter franchises, products, stock, and state shipping rates, preserving existing records.</summary>
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var franchisesCreated = 0;
        var productsCreated = 0;
        var inventoryItemsCreated = 0;
        var shippingRatesCreated = 0;

        foreach (var seed in StarterFranchises)
        {
            var franchises = await _franchiseRepository.GetAllAsync(cancellationToken: cancellationToken);
            var franchise = franchises.FirstOrDefault(item =>
                item.Code.Equals(seed.Code, StringComparison.OrdinalIgnoreCase));

            if (franchise is null)
            {
                franchise = new Franchise(
                    seed.FranchiseId,
                    seed.Name,
                    seed.Code,
                    seed.Description,
                    seed.ImageUrl,
                    true);

                try
                {
                    await _franchiseRepository.AddAsync(franchise, cancellationToken);
                    franchisesCreated++;
                }
                catch (CosmosException exception)
                    when (exception.StatusCode == System.Net.HttpStatusCode.Conflict)
                {
                    franchises = await _franchiseRepository.GetAllAsync(cancellationToken: cancellationToken);
                    franchise = franchises.FirstOrDefault(item =>
                        item.Code.Equals(seed.Code, StringComparison.OrdinalIgnoreCase));
                    if (franchise is null)
                        throw;
                }
            }

            foreach (var productSeed in seed.Products)
            {
                var product = await _productRepository.GetByIdAsync(
                    franchise.Id,
                    productSeed.ProductId,
                    cancellationToken);

                if (product is null)
                {
                    product = new Product(
                        productSeed.ProductId,
                        franchise.Id,
                        productSeed.Name,
                        productSeed.Description,
                        productSeed.ProductType,
                        productSeed.Variants.Select(variant => new ProductVariant(
                            variant.VariantId,
                            variant.Sku,
                            variant.Size,
                            variant.EditionSize)),
                        productSeed.Price,
                        true,
                        productSeed.ImageUrl);

                    try
                    {
                        await _productRepository.AddAsync(product, cancellationToken);
                        productsCreated++;
                    }
                    catch (CosmosException exception)
                        when (exception.StatusCode == System.Net.HttpStatusCode.Conflict)
                    {
                        product = await _productRepository.GetByIdAsync(
                            franchise.Id,
                            productSeed.ProductId,
                            cancellationToken);
                        if (product is null)
                            throw;
                    }
                }

                foreach (var variant in product.Variants)
                {
                    var inventory = await _inventoryRepository.GetByProductAndVariantAsync(
                        franchise.Id,
                        product.Id,
                        variant.Id,
                        cancellationToken);

                    if (inventory is not null)
                        continue;

                    await _inventoryRepository.SaveAsync(
                        new InventoryItem(
                            CreateStableId($"inventory:{seed.Code}:{variant.Id}"),
                            franchise.Id,
                            product.Id,
                            variant.Id,
                            productSeed.InitialStock,
                            editionSize: variant.EditionSize),
                        cancellationToken);
                    inventoryItemsCreated++;
                }
            }
        }

        foreach (var (stateCode, stateName) in IndianStatesAndUnionTerritories)
        {
            if (await _shippingRateRepository.GetByStateCodeAsync(stateCode, cancellationToken) is not null)
                continue;

            var rate = new ShippingRate(stateCode, 99m, stateName);
            try
            {
                await _shippingRateRepository.AddAsync(rate, cancellationToken);
                shippingRatesCreated++;
            }
            catch (CosmosException exception)
                when (exception.StatusCode == System.Net.HttpStatusCode.Conflict)
            {
                if (await _shippingRateRepository.GetByStateCodeAsync(stateCode, cancellationToken) is null)
                    throw;
            }
        }

        var totalCreated = franchisesCreated + productsCreated + inventoryItemsCreated + shippingRatesCreated;
        if (totalCreated > 0)
        {
            _logger.LogInformation(
                "Starter catalog seeding completed. FranchisesCreated: {FranchisesCreated}; ProductsCreated: {ProductsCreated}; InventoryItemsCreated: {InventoryItemsCreated}; ShippingRatesCreated: {ShippingRatesCreated}",
                franchisesCreated,
                productsCreated,
                inventoryItemsCreated,
                shippingRatesCreated);
        }
    }

    private static string CreateStableId(string value)
    {
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value));
        return new Guid(hash.AsSpan(0, 16)).ToString("D");
    }

    private static IReadOnlyList<(string StateCode, string StateName)> IndianStatesAndUnionTerritories { get; } =
    [
        ("AP", "Andhra Pradesh"),
        ("AR", "Arunachal Pradesh"),
        ("AS", "Assam"),
        ("BR", "Bihar"),
        ("CG", "Chhattisgarh"),
        ("GA", "Goa"),
        ("GJ", "Gujarat"),
        ("HR", "Haryana"),
        ("HP", "Himachal Pradesh"),
        ("JH", "Jharkhand"),
        ("KA", "Karnataka"),
        ("KL", "Kerala"),
        ("MP", "Madhya Pradesh"),
        ("MH", "Maharashtra"),
        ("MN", "Manipur"),
        ("ML", "Meghalaya"),
        ("MZ", "Mizoram"),
        ("NL", "Nagaland"),
        ("OD", "Odisha"),
        ("PB", "Punjab"),
        ("RJ", "Rajasthan"),
        ("SK", "Sikkim"),
        ("TN", "Tamil Nadu"),
        ("TS", "Telangana"),
        ("TR", "Tripura"),
        ("UP", "Uttar Pradesh"),
        ("UK", "Uttarakhand"),
        ("WB", "West Bengal"),
        ("AN", "Andaman and Nicobar Islands"),
        ("CH", "Chandigarh"),
        ("DD", "Dadra and Nagar Haveli and Daman and Diu"),
        ("DL", "Delhi"),
        ("JK", "Jammu and Kashmir"),
        ("LA", "Ladakh"),
        ("LD", "Lakshadweep"),
        ("PY", "Puducherry")
    ];

    private static IReadOnlyList<StarterFranchise> StarterFranchises { get; } =
    [
        CreateStarterFranchise(
            "MI",
            "Mumbai Indians",
            "Blue and gold",
            "https://upload.wikimedia.org/wikipedia/en/thumb/c/cc/Mumbai_Indians_Logo.svg/250px-Mumbai_Indians_Logo.svg.png",
            "Mumbai Indians Heritage Limited Edition Collectible",
            "A numbered Mumbai Indians commemorative collectible in team colours."),
        CreateStarterFranchise(
            "CSK",
            "Chennai Super Kings",
            "Yellow",
            "https://upload.wikimedia.org/wikipedia/en/thumb/2/2b/Chennai_Super_Kings_Logo.svg/250px-Chennai_Super_Kings_Logo.svg.png",
            "Chennai Super Kings Vintage Limited Edition Collectible",
            "A numbered Chennai Super Kings commemorative collectible in team colours."),
        CreateStarterFranchise(
            "RCB",
            "Royal Challengers Bengaluru",
            "Red and black",
            "https://upload.wikimedia.org/wikipedia/en/thumb/8/81/Royal_Challengers_Bengaluru_Logo.svg/250px-Royal_Challengers_Bengaluru_Logo.svg.png",
            "Royal Challengers Bengaluru Limited Edition Collectible",
            "A numbered Royal Challengers Bengaluru commemorative collectible in team colours."),
        CreateStarterFranchise(
            "KKR",
            "Kolkata Knight Riders",
            "Purple and gold",
            "https://upload.wikimedia.org/wikipedia/en/thumb/4/4c/Kolkata_Knight_Riders_Logo.svg/250px-Kolkata_Knight_Riders_Logo.svg.png",
            "Kolkata Knight Riders Legacy Limited Edition Collectible",
            "A numbered Kolkata Knight Riders commemorative collectible in team colours.")
    ];

    private static StarterFranchise CreateStarterFranchise(
        string code,
        string name,
        string teamColours,
        string logoUrl,
        string specialEditionName,
        string specialEditionDescription)
    {
        var products = new List<StarterProduct>
        {
            new(
                CreateStableId($"product:{code}:home-jersey"),
                $"{name} Home Jersey",
                $"Supporter jersey in {teamColours} {name} colours.",
                "Jersey",
                2499m,
                logoUrl,
                30,
                [
                    CreateVariant(code, "home-jersey", "S", "S"),
                    CreateVariant(code, "home-jersey", "M", "M"),
                    CreateVariant(code, "home-jersey", "L", "L")
                ]),
            new(
                CreateStableId($"product:{code}:supporter-cap"),
                $"{name} Supporter Cap",
                $"Adjustable supporter cap with {name} team colours and crest.",
                "Cap",
                899m,
                "https://images.unsplash.com/photo-1588850561407-ed78c282e89b?w=640&auto=format&fit=crop&q=80",
                30,
                [CreateVariant(code, "supporter-cap", "OS", "One size")]),
            new(
                CreateStableId($"product:{code}:supporter-scarf"),
                $"{name} Supporter Scarf",
                $"Supporter scarf in {teamColours} with {name} colours.",
                "Other",
                699m,
                "https://images.unsplash.com/photo-1601924994987-69e26d50dc26?w=640&auto=format&fit=crop&q=80",
                30,
                [CreateVariant(code, "supporter-scarf", "OS", "One size")]),
            new(
                CreateStableId($"product:{code}:limited-edition-collectible"),
                specialEditionName,
                specialEditionDescription,
                "Other",
                1499m,
                logoUrl,
                30,
                [CreateVariant(code, "limited-edition-collectible", "LE", "Limited edition", 500)])
        };

        return new StarterFranchise(
            CreateStableId($"franchise:{code}"),
            code,
            name,
            $"{name} franchise merchandise.",
            logoUrl,
            products);
    }

    private static StarterVariant CreateVariant(
        string franchiseCode,
        string productKey,
        string variantKey,
        string size,
        int? editionSize = null) =>
        new(
            CreateStableId($"variant:{franchiseCode}:{productKey}:{variantKey}"),
            $"{franchiseCode}-{productKey}-{variantKey}".ToUpperInvariant(),
            size,
            editionSize);

    private sealed record StarterFranchise(
        string FranchiseId,
        string Code,
        string Name,
        string Description,
        string ImageUrl,
        IReadOnlyList<StarterProduct> Products);

    private sealed record StarterProduct(
        string ProductId,
        string Name,
        string Description,
        string ProductType,
        decimal Price,
        string ImageUrl,
        int InitialStock,
        IReadOnlyList<StarterVariant> Variants);

    private sealed record StarterVariant(string VariantId, string Sku, string Size, int? EditionSize = null);
}

using BusinessLogicLayer.DTO;
using BusinessLogicLayer.ServiceContracts;
using BusinessLogicLayer.Validators;
using DataAccessLayer.Entities;
using FluentValidation;

namespace eCommerceSolution.ProductApi.APIEndpoints
{
    public static class ProductAPIEndpoints
    {
        public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
        {
            app.MapGet("api/products", async (IProductService productService) =>
            {
                var products = await productService.GetProducts();
                return Results.Ok(products);
            });

            app.MapGet("api/products/search/product-id/{productId:guid}", async 
                (IProductService productService,Guid productId) =>
            {
                var product = await productService.GetProductById(productId);
                if (product == null) 
                {
                    return Results.NotFound();
                }
                return Results.Ok(product);
            });

            app.MapGet("api/products/search/{SearchString}", async
               (IProductService productService, string SearchString) =>
            {
                var productsByName = await productService
                .GetProductsByCondition(temp => temp.ProductName != null
                                        && temp.ProductName.Contains(SearchString,
                                        StringComparison.OrdinalIgnoreCase));

                var productsByCategory = await productService
                .GetProductsByCondition(temp => temp.Category != null
                                        && temp.Category.Contains(SearchString,
                                        StringComparison.OrdinalIgnoreCase));
                
                var products = (productsByName ?? Enumerable.Empty<ProductResponse>())
                                .Concat(second: productsByCategory ?? Enumerable.Empty<ProductResponse>())
                                .ToList();
                return Results.Ok(products);
            });

            app.MapPost("api/products", async
               (IProductService productService,
               IValidator<ProductAddRequest> addValidator,
               ProductAddRequest productAddRequest) =>
            {
                var result = await addValidator.ValidateAsync(productAddRequest);
                if (!result.IsValid) 
                {
                    Dictionary<string, string[]> errors = result.Errors
                        .GroupBy(e => e.PropertyName)
                        .ToDictionary(e => e.Key, e => e.Select(err => err.ErrorMessage).ToArray());
                    return Results.ValidationProblem(errors);
                }
                var product = await productService.AddProduct(productAddRequest);
                return Results.Created();
            });

            app.MapPut("api/products", async
               (IProductService productService,
               IValidator<ProductUpdateRequest> addValidator,
               ProductUpdateRequest productUpdateRequest) =>
            {
                var result = await addValidator.ValidateAsync(productUpdateRequest);
                if (!result.IsValid)
                {
                    Dictionary<string, string[]> errors = result.Errors
                        .GroupBy(e => e.PropertyName)
                        .ToDictionary(e => e.Key, e => e.Select(err => err.ErrorMessage).ToArray());
                    return Results.ValidationProblem(errors);
                }
                var product = await productService.UpdateProduct(productUpdateRequest);
                return Results.Ok(product);
            });

            app.MapDelete("api/products/{ProductId:guid}", async
               (IProductService productService,Guid ProductId) =>
            {
              
                var isDeleted = await productService.DeleteProduct(ProductId);
                if (!isDeleted)
                {
                    return Results.Problem("Error in deleting product");
                }
                return Results.Ok(isDeleted);
            });
            return app;
        }
    }
}

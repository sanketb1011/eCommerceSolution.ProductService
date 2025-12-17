using AutoMapper;
using BusinessLogicLayer.DTO;
using BusinessLogicLayer.RabbitMQ;
using BusinessLogicLayer.ServiceContracts;
using DataAccessLayer.Entities;
using DataAccessLayer.RepositoryContracts;
using FluentValidation;
using System.Linq.Expressions;

namespace BusinessLogicLayer.Services
{
    public class ProductService : IProductService
    {
        private readonly IValidator<ProductAddRequest> _addValidator;
        private readonly IValidator<ProductUpdateRequest> _updateValidator;
        private readonly IMapper _mapper;
        private readonly IProductRepository _productRepository;
        private readonly IRabbitMQPublisher _rabbitMQPublisher;
        public ProductService(IValidator<ProductAddRequest> addValidator,
                               IValidator<ProductUpdateRequest> updateValidator,
                               IMapper mapper,
                               IProductRepository productRepository,
                               IRabbitMQPublisher rabbitMQPublisher)
        {
            _addValidator = addValidator;
            _updateValidator = updateValidator;
            _mapper = mapper;
            _productRepository = productRepository;
            _rabbitMQPublisher = rabbitMQPublisher;
        }
        public async Task<ProductResponse?> AddProduct(ProductAddRequest request)
        {
            if (request == null) 
            {
                throw new ArgumentNullException(nameof(request));
            }
            var validationResult =await _addValidator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                string error= string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
                throw new ValidationException(error);
            }
            Product product = _mapper.Map<Product>(request);
            var addedProduct = await _productRepository.AddProduct(product);
            if (addedProduct == null)
            {
                return null;
            }
            return  _mapper.Map<ProductResponse>(addedProduct);
        }

        public async Task<bool> DeleteProduct(Guid productId)
        {
            var product = await _productRepository.GetProductById(productId);
            if (product == null)
            {
                return false;
            }
            return await _productRepository.DeleteProduct(productId);
        }

        public async Task<ProductResponse?> GetProductByCondition(Expression<Func<Product, bool>> conditionExpression)
        {
            var product = await _productRepository.GetProductByCondtion(conditionExpression);
            if (product == null)
            {
                return null;
            }
            return _mapper.Map<ProductResponse>(product);
        }

        public async Task<ProductResponse?> GetProductById(Guid id)
        {
            var product = await _productRepository.GetProductById(id);
            if (product == null)
            {
                throw new ArgumentException("Invalid product Id");
            }
            return _mapper.Map<ProductResponse>(product);
        }

        public async Task<List<ProductResponse?>> GetProducts()
        {
           var products =await _productRepository.GetProducts();
            if (products == null || !products.Any())
            {
                return null;
            }
            var productResponses = _mapper.Map<IEnumerable<ProductResponse>>(products);
            return productResponses.ToList();
        }

        public async Task<List<ProductResponse?>> GetProductsByCondition(Expression<Func<Product, bool>> conditionExpression)
        {
            var products = await _productRepository.GetProductsByCondition(conditionExpression);
            if (products == null || !products.Any())
            {
                return null;
            }
            var productResponses = _mapper.Map<IEnumerable<ProductResponse>>(products);
            return productResponses.ToList();
        }

        public async Task<ProductResponse?> UpdateProduct(ProductUpdateRequest request)
        {
            var product =await _productRepository.GetProductById(request.ProductId);
            if (product == null)
            {
                throw new ArgumentException("Invalid product Id");
            }
            var validationResult = await _updateValidator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                string error = string.Join(", ", validationResult.Errors.Select(e => e.ErrorMessage));
                throw new ValidationException(error);
            }
            var productToUpdate = _mapper.Map<Product>(request);

            var isProductNameChanged = productToUpdate.ProductName != product.ProductName;
            var updatedProduct = await _productRepository.UpdateProduct(productToUpdate);
            if (updatedProduct == null)
            {
                return null;
            }
            if (isProductNameChanged)
            {
                string routingKey = "product.update.name";
                var message = new ProductNameUpdateMessage(productToUpdate.ProductId, productToUpdate.ProductName);

                _rabbitMQPublisher.Publish<ProductNameUpdateMessage>(routingKey, message);
            }

            return _mapper.Map<ProductResponse>(updatedProduct);
        }
    }
}

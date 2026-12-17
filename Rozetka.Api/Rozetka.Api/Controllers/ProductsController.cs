using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rozetka.Api.Contracts.Catalog;
using Rozetka.Api.Contracts.Common;
using Rozetka.Application.Catalog;
using Rozetka.Application.Catalog.Models;
using Rozetka.Domain.Security;

namespace Rozetka.Api.Controllers
{
    /// <summary>
    /// Manages products in the catalog, including search, filtering, sorting, and pagination.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;

        public ProductsController(IProductService productService)
        {
            _productService = productService;
        }

        /// <summary>
        /// Searches and filters products with sorting and pagination.
        /// Inactive products are only returned when requested by an Admin.
        /// </summary>
        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(typeof(PagedResponse<ProductResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResponse<ProductResponse>>> Search(
            [FromQuery] ProductListQueryParameters parameters,
            CancellationToken cancellationToken)
        {
            var canSeeInactive = parameters.IncludeInactive && User.IsInRole(Roles.Admin);

            var query = new ProductQuery(
                parameters.Search,
                parameters.CategoryId,
                parameters.MinPrice,
                parameters.MaxPrice,
                parameters.InStockOnly,
                canSeeInactive,
                parameters.SortBy,
                parameters.Page,
                parameters.PageSize);

            var result = await _productService.SearchAsync(query, cancellationToken);
            return Ok(PagedResponse<ProductResponse>.From(result, ProductResponse.From));
        }

        /// <summary>
        /// Returns a single product by its numeric identifier.
        /// </summary>
        [HttpGet("{id:int}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProductResponse>> GetById(int id, CancellationToken cancellationToken)
        {
            var includeInactive = User.IsInRole(Roles.Admin);
            var product = await _productService.GetByIdAsync(id, includeInactive, cancellationToken);
            return Ok(ProductResponse.From(product));
        }

        /// <summary>
        /// Returns a single product by its URL slug.
        /// </summary>
        [HttpGet("by-slug/{slug}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProductResponse>> GetBySlug(string slug, CancellationToken cancellationToken)
        {
            var includeInactive = User.IsInRole(Roles.Admin);
            var product = await _productService.GetBySlugAsync(slug, includeInactive, cancellationToken);
            return Ok(ProductResponse.From(product));
        }

        /// <summary>
        /// Creates a new product in an existing category. Requires the Admin role.
        /// </summary>
        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ProductResponse>> Create(
            [FromBody] CreateProductRequest request,
            CancellationToken cancellationToken)
        {
            var command = new CreateProductCommand(
                request.Name,
                request.Slug,
                request.Description,
                request.Price,
                request.StockQuantity,
                request.ImageUrl,
                request.IsActive,
                request.CategoryId);

            var created = await _productService.CreateAsync(command, cancellationToken);
            var response = ProductResponse.From(created);
            return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
        }

        /// <summary>
        /// Updates an existing product. Requires the Admin role.
        /// </summary>
        [HttpPut("{id:int}")]
        [Authorize(Roles = Roles.Admin)]
        [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<ProductResponse>> Update(
            int id,
            [FromBody] UpdateProductRequest request,
            CancellationToken cancellationToken)
        {
            var command = new UpdateProductCommand(
                request.Name,
                request.Slug,
                request.Description,
                request.Price,
                request.StockQuantity,
                request.ImageUrl,
                request.IsActive,
                request.CategoryId);

            var updated = await _productService.UpdateAsync(id, command, cancellationToken);
            return Ok(ProductResponse.From(updated));
        }

        /// <summary>
        /// Updates only the stock quantity of an existing product. Requires the Admin role.
        /// </summary>
        [HttpPatch("{id:int}/stock")]
        [Authorize(Roles = Roles.Admin)]
        [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProductResponse>> UpdateStock(
            int id,
            [FromBody] UpdateProductStockRequest request,
            CancellationToken cancellationToken)
        {
            var updated = await _productService.UpdateStockAsync(id, request.StockQuantity, cancellationToken);
            return Ok(ProductResponse.From(updated));
        }

        /// <summary>
        /// Deletes a product by its identifier. Requires the Admin role.
        /// </summary>
        [HttpDelete("{id:int}")]
        [Authorize(Roles = Roles.Admin)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _productService.DeleteAsync(id, cancellationToken);
            return NoContent();
        }
    }
}

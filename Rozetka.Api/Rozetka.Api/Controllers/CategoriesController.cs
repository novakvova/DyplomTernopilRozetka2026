using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rozetka.Api.Contracts.Catalog;
using Rozetka.Application.Catalog;
using Rozetka.Application.Catalog.Models;
using Rozetka.Domain.Security;

namespace Rozetka.Api.Controllers
{
    /// <summary>
    /// Manages product categories in the catalog.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoriesController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        /// <summary>
        /// Returns all categories ordered by name.
        /// </summary>
        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(typeof(IReadOnlyList<CategoryResponse>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> GetAll(CancellationToken cancellationToken)
        {
            var categories = await _categoryService.GetAllAsync(cancellationToken);
            return Ok(categories.Select(CategoryResponse.From).ToArray());
        }

        /// <summary>
        /// Returns a single category by its numeric identifier.
        /// </summary>
        [HttpGet("{id:int}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CategoryResponse>> GetById(int id, CancellationToken cancellationToken)
        {
            var category = await _categoryService.GetByIdAsync(id, cancellationToken);
            return Ok(CategoryResponse.From(category));
        }

        /// <summary>
        /// Returns a single category by its URL slug.
        /// </summary>
        [HttpGet("by-slug/{slug}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CategoryResponse>> GetBySlug(string slug, CancellationToken cancellationToken)
        {
            var category = await _categoryService.GetBySlugAsync(slug, cancellationToken);
            return Ok(CategoryResponse.From(category));
        }

        /// <summary>
        /// Creates a new category. Requires the Admin role.
        /// </summary>
        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CategoryResponse>> Create(
            [FromBody] CreateCategoryRequest request,
            CancellationToken cancellationToken)
        {
            var command = new CreateCategoryCommand(request.Name, request.Slug, request.Description);
            var created = await _categoryService.CreateAsync(command, cancellationToken);
            var response = CategoryResponse.From(created);
            return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
        }

        /// <summary>
        /// Updates an existing category. Requires the Admin role.
        /// </summary>
        [HttpPut("{id:int}")]
        [Authorize(Roles = Roles.Admin)]
        [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CategoryResponse>> Update(
            int id,
            [FromBody] UpdateCategoryRequest request,
            CancellationToken cancellationToken)
        {
            var command = new UpdateCategoryCommand(request.Name, request.Slug, request.Description);
            var updated = await _categoryService.UpdateAsync(id, command, cancellationToken);
            return Ok(CategoryResponse.From(updated));
        }

        /// <summary>
        /// Deletes an empty category. Fails if the category still contains products. Requires the Admin role.
        /// </summary>
        [HttpDelete("{id:int}")]
        [Authorize(Roles = Roles.Admin)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            await _categoryService.DeleteAsync(id, cancellationToken);
            return NoContent();
        }
    }
}

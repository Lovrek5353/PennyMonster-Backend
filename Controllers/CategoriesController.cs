using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;
using PennyMonster.DTOs;
using PennyMonster.Models;
using PennyMonster.Services;
using Serilog.Core;

namespace PennyMonster.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
[EnableRateLimiting("TokenLimit")]
public class CategoriesController(ICategoryService categoryService, IUserService currentUser, ILogger<CategoriesController> logger) : ControllerBase
{
    [HttpGet]
    [OutputCache(PolicyName = "UserIsolatedCache")]
    public async Task<IActionResult> Get
        (
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] Guid? categoryID = null,
        [FromQuery] string? name = null
        )
    {
        if (pageSize > 100) pageSize = 100;
        if (page < 1) page = 1;

        var activeUserId = await currentUser.GetUserIdAsync();

        if (activeUserId == Guid.Empty)
        {
            logger.LogWarning("Valid JWT provided, but UserId could not be extracted. IP: {IpAddress}",
                HttpContext.Connection.RemoteIpAddress);

            return Unauthorized("User profile not synced.");
        }

        var (categories, totalCount) = await categoryService.GetCategoriesAsync(activeUserId, page, pageSize, categoryID, name);
        return Ok(new
        {
            Items= categories,
            TotalCount = totalCount,
            PageNumber= page,
            PageSize=pageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }

    // POST: api/categories
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CategoryCreateDto categoryDto)
    {
        var activeUserId= await currentUser.GetUserIdAsync();
        if (activeUserId == Guid.Empty)
        {
            logger.LogWarning("Valid JWT provided, but UserId could not be extracted. IP: {IpAddress}",
                HttpContext.Connection.RemoteIpAddress);

            return Unauthorized("User profile not synced.");
        }

        var result = await categoryService.CreateCategoryAsync(activeUserId, categoryDto);

        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    // DELETE: api/categories/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var activeUserId = await currentUser.GetUserIdAsync();
        if (activeUserId == Guid.Empty)
        {
            logger.LogWarning("Valid JWT provided, but UserId could not be extracted. IP: {IpAddress}",
                HttpContext.Connection.RemoteIpAddress);

            return Unauthorized("User profile not synced.");
        }

        var wasDeleted = await categoryService.DeleteCategoryAsync(id, activeUserId);

        if (!wasDeleted)
        {
            return NotFound("Category not found or you don't have permission to delete it.");
        }
        return NoContent();
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] CategoryUpdateDto dto)
    {
        var activeUserId = await currentUser.GetUserIdAsync();
        if (activeUserId == Guid.Empty)
        {
            logger.LogWarning("Valid JWT provided, but UserId could not be extracted. IP: {IpAddress}",
                HttpContext.Connection.RemoteIpAddress);

            return Unauthorized("User profile not synced.");
        }

        var updatedCategory = await categoryService.UpdateCategoryAsync(id, activeUserId, dto);

        if (updatedCategory == null)
        {
            return NotFound("Category not found or you do not have permission to edit it.");
        }

        return Ok(updatedCategory);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var activeUserId = await currentUser.GetUserIdAsync();
        if (activeUserId == Guid.Empty)
        {
            logger.LogWarning("Valid JWT provided, but UserId could not be extracted. IP: {IpAddress}",
                HttpContext.Connection.RemoteIpAddress);

            return Unauthorized("User profile not synced.");
        }

        var category = await categoryService.GetCategoryByIdAsync(id, activeUserId);

        if (category == null)
        {
            return NotFound($"Category with ID {id} was not found for this user.");
        }

        return Ok(category);
    }
}
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PennyMonster.Data;
using PennyMonster.DTOs;
using PennyMonster.Models;
using Serilog.Core;

namespace PennyMonster.Services;

public class CategoryService(PennyMonsterContext context, ILogger<CategoryService> logger) : ICategoryService
{
    public async Task<(IEnumerable<CategoryDto> Items, int TotalCount)> GetCategoriesAsync(
        Guid userId,
        int page = 1,
        int pageSize = 20,
        Guid? categoryID = null,
        string? name = null
        )
    {
        var query = context.Categories
            .Where(c => c.UserId == userId);

        if (categoryID.HasValue)
        {
            query = query.Where(c => c.Id == categoryID.Value);
        }

        if (!string.IsNullOrEmpty(name))
        {
            query = query.Where(c => c.Name.Contains(name));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(c => c.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                Color = c.Color,
                CreatedAtUtc = c.CreatedAtUtc,
                LastModified = c.LastModified
            })
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<CategoryDto> CreateCategoryAsync(Guid userId, CategoryCreateDto dto)
    {
        var category = new Category
        {
            Name = dto.Name,
            Description = dto.Description,
            Color = dto.Color,
            UserId = userId
        };

        context.Categories.Add(category);
        await context.SaveChangesAsync();

        logger.LogInformation("User {UserId} successfully created Category {CategoryId}", userId, category.Id);

        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            Color = category.Color,
            CreatedAtUtc = category.CreatedAtUtc,
            LastModified = category.LastModified
        };
    }

    public async Task<bool> DeleteCategoryAsync(Guid id, Guid userId)
    {
        var category = await context.Categories
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (category == null)
        {
            logger.LogWarning("Delete failed: User {UserId} attempted to delete Category {CategoryId}, but it was not found or access was denied.", userId, id);
            return false;
        }

        context.Categories.Remove(category);
        await context.SaveChangesAsync();
        logger.LogInformation("User {UserId} successfully deleted Category {CategoryId}", userId, id);

        return true;
    }

    public async Task<CategoryDto?> UpdateCategoryAsync(Guid id, Guid userId, CategoryUpdateDto dto)
    {
        var category = await context.Categories
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (category == null)
        {
            logger.LogWarning("Update failed: User {UserId} attempted to update Category {CategoryId}, but it was not found or access was denied.", userId, id);
            return null;
        }

        category.Name = dto.Name;
        category.Description = dto.Description;
        category.Color = dto.Color;

        await context.SaveChangesAsync();

        logger.LogInformation("User {UserId} successfully updated Category {CategoryId}", userId, id);

        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            Color = category.Color,
            CreatedAtUtc = category.CreatedAtUtc,
            LastModified = category.LastModified
        };
    }

    public async Task<CategoryDto?> GetCategoryByIdAsync(Guid id, Guid userId)
    {
        var category = await context.Categories
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (category == null) return null;

        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            Color = category.Color,
            CreatedAtUtc = category.CreatedAtUtc,
            LastModified = category.LastModified
        };
    }
}
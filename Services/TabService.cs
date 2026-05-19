using Microsoft.EntityFrameworkCore;
using PennyMonster.Data;
using PennyMonster.DTOs;
using PennyMonster.Enums;
using PennyMonster.Exceptions;
using PennyMonster.Models;
using Serilog.Core;

namespace PennyMonster.Services
{
    public class TabService(PennyMonsterContext context, ILogger<TabService> logger) : ITabService
    {
        public async Task<(IEnumerable<TabDto> Tabs, int TotalCount)> GetTabsAsync(Guid userId, int pageNumber, int pageSize, DateTime? startDate, DateTime? endDate)
        {
            var query = context.Tabs
                .Where(tab => tab.UserId == userId);
            if (startDate.HasValue)
            {
                query = query.Where(tab => tab.StartDate >= startDate.Value);
            }
            if (endDate.HasValue)
            {
                query = query.Where(tab => tab.DueDate <= endDate.Value);
            }
            var totalCount = await query.CountAsync();
            var tabs = await query
                .OrderByDescending(tab => tab.CreatedAtUtc)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            bool madeChanges = false;
            foreach (var tab in tabs)
            {
                var oldStatus = tab.Status;
                tab.EvaluateTimeBasedStatus(DateTime.UtcNow);
                if (tab.Status != oldStatus) madeChanges = true;
            }
            if (madeChanges) await context.SaveChangesAsync();
            var tabDtos = tabs.Select(tab => new TabDto
            {
                Id = tab.Id,
                Name = tab.Name,
                Description = tab.Description,
                InitialAmount = tab.InitialAmount,
                OutstandingBalance = tab.OutstandingBalance,
                InterestRate = tab.InterestRate,
                StartDate = tab.StartDate,
                DueDate = tab.DueDate,
                BillingFrequency = tab.BillingFrequency,
                Lender = tab.Lender,
                PriorityLevel = tab.PriorityLevel,
                Color = tab.Color,
                MonthlyPayment = tab.MonthlyPayment,
                CreatedAt = tab.CreatedAtUtc,
                LastModified = tab.LastModified
            });
            return (tabDtos, totalCount);
        }
        public async Task<TabDto> CreateTabAsync(Guid userId, TabCreateDto dto)
        {
            var tab = new Tab(userId, dto.Name, dto.InitialAmount, dto.DueDate)
            {
                Description = dto.Description,
                InterestRate = dto.InterestRate,
                StartDate = dto.StartDate,
                DueDate = dto.DueDate,
                BillingFrequency = dto.BillingFrequency,
                Lender = dto.Lender,
                PriorityLevel = dto.PriorityLevel,
                Color = dto.Color,
                MonthlyPayment = dto.MonthlyPayment
            };

            context.Tabs.Add(tab);
            await context.SaveChangesAsync();

            logger.LogInformation("User {UserId} successfully created Tab {TabID}", userId, tab.Id);

            return new TabDto
            {
                Id = tab.Id,
                Name = tab.Name,
                Description = tab.Description,
                InitialAmount = tab.InitialAmount,
                OutstandingBalance = tab.OutstandingBalance,
                InterestRate = tab.InterestRate,
                StartDate = tab.StartDate,
                DueDate = tab.DueDate,
                BillingFrequency = tab.BillingFrequency,
                Lender = tab.Lender,
                PriorityLevel = tab.PriorityLevel,
                Color = tab.Color,
                MonthlyPayment = tab.MonthlyPayment,
                CreatedAt = tab.CreatedAtUtc,
                LastModified = tab.LastModified,
            };
        }

        public async Task<bool> DeleteTabAsync(Guid userId, Guid id)
        {
            var tab=await context.Tabs
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId==userId);

            if (tab == null)
            {
                logger.LogWarning("Delete failed: User {UserId} attempted to delete Tab {TabId}, but it was not found or access was denied.", userId, id);
                return false;
            }
            context.Tabs.Remove(tab);
            await context.SaveChangesAsync();
            logger.LogInformation("User {UserId} successfully deleted Tab {TabId}", userId, id);
            return true;
        }

        public async Task<TabDto?> GetTabByIdAsync(Guid userId, Guid id)
        {
            var tab = await context.Tabs
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

            if (tab == null) return null;

            tab.EvaluateTimeBasedStatus(DateTime.UtcNow);

            return new TabDto
            {
                Id=tab.Id,
                Name=tab.Name,
                Description=tab.Description,
                InitialAmount=tab.InitialAmount,
                OutstandingBalance=tab.OutstandingBalance,
                InterestRate=tab.InterestRate,
                StartDate=tab.StartDate,
                DueDate=tab.DueDate,
                BillingFrequency=tab.BillingFrequency,
                Lender=tab.Lender,
                PriorityLevel=tab.PriorityLevel,
                Color=tab.Color,
                MonthlyPayment=tab.MonthlyPayment,
                CreatedAt=tab.CreatedAtUtc,
                LastModified=tab.LastModified
            };
        }

        public async Task<TabDto?> UpdateTabAsync(Guid userId, Guid id, TabUpdateDto tabDto)
        {
            var tab = await context.Tabs
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

            if (tab == null)
            {
                logger.LogWarning("Delete failed: User {UserId} attempted to delete Tab {TabID}, but it was not found or access was denied.", userId, id);
                return null;
            }

            if (tab.InitialAmount != tabDto.InitialAmount)
            {
                tab.AdjustInitialAmount(tabDto.InitialAmount);
            }
            tab.Name=tabDto.Name;
            tab.Description=tabDto.Description;
            tab.InterestRate=tabDto.InterestRate;
            tab.StartDate=tabDto.StartDate;
            tab.DueDate=tabDto.DueDate;
            tab.BillingFrequency=tabDto.BillingFrequency;
            tab.Lender=tabDto.Lender;
            tab.PriorityLevel=tabDto.PriorityLevel;
            tab.Color=tabDto.Color;

            await context.SaveChangesAsync();

            logger.LogInformation("User {UserId} successfully updated Tab {TabID}", userId, id);

            return new TabDto
            {
                Id = tab.Id,
                Name = tab.Name,
                Description = tab.Description,
                InitialAmount = tab.InitialAmount,
                OutstandingBalance = tab.OutstandingBalance,
                InterestRate = tab.InterestRate,
                StartDate = tab.StartDate,
                DueDate = tab.DueDate,
                BillingFrequency = tab.BillingFrequency,
                Lender = tab.Lender,
                PriorityLevel = tab.PriorityLevel,
                Color = tab.Color,
                CreatedAt = tab.CreatedAtUtc,
                LastModified = tab.LastModified
            };
        }

        public async Task<bool> UpdateTabStatusAsync(Guid userId, Guid id, TabStatus newStatus)
        {
            var tab = await context.Tabs
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

            if (tab == null)
            {
                logger.LogWarning("Update status failed: User {UserId} attempted to modify Tab {TabId}, but it was not found or access was denied.", userId, id);
                return false;
            }

            switch (newStatus)
            {
                case TabStatus.Cancelled:
                    tab.Cancel();
                    break;
                case TabStatus.Frozen:
                    tab.Freeze();
                    break;
                case TabStatus.Active:
                    tab.Reactivate();
                    break;
                default:
                    throw new BusinessRuleException($"Manual transition to {newStatus} is not allowed.");
            }

            await context.SaveChangesAsync();

            logger.LogInformation("User {UserId} successfully changed Tab {TabId} status to {NewStatus}", userId, id, newStatus);

            return true;
        }
        public async Task ProcessOverdueTabsAsync()
        {
            var today = DateTime.UtcNow;

            try
            {
                var overdueTabs = await context.Tabs
                    .Where(t => t.Status == TabStatus.Active && t.DueDate < today)
                    .ToListAsync();

                if (!overdueTabs.Any())
                {
                    logger.LogDebug("ProcessOverdueTabs executed: No tabs required updating.");
                    return;
                }

                foreach (var tab in overdueTabs)
                {
                    tab.MarkAsOverdue();
                }

                await context.SaveChangesAsync();
                logger.LogInformation("Successfully marked {Count} tabs as Overdue.", overdueTabs.Count);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "A critical error occurred while processing overdue tabs.");
                throw;
            }
        }
    }
}

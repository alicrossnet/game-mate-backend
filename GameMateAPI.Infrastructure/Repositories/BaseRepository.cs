using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace GameMateAPI.Infrastructure.Repositories;
public abstract class BaseRepository<TEntity, TKey>(GameMateDbContext dbContext, ILogger<BaseRepository<TEntity, TKey>> _logger)
    where TEntity : class, new()
{
    protected abstract Expression<Func<TEntity, TKey>> KeySelector { get; }

    public async Task<TEntity?> AddAsync(TEntity entity)
    {
        if (entity == null)
        {
            _logger.LogError("Cannot add a null {EntityType} entity", typeof(TEntity).Name);
            throw new ArgumentNullException(nameof(entity));
        }

        try
        {
            await dbContext.Set<TEntity>().AddAsync(entity).ConfigureAwait(false);
            return entity;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding {EntityType} entity asynchronously: {ErrorMessage}", typeof(TEntity).Name, ex.Message);
            throw;
        }
    }

    public async Task<IEnumerable<TEntity>> AddRangeAsync(IEnumerable<TEntity> entities)
    {
        if (entities == null || !entities.Any())
        {
            _logger.LogWarning("Attempted to add an empty or null list of {EntityType}", typeof(TEntity).Name);
            throw new ArgumentNullException(nameof(entities));
        }

        try
        {
            await dbContext.Set<TEntity>().AddRangeAsync(entities).ConfigureAwait(false);
            return entities;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding range of {EntityType} entities asynchronously: {ErrorMessage}", typeof(TEntity).Name, ex.Message);
            throw;
        }
    }

    public async Task<TEntity> AddAsync(TEntity entity, DbContext context)
    {
        if (entity == null)
        {
            _logger.LogError("Cannot add a null {EntityType} entity with context", typeof(TEntity).Name);
            throw new ArgumentNullException(nameof(entity));
        }

        if (context == null)
        {
            _logger.LogError("Cannot add {EntityType} entity with null context", typeof(TEntity).Name);
            throw new ArgumentNullException(nameof(context));
        }

        try
        {
            await context.Set<TEntity>().AddAsync(entity).ConfigureAwait(false);
            return entity;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding {EntityType} entity with context asynchronously: {ErrorMessage}", typeof(TEntity).Name, ex.Message);
            throw;
        }
    }

    public async Task AddMapAsync(TEntity entity)
    {
        if (entity == null)
        {
            _logger.LogError("Cannot add a null {EntityType} mapping entity", typeof(TEntity).Name);
            throw new ArgumentNullException(nameof(entity));
        }

        try
        {
            await dbContext.Set<TEntity>().AddAsync(entity).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding {EntityType} mapping entity asynchronously: {ErrorMessage}", typeof(TEntity).Name, ex.Message);
            throw;
        }
    }

    public async Task<TEntity?> GetAsync(TKey id)
    {
        try
        {
            var item = await dbContext.Set<TEntity>()
                                      .FindAsync(id)
                                      .ConfigureAwait(false);
            if (item == null)
            {
                _logger.LogWarning("{EntityType} entity with ID {Id} not found", typeof(TEntity).Name, id);
            }

            return item;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting {EntityType} entity with ID {Id} asynchronously: {ErrorMessage}", typeof(TEntity).Name, id, ex.Message);
            throw;
        }
    }

    public async Task<TEntity?> GetAsync(Expression<Func<TEntity, bool>> predicate)
    {
        if (predicate == null)
        {
            _logger.LogError("Cannot get {EntityType} entity with null predicate", typeof(TEntity).Name);
            throw new ArgumentNullException(nameof(predicate));
        }

        try
        {
            var item = await dbContext.Set<TEntity>()
                                     .FirstOrDefaultAsync(predicate)
                                     .ConfigureAwait(false);
            if (item == null)
            {
                _logger.LogWarning("{EntityType} entity not found with specified condition", typeof(TEntity).Name);
            }

            return item;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting {EntityType} entity with predicate asynchronously: {ErrorMessage}", typeof(TEntity).Name, ex.Message);
            throw;
        }
    }

    public async Task<IEnumerable<TEntity>> GetListAsync()
    {
        try
        {
            return await dbContext.Set<TEntity>().ToListAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all {EntityType} entities asynchronously: {ErrorMessage}", typeof(TEntity).Name, ex.Message);
            throw;
        }
    }

    public async Task<IEnumerable<TEntity>> GetListAsync(
        Expression<Func<TEntity, bool>> predicate,
        Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
        int? skip = null,
        int? take = null)
    {
        if (predicate == null)
        {
            _logger.LogError("Cannot get {EntityType} list with null predicate", typeof(TEntity).Name);
            throw new ArgumentNullException(nameof(predicate));
        }

        try
        {
            IQueryable<TEntity> query = dbContext.Set<TEntity>().Where(predicate);

            if (orderBy != null)
            {
                query = orderBy(query);
            }

            if (skip.HasValue)
            {
                query = query.Skip(skip.Value);
            }

            if (take.HasValue)
            {
                query = query.Take(take.Value);
            }

            return await query.ToListAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting {EntityType} list with predicate asynchronously: {ErrorMessage}", typeof(TEntity).Name, ex.Message);
            throw;
        }
    }

    public Task<TEntity?> UpdateAsync(TEntity entity)
    {
        if (entity == null)
        {
            _logger.LogError("Cannot update a null {EntityType} entity", typeof(TEntity).Name);
            throw new ArgumentNullException(nameof(entity));
        }

        try
        {
            dbContext.Set<TEntity>().Update(entity);
            return Task.FromResult<TEntity?>(entity);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating {EntityType} entity asynchronously: {ErrorMessage}", typeof(TEntity).Name, ex.Message);
            throw;
        }
    }

    public Task<IEnumerable<TEntity>> UpdateRangeAsync(IEnumerable<TEntity> entities)
    {
        if (entities == null)
        {
            _logger.LogError("Cannot update a null collection of {EntityType} entities", typeof(TEntity).Name);
            throw new ArgumentNullException(nameof(entities));
        }

        try
        {
            dbContext.Set<TEntity>().UpdateRange(entities);
            return Task.FromResult(entities);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating range of {EntityType} entities: {ErrorMessage}", typeof(TEntity).Name, ex.Message);
            throw;
        }
    }

    public async Task DeleteAsync(TKey id)
    {
        try
        {
            TEntity? entity = await GetAsync(id).ConfigureAwait(false);
            if (entity == null)
            {
                _logger.LogWarning("Cannot delete {EntityType} entity: Entity with ID {Id} not found", typeof(TEntity).Name, id);
                return;
            }

            dbContext.Set<TEntity>().Remove(entity);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting {EntityType} entity with ID {Id} asynchronously: {ErrorMessage}", typeof(TEntity).Name, id, ex.Message);
            throw;
        }
    }

    public async Task<bool> DeleteAsync(Expression<Func<TEntity, bool>> predicate)
    {
        try
        {
            var entities = await dbContext.Set<TEntity>()
                .Where(predicate)
                .ToListAsync()
                .ConfigureAwait(false);

            if (entities.Count == 0)
            {
                _logger.LogWarning("Cannot delete {EntityType} entities: No entities found matching the specified condition", typeof(TEntity).Name);
                return false;
            }

            dbContext.Set<TEntity>().RemoveRange(entities);

            _logger.LogInformation("Successfully prepared {Count} {EntityType} entities for deletion", entities.Count, typeof(TEntity).Name);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting {EntityType} entities with predicate asynchronously: {ErrorMessage}", typeof(TEntity).Name, ex.Message);
            throw;
        }
    }

    public Task DeleteRangeAsync(IEnumerable<TEntity> entities)
    {
        try
        {
            var entityList = entities?.ToList();

            if (entityList == null || entityList.Count == 0)
            {
                _logger.LogWarning("Cannot delete {EntityType} entities: The input list is null or empty", typeof(TEntity).Name);
                return Task.CompletedTask;
            }

            dbContext.Set<TEntity>().RemoveRange(entityList);

            _logger.LogInformation("Successfully prepared {Count} {EntityType} entities for deletion", entityList.Count, typeof(TEntity).Name);
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting range of {EntityType} entities asynchronously: {ErrorMessage}", typeof(TEntity).Name, ex.Message);
            throw;
        }
    }

    public async Task<int> CountAsync(Expression<Func<TEntity, bool>>? predicate = null)
    {
        try
        {
            if (predicate == null)
            {
                return await dbContext.Set<TEntity>().CountAsync().ConfigureAwait(false);
            }
            else
            {
                return await dbContext.Set<TEntity>().CountAsync(predicate).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            var predicateInfo = predicate == null ? "without predicate" : "with predicate";
            _logger.LogError(
                ex,
                "Error counting {EntityType} entities {PredicateInfo} asynchronously: {ErrorMessage}",
                typeof(TEntity).Name,
                predicateInfo,
                ex.Message);
            throw;
        }
    }
}

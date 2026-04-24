using BLL.Exceptions;
using BLL.Interfaces;
using DAL.Interfaces;

namespace BLL.Services;

public class GenericService<TEntity, TDto, TCreateDto, TUpdateDto>(
    IGenericRepository<TEntity> repository,
    Func<TEntity, TDto> toDto,
    Func<TCreateDto, TEntity> toEntity,
    Action<TEntity, TUpdateDto> applyUpdate)
    : IGenericService<TDto, TCreateDto, TUpdateDto>
    where TEntity : class
{
    public async Task<TDto?> GetByIdAsync(Guid id)
    {
        var entity = await repository.GetByIdAsync(id);
        return entity is null ? default : toDto(entity);
    }

    public async Task<IEnumerable<TDto>> GetAllAsync()
    {
        var entities = await repository.GetAllAsync();
        return entities.Select(toDto);
    }

    public async Task<TDto> CreateAsync(TCreateDto dto)
    {
        var entity = toEntity(dto);
        var created = await repository.CreateAsync(entity);
        return toDto(created);
    }

    public async Task<TDto> UpdateAsync(Guid id, TUpdateDto dto)
    {
        var entity = await repository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Ressource introuvable avec l'ID {id}.");

        applyUpdate(entity, dto);
        var updated = await repository.UpdateAsync(entity);
        return toDto(updated);
    }

    public async Task DeleteAsync(Guid id)
    {
        if (!await repository.ExistsAsync(id))
            throw new NotFoundException($"Ressource introuvable avec l'ID {id}.");

        await repository.DeleteAsync(id);
    }
}

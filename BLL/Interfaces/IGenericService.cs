namespace BLL.Interfaces;

public interface IGenericService<TDto, TCreateDto, TUpdateDto>
{
    Task<TDto?> GetByIdAsync(Guid id);
    Task<IEnumerable<TDto>> GetAllAsync();
    Task<TDto> CreateAsync(TCreateDto dto);
    Task<TDto> UpdateAsync(Guid id, TUpdateDto dto);
    Task DeleteAsync(Guid id);
}

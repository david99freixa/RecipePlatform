using RecipePlatform.Services.DTOs;

namespace RecipePlatform.Services.Interfaces;

public interface IIngredientService
{
    List<IngredientDto> GetAll();

    IngredientDto Create(CreateIngredientDto dto);

    bool Validate(int id);

    // Corrigir o nome de um ingrediente
    bool Rename(int id, CreateIngredientDto dto);

    // Consultar apenas ingredientes validados
    List<IngredientDto> GetValidated();

    // Eliminar um ingrediente sem associações
    bool Delete(int id);

    // Fundir dois ingredientes existentes
    bool Merge(int sourceId, int targetId);
}
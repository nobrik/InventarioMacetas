using Macetas.Data;
using Macetas.Models.Bases;
using Macetas.ModelsDTO;
using System.Text.Json;

namespace Macetas.Services;

public record ValidacionBasesResult(bool EsValido, string Mensaje, List<BaseImportDto> Elementos);
public record ImportacionBasesResult(bool Exitoso, string Mensaje);

public class BaseImportService
{
    private readonly DataBaseService _dbService;

    public BaseImportService(DataBaseService dbService)
    {
        _dbService = dbService;
    }

    public async Task<ValidacionBasesResult> ValidarJsonAsync(FileResult archivo)
    {
        using var stream = await archivo.OpenReadAsync();
        var elementos = await JsonSerializer.DeserializeAsync<List<BaseImportDto>>(stream, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (elementos is null || elementos.Count == 0)
            return new(false, "El JSON está vacío o no contiene un arreglo de bases.", new());

        var validos = elementos
            .Where(e => !string.IsNullOrWhiteSpace(e.Nombre) && e.Precio >= 0 && e.Stock >= 0)
            .ToList();

        if (validos.Count == 0)
            return new(false, "Ninguna base cumple con nombre, precio >= 0 y stock >= 0.", new());

        return new(true, $"{validos.Count} base(s) listas para importar.", validos);
    }

    public async Task<ImportacionBasesResult> ImportarAsync(List<BaseImportDto> elementos)
    {
        var colores = (await _dbService.ObtenerTodosAsync<ColorBase>()).ToList();
        var tamanos = (await _dbService.ObtenerTodosAsync<TamañoBase>()).ToList();
        var medidas = (await _dbService.ObtenerTodosAsync<MedidaBase>()).ToList();
        var materiales = (await _dbService.ObtenerTodosAsync<MaterialBase>()).ToList();
        var basesExistentes = (await _dbService.ObtenerTodosAsync<BaseMaceta>()).ToList();

        int insertadas = 0;
        int omitidas = 0;

        foreach (var dto in elementos)
        {
            string nombre = dto.Nombre.Trim();

            int idColor = await ResolverColorAsync(dto.Id_ColorBase, colores);
            int idTamano = await ResolverTamanoAsync(dto.Id_TamañoBase, tamanos);
            int idMedida = await ResolverMedidaAsync(dto.Id_MedidaBase, medidas);
            int idMaterial = await ResolverMaterialAsync(dto.Id_MaterialBase, materiales);

            bool duplicada = basesExistentes.Any(b =>
                b.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase) &&
                b.Id_MedidaBase == idMedida &&
                b.Id_MaterialBase == idMaterial);

            if (duplicada)
            {
                omitidas++;
                continue;
            }

            var nuevaBase = new BaseMaceta
            {
                Nombre = nombre.Length > 100 ? nombre[..100] : nombre,
                Precio = dto.Precio,
                Stock = dto.Stock,
                Id_ColorBase = idColor,
                Id_TamañoBase = idTamano,
                Id_MedidaBase = idMedida,
                Id_MaterialBase = idMaterial,
                ImagenPathBase = dto.ImagenPathBase
            };

            await _dbService.AgregarItemAsync(nuevaBase);
            basesExistentes.Add(nuevaBase);
            insertadas++;
        }

        return new(true, $"Importación lista: {insertadas} base(s) agregada(s), {omitidas} omitida(s) por duplicado.");
    }

    private async Task<int> ResolverColorAsync(string? nombre, List<ColorBase> cache)
    {
        string limpio = string.IsNullOrWhiteSpace(nombre) ? "Sin color" : nombre.Trim();
        var existente = cache.FirstOrDefault(c => c.Nombre.Equals(limpio, StringComparison.OrdinalIgnoreCase));
        if (existente != null) return existente.Id_ColorBase;

        var nuevo = new ColorBase { Nombre = limpio };
        await _dbService.AgregarItemAsync(nuevo);
        cache.Add(nuevo);
        return nuevo.Id_ColorBase;
    }

    private async Task<int> ResolverTamanoAsync(string? nombre, List<TamañoBase> cache)
    {
        string limpio = string.IsNullOrWhiteSpace(nombre) ? "Estándar" : nombre.Trim();
        var existente = cache.FirstOrDefault(t => t.Nombre.Equals(limpio, StringComparison.OrdinalIgnoreCase));
        if (existente != null) return existente.Id_TamañoBase;

        var nuevo = new TamañoBase { Nombre = limpio };
        await _dbService.AgregarItemAsync(nuevo);
        cache.Add(nuevo);
        return nuevo.Id_TamañoBase;
    }

    private async Task<int> ResolverMedidaAsync(string? nombre, List<MedidaBase> cache)
    {
        string limpio = string.IsNullOrWhiteSpace(nombre) ? "Sin medida" : nombre.Trim();
        var existente = cache.FirstOrDefault(m => m.Nombre.Equals(limpio, StringComparison.OrdinalIgnoreCase));
        if (existente != null) return existente.Id_MedidaBase;

        var nuevo = new MedidaBase { Nombre = limpio };
        await _dbService.AgregarItemAsync(nuevo);
        cache.Add(nuevo);
        return nuevo.Id_MedidaBase;
    }

    private async Task<int> ResolverMaterialAsync(string? nombre, List<MaterialBase> cache)
    {
        string limpio = string.IsNullOrWhiteSpace(nombre) ? "Sin material" : nombre.Trim();
        var existente = cache.FirstOrDefault(m => m.Nombre.Equals(limpio, StringComparison.OrdinalIgnoreCase));
        if (existente != null) return existente.Id_MaterialBase;

        var nuevo = new MaterialBase { Nombre = limpio };
        await _dbService.AgregarItemAsync(nuevo);
        cache.Add(nuevo);
        return nuevo.Id_MaterialBase;
    }
}
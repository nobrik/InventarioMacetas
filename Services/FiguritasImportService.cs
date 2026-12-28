using Macetas.Data;
using Macetas.Models.Figuritas;
using Macetas.ModelsDTO;
using System.Text.Json;

namespace Macetas.Services;

public class FiguritaImportService
{
    private readonly DataBaseService _dbService;

    public FiguritaImportService(DataBaseService dbService)
    {
        _dbService = dbService;
    }

    public async Task<ResultadoValidacionFiguritas> ValidarJsonAsync(FileResult archivo)
    {
        using var stream = await archivo.OpenReadAsync();

        List<FiguritaImportDto>? elementos;
        try
        {
            elementos = await JsonSerializer.DeserializeAsync<List<FiguritaImportDto>>(stream, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (JsonException)
        {
            return new(false, "El archivo no tiene un formato JSON válido.", new());
        }

        if (elementos is null || elementos.Count == 0)
            return new(false, "El JSON está vacío o no contiene un arreglo de figuritas.", new());

        var validos = elementos
            .Where(e =>
                !string.IsNullOrWhiteSpace(e.Nombre) &&
                e.Precio.HasValue && e.Precio.Value >= 0 &&
                e.Stock.HasValue && e.Stock.Value >= 0)
            .ToList();

        if (validos.Count == 0)
            return new(false, "Ninguna figurita cumple con nombre, precio >= 0 y stock >= 0.", new());

        int descartados = elementos.Count - validos.Count;
        string mensaje = descartados > 0
            ? $"{validos.Count} figurita(s) válidas ({descartados} omitida(s) por datos inválidos)."
            : $"{validos.Count} figurita(s) listas para importar.";

        return new(true, mensaje, validos);
    }

    public async Task<ResultadoImportacionFiguritas> ImportarAsync(List<FiguritaImportDto> elementos)
    {
        var materiales = (await _dbService.ObtenerTodosAsync<FiguritasMaterial>()).ToList();
        var disenos = (await _dbService.ObtenerTodosAsync<FiguritasDiseño>()).ToList();
        var figuritasExistentes = (await _dbService.ObtenerTodosAsync<Figuritas>()).ToList();

        int insertadas = 0;
        int omitidas = 0;
        int catalogosCreados = 0;

        foreach (var dto in elementos)
        {
            string nombre = dto.Nombre!.Trim();
            decimal precio = dto.Precio!.Value;
            int stock = dto.Stock!.Value;

            var (idMaterial, creadoMat) = await ResolverMaterialAsync(dto.Material, materiales);
            var (idDiseno, creadoDis) = await ResolverDisenoAsync(dto.Diseno, disenos);

            if (creadoMat) catalogosCreados++;
            if (creadoDis) catalogosCreados++;

            bool duplicada = figuritasExistentes.Any(f =>
                !string.IsNullOrWhiteSpace(f.Nombre) &&
                f.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase) &&
                f.Id_Material == idMaterial &&
                f.Id_Diseño == idDiseno);

            if (duplicada)
            {
                omitidas++;
                continue;
            }

            var nuevaFigurita = new Figuritas
            {
                Nombre = nombre.Length > 100 ? nombre[..100] : nombre,
                Precio = precio,
                Stock = stock,
                Id_Material = idMaterial,
                Id_Diseño = idDiseno,
                ImagenPathBase = string.IsNullOrWhiteSpace(dto.ImagenPathBase) ? null : dto.ImagenPathBase.Trim()
            };

            await _dbService.AgregarItemAsync(nuevaFigurita);
            figuritasExistentes.Add(nuevaFigurita);
            insertadas++;
        }

        string mensaje = $"Importación lista: {insertadas} figurita(s) agregada(s), {catalogosCreados} catálogo(s) creado(s), {omitidas} omitida(s) por duplicado.";
        return new(true, mensaje, insertadas, catalogosCreados);
    }

    private async Task<(int Id, bool Creado)> ResolverMaterialAsync(string? nombre, List<FiguritasMaterial> cache)
    {
        string limpio = string.IsNullOrWhiteSpace(nombre) ? "Sin material" : nombre.Trim();
        var existente = cache.FirstOrDefault(m => m.Nombre.Equals(limpio, StringComparison.OrdinalIgnoreCase));
        if (existente != null) return (existente.Id_Material, false);

        var nuevo = new FiguritasMaterial { Nombre = limpio };
        await _dbService.AgregarItemAsync(nuevo);
        cache.Add(nuevo);
        return (nuevo.Id_Material, true);
    }

    private async Task<(int Id, bool Creado)> ResolverDisenoAsync(string? nombre, List<FiguritasDiseño> cache)
    {
        string limpio = string.IsNullOrWhiteSpace(nombre) ? "Sin diseño" : nombre.Trim();
        var existente = cache.FirstOrDefault(d => d.Nombre.Equals(limpio, StringComparison.OrdinalIgnoreCase));
        if (existente != null) return (existente.Id_Diseño, false);

        var nuevo = new FiguritasDiseño { Nombre = limpio };
        await _dbService.AgregarItemAsync(nuevo);
        cache.Add(nuevo);
        return (nuevo.Id_Diseño, true);
    }
}
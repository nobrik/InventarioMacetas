using Macetas.Data;
using Macetas.Models.Macetas;
using Macetas.ModelsDTO;
using System.Text.Json;

namespace Macetas.Services;
public class MacetaImportService
{
    private readonly DataBaseService _dbService;

    public MacetaImportService(DataBaseService dbService)
    {
        _dbService = dbService;
    }

    public async Task<ResultadoValidacionMacetas> ValidarJsonAsync(FileResult archivo)
    {
        if (!archivo.FileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            return new(false, "El archivo debe tener extensión .json.", new());

        string contenido;
        try
        {
            await using var stream = await archivo.OpenReadAsync();
            using var reader = new StreamReader(stream);
            contenido = await reader.ReadToEndAsync();
        }
        catch (Exception ex)
        {
            return new(false, $"Error al leer el archivo: {ex.Message}", new());
        }

        if (string.IsNullOrWhiteSpace(contenido))
            return new(false, "El archivo JSON está vacío.", new());

        List<MacetaImportDto>? elementos;
        try
        {
            var opciones = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
            elementos = JsonSerializer.Deserialize<List<MacetaImportDto>>(contenido, opciones);
        }
        catch (JsonException)
        {
            return new(false, "JSON inválido: debe ser un arreglo ([...]) de objetos de maceta.", new());
        }

        if (elementos is null || elementos.Count == 0)
            return new(false, "El JSON no contiene macetas.", new());

        for (int i = 0; i < elementos.Count; i++)
        {
            var item = elementos[i];
            int fila = i + 1;

            if (string.IsNullOrWhiteSpace(item.Nombre))
                return new(false, $"Registro #{fila}: 'Nombre' es obligatorio.", new());

            if (item.Nombre.Trim().Length > 100)
                return new(false, $"Registro #{fila} ({item.Nombre}): 'Nombre' supera los 100 caracteres.", new());

            if (string.IsNullOrWhiteSpace(item.Color))
                return new(false, $"Registro #{fila} ({item.Nombre}): 'Color' es obligatorio.", new());

            if (string.IsNullOrWhiteSpace(item.Diseno))
                return new(false, $"Registro #{fila} ({item.Nombre}): 'Diseno' es obligatorio.", new());

            if (string.IsNullOrWhiteSpace(item.Modelo))
                return new(false, $"Registro #{fila} ({item.Nombre}): 'Modelo' es obligatorio.", new());

            if (string.IsNullOrWhiteSpace(item.Tamano))
                return new(false, $"Registro #{fila} ({item.Nombre}): 'Tamano' es obligatorio.", new());

            if (!item.Stock.HasValue || item.Stock.Value < 0)
                return new(false, $"Registro #{fila} ({item.Nombre}): 'Stock' debe ser un número mayor o igual a 0.", new());

            if (!item.Precio.HasValue || item.Precio.Value < 0)
                return new(false, $"Registro #{fila} ({item.Nombre}): 'Precio' debe ser mayor o igual a 0.", new());
        }

        return new(true, $"Válido: {elementos.Count} macetas listas para importar.", elementos);
    }

    public async Task<ResultadoImportacionMacetas> ImportarAsync(List<MacetaImportDto> elementos)
    {
        if (elementos.Count == 0)
            return new(false, "No hay elementos para importar.", 0, 0);

        await _dbService.Init();

        var colores = (await _dbService.ObtenerTodosAsync<Colores>())
            .ToDictionary(c => c.Nombre.Trim(), c => c.Id_Colores, StringComparer.OrdinalIgnoreCase);

        var disenos = (await _dbService.ObtenerTodosAsync<Diseño>())
            .ToDictionary(d => d.Nombre.Trim(), d => d.Id_Diseño, StringComparer.OrdinalIgnoreCase);

        var modelos = (await _dbService.ObtenerTodosAsync<Modelos>())
            .ToDictionary(m => m.Nombre.Trim(), m => m.Id_Modelos, StringComparer.OrdinalIgnoreCase);

        var tamanos = (await _dbService.ObtenerTodosAsync<Tamaño>())
            .ToDictionary(t => t.Nombre.Trim(), t => t.Id_Tamaño, StringComparer.OrdinalIgnoreCase);

        int catalogosCreados = 0;

        foreach (var dto in elementos)
        {
            string colorNombre = dto.Color!.Trim();
            if (!colores.ContainsKey(colorNombre))
            {
                var nuevoColor = new Colores { Nombre = colorNombre };
                await _dbService.AgregarItemAsync(nuevoColor);
                colores[colorNombre] = nuevoColor.Id_Colores;
                catalogosCreados++;
            }

            string disenoNombre = dto.Diseno!.Trim();
            if (!disenos.ContainsKey(disenoNombre))
            {
                var nuevoDiseno = new Diseño { Nombre = disenoNombre };
                await _dbService.AgregarItemAsync(nuevoDiseno);
                disenos[disenoNombre] = nuevoDiseno.Id_Diseño;
                catalogosCreados++;
            }

            string modeloNombre = dto.Modelo!.Trim();
            if (!modelos.ContainsKey(modeloNombre))
            {
                var nuevoModelo = new Modelos { Nombre = modeloNombre };
                await _dbService.AgregarItemAsync(nuevoModelo);
                modelos[modeloNombre] = nuevoModelo.Id_Modelos;
                catalogosCreados++;
            }

            string tamanoNombre = dto.Tamano!.Trim();
            if (!tamanos.ContainsKey(tamanoNombre))
            {
                var nuevoTamano = new Tamaño { Nombre = tamanoNombre };
                await _dbService.AgregarItemAsync(nuevoTamano);
                tamanos[tamanoNombre] = nuevoTamano.Id_Tamaño;
                catalogosCreados++;
            }
        }

        var macetasNuevas = elementos.Select(dto => new Maceta
        {
            Nombre = dto.Nombre!.Trim(),
            Stock = dto.Stock!.Value,
            Colores = colores[dto.Color!.Trim()],
            Diseño = disenos[dto.Diseno!.Trim()],
            Modelos = modelos[dto.Modelo!.Trim()],
            Tamaños = tamanos[dto.Tamano!.Trim()],
            Precio = dto.Precio!.Value,
            ImagenPath = string.IsNullOrWhiteSpace(dto.ImagenPath) ? null : dto.ImagenPath.Trim()
        }).ToList();

        await _dbService.EjecutarTransaccionAsync(conn =>
        {
            foreach (var maceta in macetasNuevas)
            {
                conn.Insert(maceta);
            }
        });

        return new(
            true,
            $"Se importaron {macetasNuevas.Count} macetas y se crearon {catalogosCreados} registros de catálogo.",
            macetasNuevas.Count,
            catalogosCreados
        );
    }
}

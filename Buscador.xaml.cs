using Macetas.Data;
using Macetas.Models;
using System.Text;
using System.Globalization;

namespace Macetas; 

public partial class Buscador : ContentPage
{
    private DataBaseService _dbService;

    // Aquí guardaremos todas las macetas temporalmente para buscar rápido
    private List<Maceta> _todasLasMacetas;

    public Buscador()
    {
        InitializeComponent();
        _dbService = new DataBaseService();
        _todasLasMacetas = new List<Maceta>();
    }

    // Se ejecuta al entrar a la pestaña de búsqueda
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // 1. Traemos TODAS las macetas de la base de datos
        _todasLasMacetas = await _dbService.ObtenerTodosAsync<Maceta>();

        // 2. Mostramos todas al principio, antes de que el usuario busque algo
        ResultadosLista.ItemsSource = _todasLasMacetas;
        
    }

    // Este evento se dispara cada vez que escribes o borras una letra en el buscador
    private void OnBuscarTextChanged(object sender, TextChangedEventArgs e)
    {
        // 1. Obtenemos el texto, lo pasamos a minúsculas y LE QUITAMOS LOS ACENTOS
        string textoBusquedaOriginal = e.NewTextValue ?? string.Empty;
        string textoBusquedaLimpio = QuitarAcentos(textoBusquedaOriginal.ToLowerInvariant());

        if (string.IsNullOrWhiteSpace(textoBusquedaLimpio))
        {
            ResultadosLista.ItemsSource = _todasLasMacetas;
        }
        else
        {
            // 2. Filtramos comparando los nombres limpios (sin acentos) con la búsqueda limpia
            var resultadosFiltrados = _todasLasMacetas
                .Where(maceta =>
                {
                    if (maceta.Nombre == null) return false;

                    // Limpiamos también el nombre de la maceta antes de preguntar si "Contains" (contiene) el texto
                    string nombreMacetaLimpio = QuitarAcentos(maceta.Nombre.ToLowerInvariant());

                    return nombreMacetaLimpio.Contains(textoBusquedaLimpio);
                })
                .ToList();

            ResultadosLista.ItemsSource = resultadosFiltrados;
        }
    }

    private string QuitarAcentos(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return texto;

        // Normalizamos el texto (separa las letras base de sus acentos)
        var textoNormalizado = texto.Normalize(NormalizationForm.FormD);
        var constructorTexto = new StringBuilder();

        foreach (var letra in textoNormalizado)
        {
            // Si el carácter NO es un acento/marca gráfica, lo conservamos
            var categoria = CharUnicodeInfo.GetUnicodeCategory(letra);
            if (categoria != UnicodeCategory.NonSpacingMark)
            {
                constructorTexto.Append(letra);
            }
        }

        // Devolvemos el texto limpio
        return constructorTexto.ToString().Normalize(NormalizationForm.FormC);
    }

   
}
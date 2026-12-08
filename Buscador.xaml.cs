using Macetas.Data;
using Macetas.Models;
using System.Text;
using System.Globalization;

namespace Macetas;

public partial class Buscador : ContentPage
{
    private DataBaseService _dbService;
    private List<Maceta> _todasLasMacetas;

    private Maceta _macetaEnEdicion = null;

    public Buscador()
    {
        InitializeComponent();
        _dbService = new DataBaseService();
        _todasLasMacetas = new List<Maceta>();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await CargarListasPickers();

        await RecargarDatos();
    }

    private async Task CargarListasPickers()
    {
        EditColorPicker.ItemsSource = await _dbService.ObtenerTodosAsync<Colores>();
        EditDisenoPicker.ItemsSource = await _dbService.ObtenerTodosAsync<Diseño>();
        EditModeloPicker.ItemsSource = await _dbService.ObtenerTodosAsync<Modelos>();
        EditTamanoPicker.ItemsSource = await _dbService.ObtenerTodosAsync<Tamaño>();
    }

    private async Task RecargarDatos()
    {
        _todasLasMacetas = await _dbService.ObtenerTodosAsync<Maceta>();
        FiltrarLista(BarraBusqueda.Text);
    }

    private void OnBuscarTextChanged(object sender, TextChangedEventArgs e)
    {
        FiltrarLista(e.NewTextValue);
    }

    private void FiltrarLista(string textoBusquedaOriginal)
    {
        string textoBusquedaLimpio = QuitarAcentos(textoBusquedaOriginal?.ToLowerInvariant() ?? string.Empty);

        if (string.IsNullOrWhiteSpace(textoBusquedaLimpio))
        {
            ResultadosLista.ItemsSource = _todasLasMacetas;
        }
        else
        {
            var resultadosFiltrados = _todasLasMacetas
                .Where(maceta =>
                {
                    if (maceta.Nombre == null) return false;
                    string nombreMacetaLimpio = QuitarAcentos(maceta.Nombre.ToLowerInvariant());
                    return nombreMacetaLimpio.Contains(textoBusquedaLimpio);
                })
                .ToList();

            ResultadosLista.ItemsSource = resultadosFiltrados;
        }
    }

    private void OnEditarMacetaClicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        _macetaEnEdicion = boton.CommandParameter as Maceta;

        if (_macetaEnEdicion == null) return;

        EditNombreEntry.Text = _macetaEnEdicion.Nombre;
        EditStockEntry.Text = _macetaEnEdicion.Stock.ToString();
        EditPrecioEntry.Text = _macetaEnEdicion.Precio.ToString();

        var colores = EditColorPicker.ItemsSource as IEnumerable<Colores>;
        EditColorPicker.SelectedItem = colores?.FirstOrDefault(c => c.Id_Colores == _macetaEnEdicion.Colores);

        var disenos = EditDisenoPicker.ItemsSource as IEnumerable<Diseño>;
        EditDisenoPicker.SelectedItem = disenos?.FirstOrDefault(d => d.Id_Diseño == _macetaEnEdicion.Diseño);

        var modelos = EditModeloPicker.ItemsSource as IEnumerable<Modelos>;
        EditModeloPicker.SelectedItem = modelos?.FirstOrDefault(m => m.Id_Modelos == _macetaEnEdicion.Modelos);

        var tamanos = EditTamanoPicker.ItemsSource as IEnumerable<Tamaño>;
        EditTamanoPicker.SelectedItem = tamanos?.FirstOrDefault(t => t.Id_Tamaño == _macetaEnEdicion.Tamaños);

        FondoOscuroFlotante.IsVisible = true;
    }

    private async void OnGuardarEdicionClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(EditNombreEntry.Text) ||
            string.IsNullOrWhiteSpace(EditStockEntry.Text) ||
            string.IsNullOrWhiteSpace(EditPrecioEntry.Text) ||
            EditColorPicker.SelectedItem == null ||
            EditDisenoPicker.SelectedItem == null ||
            EditModeloPicker.SelectedItem == null ||
            EditTamanoPicker.SelectedItem == null)
        {
            await DisplayAlert("Aviso", "Por favor llena todos los campos.", "OK");
            return;
        }

        if (!int.TryParse(EditStockEntry.Text, out int stockValido))
        {
            await DisplayAlert("Error", "El Stock debe ser un número entero.", "OK");
            return;
        }
        if (!decimal.TryParse(EditPrecioEntry.Text, out decimal precioValido))
        {
            await DisplayAlert("Error", "El Precio debe ser válido.", "OK");
            return;
        }

        bool nombreDuplicado = _todasLasMacetas.Any(m =>
            m.Nombre.Equals(EditNombreEntry.Text, StringComparison.OrdinalIgnoreCase) &&
            m.Id_Maceta != _macetaEnEdicion.Id_Maceta);

        if (nombreDuplicado)
        {
            await DisplayAlert("Nombre Repetido", "Ya existe otra maceta con este nombre.", "OK");
            return;
        }

        var colorSel = (Colores)EditColorPicker.SelectedItem;
        var disenoSel = (Diseño)EditDisenoPicker.SelectedItem;
        var modeloSel = (Modelos)EditModeloPicker.SelectedItem;
        var tamanoSel = (Tamaño)EditTamanoPicker.SelectedItem;

        _macetaEnEdicion.Nombre = EditNombreEntry.Text;
        _macetaEnEdicion.Stock = stockValido;
        _macetaEnEdicion.Precio = precioValido;
        _macetaEnEdicion.Colores = colorSel.Id_Colores;
        _macetaEnEdicion.Diseño = disenoSel.Id_Diseño;
        _macetaEnEdicion.Modelos = modeloSel.Id_Modelos;
        _macetaEnEdicion.Tamaños = tamanoSel.Id_Tamaño;

        await _dbService.ActualizarItemAsync(_macetaEnEdicion);

        _macetaEnEdicion = null;
        FondoOscuroFlotante.IsVisible = false;

        await RecargarDatos();
        await DisplayAlert("Éxito", "Maceta actualizada.", "OK");
    }

    private void OnCancelarEdicionClicked(object sender, EventArgs e)
    {
        _macetaEnEdicion = null;
        FondoOscuroFlotante.IsVisible = false;
    }

    private async void OnEliminarMacetaClicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        var macetaSeleccionada = boton.CommandParameter as Maceta;

        if (macetaSeleccionada == null) return;

        bool confirmacion = await DisplayAlert("Confirmar", $"¿Seguro que deseas eliminar la maceta '{macetaSeleccionada.Nombre}'?", "Sí, borrar", "Cancelar");
        if (!confirmacion) return;

        if (!string.IsNullOrEmpty(macetaSeleccionada.ImagenPath) && File.Exists(macetaSeleccionada.ImagenPath))
        {
            File.Delete(macetaSeleccionada.ImagenPath);
        }

        await _dbService.BorrarItemAsync(macetaSeleccionada);
        await RecargarDatos();
    }

    private string QuitarAcentos(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return texto;

        var textoNormalizado = texto.Normalize(NormalizationForm.FormD);
        var constructorTexto = new StringBuilder();

        foreach (var letra in textoNormalizado)
        {
            var categoria = CharUnicodeInfo.GetUnicodeCategory(letra);
            if (categoria != UnicodeCategory.NonSpacingMark)
            {
                constructorTexto.Append(letra);
            }
        }

        return constructorTexto.ToString().Normalize(NormalizationForm.FormC);
    }
}

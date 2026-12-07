using Macetas.Data;
using Macetas.Models;
using System.Text;
using System.Globalization;

namespace Macetas;

public partial class Buscador : ContentPage
{
    private DataBaseService _dbService;
    private List<Maceta> _todasLasMacetas;

    // 🟢 NUEVO: Variable para saber qué maceta se está editando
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

        // 🟢 NUEVO: Cargamos los elementos de los menús desplegables para el formulario flotante
        await CargarListasPickers();

        await RecargarDatos();
    }

    // 🟢 NUEVO: Método para llenar los Pickers del formulario flotante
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

    // ======================================================================
    // 🟢 EDITAR MACETA (Mostrar formulario con datos)
    // ======================================================================
    private void OnEditarMacetaClicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        _macetaEnEdicion = boton.CommandParameter as Maceta;

        if (_macetaEnEdicion == null) return;

        // 1. Llenamos los textos con la info de la maceta seleccionada
        EditNombreEntry.Text = _macetaEnEdicion.Nombre;
        EditStockEntry.Text = _macetaEnEdicion.Stock.ToString();
        EditPrecioEntry.Text = _macetaEnEdicion.Precio.ToString();

        // 2. Buscamos y seleccionamos el elemento correcto en los Pickers
        var colores = EditColorPicker.ItemsSource as IEnumerable<Colores>;
        EditColorPicker.SelectedItem = colores?.FirstOrDefault(c => c.Id_Colores == _macetaEnEdicion.Colores);

        var disenos = EditDisenoPicker.ItemsSource as IEnumerable<Diseño>;
        EditDisenoPicker.SelectedItem = disenos?.FirstOrDefault(d => d.Id_Diseño == _macetaEnEdicion.Diseño);

        var modelos = EditModeloPicker.ItemsSource as IEnumerable<Modelos>;
        EditModeloPicker.SelectedItem = modelos?.FirstOrDefault(m => m.Id_Modelos == _macetaEnEdicion.Modelos);

        var tamanos = EditTamanoPicker.ItemsSource as IEnumerable<Tamaño>;
        EditTamanoPicker.SelectedItem = tamanos?.FirstOrDefault(t => t.Id_Tamaño == _macetaEnEdicion.Tamaños);

        // 3. Mostramos la ventana flotante
        FondoOscuroFlotante.IsVisible = true;
    }

    // ======================================================================
    // 🟢 GUARDAR EDICIÓN
    // ======================================================================
    private async void OnGuardarEdicionClicked(object sender, EventArgs e)
    {
        // 1. Validar campos vacíos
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

        // 2. Validar números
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

        // 3. Barrera Anti-Duplicados (Verifica que no exista otra maceta diferente con este mismo nombre nuevo)
        bool nombreDuplicado = _todasLasMacetas.Any(m =>
            m.Nombre.Equals(EditNombreEntry.Text, StringComparison.OrdinalIgnoreCase) &&
            m.Id_Maceta != _macetaEnEdicion.Id_Maceta);

        if (nombreDuplicado)
        {
            await DisplayAlert("Nombre Repetido", "Ya existe otra maceta con este nombre.", "OK");
            return;
        }

        // 4. Actualizamos nuestro objeto en memoria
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

        // 5. Guardamos en Base de Datos
        await _dbService.ActualizarItemAsync(_macetaEnEdicion);

        // 6. Ocultamos la ventana, limpiamos variable y recargamos
        _macetaEnEdicion = null;
        FondoOscuroFlotante.IsVisible = false;

        await RecargarDatos();
        await DisplayAlert("Éxito", "Maceta actualizada.", "OK");
    }

    // ======================================================================
    // 🟢 CANCELAR EDICIÓN
    // ======================================================================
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

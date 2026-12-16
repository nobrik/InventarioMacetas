using Macetas.Data;
using Macetas.Models;
using System.Globalization;
using System.Text;

namespace Macetas;

public partial class Buscador : ContentPage
{
    private readonly DataBaseService _dbService;
    private List<Maceta> _todasLasMacetas;

    private Maceta? _macetaEnEdicion;
    private string? _rutaImagenEdicion;
    private string? _rutaImagenOriginalAntesDeEditar;
    private bool _ajustandoStock;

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

    private void FiltrarLista(string? textoBusquedaOriginal)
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

    private async void OnSumarStockClicked(object sender, EventArgs e)
    {
        var maceta = (sender as Button)?.CommandParameter as Maceta;
        if (maceta == null) return;

        await AjustarStockAsync(maceta, 1);
    }

    private async void OnRestarStockClicked(object sender, EventArgs e)
    {
        var maceta = (sender as Button)?.CommandParameter as Maceta;
        if (maceta == null) return;

        if (maceta.Stock <= 0)
        {
            await DisplayAlertAsync("Sin stock", $"'{maceta.Nombre}' ya tiene 0 unidades disponibles.", "OK");
            return;
        }

        await AjustarStockAsync(maceta, -1);
    }

    private async Task AjustarStockAsync(Maceta maceta, int delta)
    {
        if (_ajustandoStock) return;
        _ajustandoStock = true;

        try
        {
            int nuevoStock = maceta.Stock + delta;
            if (nuevoStock < 0) nuevoStock = 0;

            maceta.Stock = nuevoStock;
            await _dbService.ActualizarItemAsync(maceta);

            await RecargarDatos();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", $"No se pudo actualizar el stock: {ex.Message}", "OK");
        }
        finally
        {
            _ajustandoStock = false;
        }
    }

    private void OnEditarMacetaClicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        _macetaEnEdicion = boton?.CommandParameter as Maceta;

        if (_macetaEnEdicion == null) return;

        EditNombreEntry.Text = _macetaEnEdicion.Nombre;
        EditStockEntry.Text = _macetaEnEdicion.Stock.ToString();
        EditPrecioEntry.Text = _macetaEnEdicion.Precio.ToString(CultureInfo.CurrentCulture);

        _rutaImagenOriginalAntesDeEditar = _macetaEnEdicion.ImagenPath;
        _rutaImagenEdicion = _macetaEnEdicion.ImagenPath;

        EditImagenPrevia.Source = !string.IsNullOrEmpty(_rutaImagenEdicion) && File.Exists(_rutaImagenEdicion)
            ? ImageSource.FromFile(_rutaImagenEdicion)
            : null;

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

    private async void OnSeleccionarImagenEdicionClicked(object sender, EventArgs e)
    {
        try
        {
            var opciones = new MediaPickerOptions
            {
                Title = "Selecciona una foto de la maceta",
                SelectionLimit = 1
            };

            var fotos = await MediaPicker.Default.PickPhotosAsync(opciones);
            var foto = fotos?.FirstOrDefault();

            if (foto != null)
            {
                string extension = Path.GetExtension(foto.FileName);
                string nombreUnico = $"maceta_{Guid.NewGuid()}{extension}";
                string rutaLocal = Path.Combine(FileSystem.AppDataDirectory, nombreUnico);

                using Stream sourceStream = await foto.OpenReadAsync();
                using FileStream localFileStream = File.OpenWrite(rutaLocal);
                await sourceStream.CopyToAsync(localFileStream);

                if (!string.IsNullOrEmpty(_rutaImagenEdicion) &&
                    _rutaImagenEdicion != _rutaImagenOriginalAntesDeEditar &&
                    File.Exists(_rutaImagenEdicion))
                {
                    File.Delete(_rutaImagenEdicion);
                }

                _rutaImagenEdicion = rutaLocal;
                EditImagenPrevia.Source = ImageSource.FromFile(rutaLocal);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", $"No se pudo cargar la imagen: {ex.Message}", "OK");
        }
    }

    private async void OnGuardarEdicionClicked(object sender, EventArgs e)
    {
        if (_macetaEnEdicion == null) return;

        if (string.IsNullOrWhiteSpace(EditNombreEntry.Text) ||
            string.IsNullOrWhiteSpace(EditStockEntry.Text) ||
            string.IsNullOrWhiteSpace(EditPrecioEntry.Text) ||
            EditColorPicker.SelectedItem == null ||
            EditDisenoPicker.SelectedItem == null ||
            EditModeloPicker.SelectedItem == null ||
            EditTamanoPicker.SelectedItem == null)
        {
            await DisplayAlertAsync("Aviso", "Por favor llena todos los campos.", "OK");
            return;
        }

        if (!int.TryParse(EditStockEntry.Text.Trim(), out int stockValido) || stockValido < 0)
        {
            await DisplayAlertAsync("Error", "El Stock debe ser un número entero válido igual o mayor a 0.", "OK");
            return;
        }

        bool precioOk = decimal.TryParse(EditPrecioEntry.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out decimal precioValido)
                     || decimal.TryParse(EditPrecioEntry.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out precioValido);

        if (!precioOk || precioValido < 0)
        {
            await DisplayAlertAsync("Error", "El Precio debe ser un número válido igual o mayor a 0.", "OK");
            return;
        }

        string nombreLimpio = EditNombreEntry.Text.Trim();

        bool nombreDuplicado = _todasLasMacetas.Any(m =>
            m.Nombre != null &&
            m.Nombre.Equals(nombreLimpio, StringComparison.OrdinalIgnoreCase) &&
            m.Id_Maceta != _macetaEnEdicion.Id_Maceta);

        if (nombreDuplicado)
        {
            await DisplayAlertAsync("Nombre Repetido", "Ya existe otra maceta con ese mismo nombre.", "OK");
            return;
        }

        if (!string.IsNullOrEmpty(_rutaImagenOriginalAntesDeEditar) &&
            _rutaImagenOriginalAntesDeEditar != _rutaImagenEdicion &&
            File.Exists(_rutaImagenOriginalAntesDeEditar))
        {
            File.Delete(_rutaImagenOriginalAntesDeEditar);
        }

        var colorSel = (Colores)EditColorPicker.SelectedItem;
        var disenoSel = (Diseño)EditDisenoPicker.SelectedItem;
        var modeloSel = (Modelos)EditModeloPicker.SelectedItem;
        var tamanoSel = (Tamaño)EditTamanoPicker.SelectedItem;

        _macetaEnEdicion.Nombre = nombreLimpio;
        _macetaEnEdicion.Stock = stockValido;
        _macetaEnEdicion.Precio = precioValido;
        _macetaEnEdicion.Colores = colorSel.Id_Colores;
        _macetaEnEdicion.Diseño = disenoSel.Id_Diseño;
        _macetaEnEdicion.Modelos = modeloSel.Id_Modelos;
        _macetaEnEdicion.Tamaños = tamanoSel.Id_Tamaño;
        _macetaEnEdicion.ImagenPath = _rutaImagenEdicion;

        await _dbService.ActualizarItemAsync(_macetaEnEdicion);

        LimpiarEstadoEdicion();
        FondoOscuroFlotante.IsVisible = false;

        await RecargarDatos();
        await DisplayAlertAsync("Éxito", "Maceta actualizada.", "OK");
    }

    private void OnCancelarEdicionClicked(object sender, EventArgs e)
    {
        if (!string.IsNullOrEmpty(_rutaImagenEdicion) &&
            _rutaImagenEdicion != _rutaImagenOriginalAntesDeEditar &&
            File.Exists(_rutaImagenEdicion))
        {
            File.Delete(_rutaImagenEdicion);
        }

        LimpiarEstadoEdicion();
        FondoOscuroFlotante.IsVisible = false;
    }

    private void LimpiarEstadoEdicion()
    {
        _rutaImagenEdicion = null;
        _rutaImagenOriginalAntesDeEditar = null;
        EditImagenPrevia.Source = null;
        _macetaEnEdicion = null;
    }

    private async void OnEliminarMacetaClicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        var macetaSeleccionada = boton?.CommandParameter as Maceta;

        if (macetaSeleccionada == null) return;

        bool confirmacion = await DisplayAlertAsync("Confirmar", $"¿Seguro que deseas eliminar la maceta '{macetaSeleccionada.Nombre}'?", "Sí, borrar", "Cancelar");
        if (!confirmacion) return;

        if (!string.IsNullOrEmpty(macetaSeleccionada.ImagenPath) && File.Exists(macetaSeleccionada.ImagenPath))
        {
            File.Delete(macetaSeleccionada.ImagenPath);
        }

        await _dbService.BorrarItemAsync(macetaSeleccionada);
        await RecargarDatos();
    }

    private string QuitarAcentos(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return string.Empty;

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

    private void OnToggleFiltrosClicked(object sender, EventArgs e)
    {
        // Aquí abriremos/cerraremos el panel de filtros en el siguiente paso
    }
}
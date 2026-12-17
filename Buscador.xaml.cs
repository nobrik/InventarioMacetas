using Macetas.Data;
using Macetas.Models.Macetas;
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
    private bool _cargandoPickers;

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
        _cargandoPickers = true;

        try
        {
            var coloresDb = await _dbService.ObtenerTodosAsync<Colores>();
            var disenosDb = await _dbService.ObtenerTodosAsync<Diseño>();
            var modelosDb = await _dbService.ObtenerTodosAsync<Modelos>();
            var tamanosDb = await _dbService.ObtenerTodosAsync<Tamaño>();

            // Pickers del modal de edición
            EditColorPicker.ItemsSource = coloresDb;
            EditDisenoPicker.ItemsSource = disenosDb;
            EditModeloPicker.ItemsSource = modelosDb;
            EditTamanoPicker.ItemsSource = tamanosDb;

            // Conserva selección actual de filtros si sigue existiendo
            int? colorPrevio = (FiltroColorPicker.SelectedItem as Colores)?.Id_Colores;
            int? tamanoPrevio = (FiltroTamanoPicker.SelectedItem as Tamaño)?.Id_Tamaño;
            int? modeloPrevio = (FiltroModeloPicker.SelectedItem as Modelos)?.Id_Modelos;
            int? disenoPrevio = (FiltroDisenoPicker.SelectedItem as Diseño)?.Id_Diseño;

            var opcionesColor = new List<Colores> { new Colores { Id_Colores = -1, Nombre = "Todos" } };
            opcionesColor.AddRange(coloresDb);

            var opcionesTamano = new List<Tamaño> { new Tamaño { Id_Tamaño = -1, Nombre = "Todos" } };
            opcionesTamano.AddRange(tamanosDb);

            var opcionesModelo = new List<Modelos> { new Modelos { Id_Modelos = -1, Nombre = "Todos" } };
            opcionesModelo.AddRange(modelosDb);

            var opcionesDiseno = new List<Diseño> { new Diseño { Id_Diseño = -1, Nombre = "Todos" } };
            opcionesDiseno.AddRange(disenosDb);

            FiltroColorPicker.ItemsSource = opcionesColor;
            FiltroTamanoPicker.ItemsSource = opcionesTamano;
            FiltroModeloPicker.ItemsSource = opcionesModelo;
            FiltroDisenoPicker.ItemsSource = opcionesDiseno;

            FiltroColorPicker.SelectedItem = opcionesColor.FirstOrDefault(c => c.Id_Colores == (colorPrevio ?? -1)) ?? opcionesColor[0];
            FiltroTamanoPicker.SelectedItem = opcionesTamano.FirstOrDefault(t => t.Id_Tamaño == (tamanoPrevio ?? -1)) ?? opcionesTamano[0];
            FiltroModeloPicker.SelectedItem = opcionesModelo.FirstOrDefault(m => m.Id_Modelos == (modeloPrevio ?? -1)) ?? opcionesModelo[0];
            FiltroDisenoPicker.SelectedItem = opcionesDiseno.FirstOrDefault(d => d.Id_Diseño == (disenoPrevio ?? -1)) ?? opcionesDiseno[0];
        }
        finally
        {
            _cargandoPickers = false;
            ActualizarIndicadorFiltros();
        }
    }

    private async Task RecargarDatos()
    {
        _todasLasMacetas = await _dbService.ObtenerTodosAsync<Maceta>();
        AplicarFiltros();
    }

    private void OnToggleFiltrosClicked(object sender, EventArgs e)
    {
        PanelFiltros.IsVisible = !PanelFiltros.IsVisible;
    }

    private void OnBuscarTextChanged(object sender, TextChangedEventArgs e)
    {
        AplicarFiltros();
    }

    private void OnFiltroCambiado(object sender, EventArgs e)
    {
        if (_cargandoPickers) return;

        ActualizarIndicadorFiltros();
        AplicarFiltros();
    }

    private void OnLimpiarFiltrosClicked(object sender, EventArgs e)
    {
        _cargandoPickers = true;

        try
        {
            if (FiltroColorPicker.ItemsSource is IList<Colores> colores && colores.Count > 0)
                FiltroColorPicker.SelectedItem = colores[0];

            if (FiltroTamanoPicker.ItemsSource is IList<Tamaño> tamanos && tamanos.Count > 0)
                FiltroTamanoPicker.SelectedItem = tamanos[0];

            if (FiltroModeloPicker.ItemsSource is IList<Modelos> modelos && modelos.Count > 0)
                FiltroModeloPicker.SelectedItem = modelos[0];

            if (FiltroDisenoPicker.ItemsSource is IList<Diseño> disenos && disenos.Count > 0)
                FiltroDisenoPicker.SelectedItem = disenos[0];
        }
        finally
        {
            _cargandoPickers = false;
        }

        ActualizarIndicadorFiltros();
        AplicarFiltros();
    }

    private int ContarFiltrosActivos()
    {
        int activos = 0;

        if (FiltroColorPicker.SelectedItem is Colores color && color.Id_Colores > 0)
            activos++;

        if (FiltroTamanoPicker.SelectedItem is Tamaño tamano && tamano.Id_Tamaño > 0)
            activos++;

        if (FiltroModeloPicker.SelectedItem is Modelos modelo && modelo.Id_Modelos > 0)
            activos++;

        if (FiltroDisenoPicker.SelectedItem is Diseño diseno && diseno.Id_Diseño > 0)
            activos++;

        return activos;
    }

    private void ActualizarIndicadorFiltros()
    {
        int activos = ContarFiltrosActivos();

        if (activos > 0)
        {
            BtnFiltros.Text = $"🎛️ Filtros ({activos})";
            BtnFiltros.BackgroundColor = Color.FromArgb("#2B0B98");
            BtnFiltros.TextColor = Colors.White;
        }
        else
        {
            BtnFiltros.Text = "🎛️ Filtros";
            BtnFiltros.BackgroundColor = Color.FromArgb("#EDE7F6");
            BtnFiltros.TextColor = Color.FromArgb("#2B0B98");
        }
    }

    private void AplicarFiltros()
    {
        string textoBusquedaLimpio = QuitarAcentos(BarraBusqueda.Text?.ToLowerInvariant() ?? string.Empty);

        int? idColor = (FiltroColorPicker.SelectedItem as Colores)?.Id_Colores;
        int? idTamano = (FiltroTamanoPicker.SelectedItem as Tamaño)?.Id_Tamaño;
        int? idModelo = (FiltroModeloPicker.SelectedItem as Modelos)?.Id_Modelos;
        int? idDiseno = (FiltroDisenoPicker.SelectedItem as Diseño)?.Id_Diseño;

        bool filtrarColor = idColor.HasValue && idColor.Value > 0;
        bool filtrarTamano = idTamano.HasValue && idTamano.Value > 0;
        bool filtrarModelo = idModelo.HasValue && idModelo.Value > 0;
        bool filtrarDiseno = idDiseno.HasValue && idDiseno.Value > 0;
        bool filtrarTexto = !string.IsNullOrWhiteSpace(textoBusquedaLimpio);

        if (!filtrarTexto && !filtrarColor && !filtrarTamano && !filtrarModelo && !filtrarDiseno)
        {
            ResultadosLista.ItemsSource = _todasLasMacetas;
            return;
        }

        var resultadosFiltrados = _todasLasMacetas
            .Where(maceta =>
            {
                if (filtrarTexto)
                {
                    if (string.IsNullOrWhiteSpace(maceta.Nombre))
                        return false;

                    string nombreMacetaLimpio = QuitarAcentos(maceta.Nombre.ToLowerInvariant());
                    if (!nombreMacetaLimpio.Contains(textoBusquedaLimpio))
                        return false;
                }

                if (filtrarColor && maceta.Colores != idColor!.Value)
                    return false;

                if (filtrarTamano && maceta.Tamaños != idTamano!.Value)
                    return false;

                if (filtrarModelo && maceta.Modelos != idModelo!.Value)
                    return false;

                if (filtrarDiseno && maceta.Diseño != idDiseno!.Value)
                    return false;

                return true;
            })
            .ToList();

        ResultadosLista.ItemsSource = resultadosFiltrados;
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
}
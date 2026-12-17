using Macetas.Data;
using Macetas.Models.Bases;
using System.Globalization;
using System.Text;

namespace Macetas;

public partial class BuscadorBases: ContentPage
{
    private readonly DataBaseService _dbService;
    private List<BaseMaceta> _todasLasBases;

    private BaseMaceta? _baseEnEdicion;
    private string? _rutaImagenEdicion;
    private string? _rutaImagenOriginalAntesDeEditar;
    private bool _ajustandoStock;
    private bool _cargandoPickers;

    public BuscadorBases()
    {
        InitializeComponent();
        _dbService = new DataBaseService();
        _todasLasBases = new List<BaseMaceta>();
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
            var coloresDb = await _dbService.ObtenerTodosAsync<ColorBase>();
            var tamanosDb = await _dbService.ObtenerTodosAsync<TamañoBase>();
            var medidasDb = await _dbService.ObtenerTodosAsync<MedidaBase>();
            var materialesDb = await _dbService.ObtenerTodosAsync<MaterialBase>();

            // Pickers del modal de edición
            EditColorPicker.ItemsSource = coloresDb;
            EditTamanoPicker.ItemsSource = tamanosDb;
            EditMedidaPicker.ItemsSource = medidasDb;
            EditMaterialPicker.ItemsSource = materialesDb;

            // Conserva selección previa de filtros si sigue existiendo
            int? colorPrevio = (FiltroColorPicker.SelectedItem as ColorBase)?.Id_ColorBase;
            int? tamanoPrevio = (FiltroTamanoPicker.SelectedItem as TamañoBase)?.Id_TamañoBase;
            int? medidaPrevio = (FiltroMedidaPicker.SelectedItem as MedidaBase)?.Id_MedidaBase;
            int? materialPrevio = (FiltroMaterialPicker.SelectedItem as MaterialBase)?.Id_MaterialBase;

            var opcionesColor = new List<ColorBase> { new ColorBase { Id_ColorBase = -1, Nombre = "Todos" } };
            opcionesColor.AddRange(coloresDb);

            var opcionesTamano = new List<TamañoBase> { new TamañoBase { Id_TamañoBase = -1, Nombre = "Todos" } };
            opcionesTamano.AddRange(tamanosDb);

            var opcionesMedida = new List<MedidaBase> { new MedidaBase { Id_MedidaBase = -1, Nombre = "Todos" } };
            opcionesMedida.AddRange(medidasDb);

            var opcionesMaterial = new List<MaterialBase> { new MaterialBase { Id_MaterialBase = -1, Nombre = "Todos" } };
            opcionesMaterial.AddRange(materialesDb);

            FiltroColorPicker.ItemsSource = opcionesColor;
            FiltroTamanoPicker.ItemsSource = opcionesTamano;
            FiltroMedidaPicker.ItemsSource = opcionesMedida;
            FiltroMaterialPicker.ItemsSource = opcionesMaterial;

            FiltroColorPicker.SelectedItem = opcionesColor.FirstOrDefault(c => c.Id_ColorBase == (colorPrevio ?? -1)) ?? opcionesColor[0];
            FiltroTamanoPicker.SelectedItem = opcionesTamano.FirstOrDefault(t => t.Id_TamañoBase == (tamanoPrevio ?? -1)) ?? opcionesTamano[0];
            FiltroMedidaPicker.SelectedItem = opcionesMedida.FirstOrDefault(m => m.Id_MedidaBase == (medidaPrevio ?? -1)) ?? opcionesMedida[0];
            FiltroMaterialPicker.SelectedItem = opcionesMaterial.FirstOrDefault(mat => mat.Id_MaterialBase == (materialPrevio ?? -1)) ?? opcionesMaterial[0];
        }
        finally
        {
            _cargandoPickers = false;
            ActualizarIndicadorFiltros();
        }
    }

    private async Task RecargarDatos()
    {
        _todasLasBases = await _dbService.ObtenerTodosAsync<BaseMaceta>();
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
            if (FiltroColorPicker.ItemsSource is IList<ColorBase> colores && colores.Count > 0)
                FiltroColorPicker.SelectedItem = colores[0];

            if (FiltroTamanoPicker.ItemsSource is IList<TamañoBase> tamanos && tamanos.Count > 0)
                FiltroTamanoPicker.SelectedItem = tamanos[0];

            if (FiltroMedidaPicker.ItemsSource is IList<MedidaBase> medidas && medidas.Count > 0)
                FiltroMedidaPicker.SelectedItem = medidas[0];

            if (FiltroMaterialPicker.ItemsSource is IList<MaterialBase> materiales && materiales.Count > 0)
                FiltroMaterialPicker.SelectedItem = materiales[0];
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

        if (FiltroColorPicker.SelectedItem is ColorBase color && color.Id_ColorBase > 0)
            activos++;

        if (FiltroTamanoPicker.SelectedItem is TamañoBase tamano && tamano.Id_TamañoBase > 0)
            activos++;

        if (FiltroMedidaPicker.SelectedItem is MedidaBase medida && medida.Id_MedidaBase > 0)
            activos++;

        if (FiltroMaterialPicker.SelectedItem is MaterialBase material && material.Id_MaterialBase > 0)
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

        int? idColor = (FiltroColorPicker.SelectedItem as ColorBase)?.Id_ColorBase;
        int? idTamano = (FiltroTamanoPicker.SelectedItem as TamañoBase)?.Id_TamañoBase;
        int? idMedida = (FiltroMedidaPicker.SelectedItem as MedidaBase)?.Id_MedidaBase;
        int? idMaterial = (FiltroMaterialPicker.SelectedItem as MaterialBase)?.Id_MaterialBase;

        bool filtrarColor = idColor.HasValue && idColor.Value > 0;
        bool filtrarTamano = idTamano.HasValue && idTamano.Value > 0;
        bool filtrarMedida = idMedida.HasValue && idMedida.Value > 0;
        bool filtrarMaterial = idMaterial.HasValue && idMaterial.Value > 0;
        bool filtrarTexto = !string.IsNullOrWhiteSpace(textoBusquedaLimpio);

        if (!filtrarTexto && !filtrarColor && !filtrarTamano && !filtrarMedida && !filtrarMaterial)
        {
            ResultadosLista.ItemsSource = _todasLasBases;
            return;
        }

        var resultadosFiltrados = _todasLasBases
            .Where(baseItem =>
            {
                if (filtrarTexto)
                {
                    if (string.IsNullOrWhiteSpace(baseItem.Nombre))
                        return false;

                    string nombreBaseLimpio = QuitarAcentos(baseItem.Nombre.ToLowerInvariant());
                    if (!nombreBaseLimpio.Contains(textoBusquedaLimpio))
                        return false;
                }

                if (filtrarColor && baseItem.Id_ColorBase != idColor!.Value)
                    return false;

                if (filtrarTamano && baseItem.Id_TamañoBase != idTamano!.Value)
                    return false;

                if (filtrarMedida && baseItem.Id_MedidaBase != idMedida!.Value)
                    return false;

                if (filtrarMaterial && baseItem.Id_MaterialBase != idMaterial!.Value)
                    return false;

                return true;
            })
            .ToList();

        ResultadosLista.ItemsSource = resultadosFiltrados;
    }

    private async void OnSumarStockClicked(object sender, EventArgs e)
    {
        var baseItem = (sender as Button)?.CommandParameter as BaseMaceta;
        if (baseItem == null) return;

        await AjustarStockAsync(baseItem, 1);
    }

    private async void OnRestarStockClicked(object sender, EventArgs e)
    {
        var baseItem = (sender as Button)?.CommandParameter as BaseMaceta;
        if (baseItem == null) return;

        if (baseItem.Stock <= 0)
        {
            await DisplayAlertAsync("Sin stock", $"'{baseItem.Nombre}' ya tiene 0 unidades disponibles.", "OK");
            return;
        }

        await AjustarStockAsync(baseItem, -1);
    }

    private async Task AjustarStockAsync(BaseMaceta baseItem, int delta)
    {
        if (_ajustandoStock) return;
        _ajustandoStock = true;

        try
        {
            int nuevoStock = baseItem.Stock + delta;
            if (nuevoStock < 0) nuevoStock = 0;

            baseItem.Stock = nuevoStock;
            await _dbService.ActualizarItemAsync(baseItem);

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

    private void OnEditarBaseClicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        _baseEnEdicion = boton?.CommandParameter as BaseMaceta;

        if (_baseEnEdicion == null) return;

        EditNombreEntry.Text = _baseEnEdicion.Nombre;
        EditStockEntry.Text = _baseEnEdicion.Stock.ToString();
        EditPrecioEntry.Text = _baseEnEdicion.Precio.ToString(CultureInfo.CurrentCulture);

        _rutaImagenOriginalAntesDeEditar = _baseEnEdicion.ImagenPathBase;
        _rutaImagenEdicion = _baseEnEdicion.ImagenPathBase;

        EditImagenPrevia.Source = !string.IsNullOrEmpty(_rutaImagenEdicion) && File.Exists(_rutaImagenEdicion)
            ? ImageSource.FromFile(_rutaImagenEdicion)
            : null;

        var colores = EditColorPicker.ItemsSource as IEnumerable<ColorBase>;
        EditColorPicker.SelectedItem = colores?.FirstOrDefault(c => c.Id_ColorBase == _baseEnEdicion.Id_ColorBase);

        var tamanos = EditTamanoPicker.ItemsSource as IEnumerable<TamañoBase>;
        EditTamanoPicker.SelectedItem = tamanos?.FirstOrDefault(t => t.Id_TamañoBase == _baseEnEdicion.Id_TamañoBase);

        var medidas = EditMedidaPicker.ItemsSource as IEnumerable<MedidaBase>;
        EditMedidaPicker.SelectedItem = medidas?.FirstOrDefault(m => m.Id_MedidaBase == _baseEnEdicion.Id_MedidaBase);

        var materiales = EditMaterialPicker.ItemsSource as IEnumerable<MaterialBase>;
        EditMaterialPicker.SelectedItem = materiales?.FirstOrDefault(mat => mat.Id_MaterialBase == _baseEnEdicion.Id_MaterialBase);

        FondoOscuroFlotante.IsVisible = true;
    }

    private async void OnSeleccionarImagenEdicionClicked(object sender, EventArgs e)
    {
        try
        {
            var opciones = new MediaPickerOptions
            {
                Title = "Selecciona una foto de la base",
                SelectionLimit = 1
            };

            var fotos = await MediaPicker.Default.PickPhotosAsync(opciones);
            var foto = fotos?.FirstOrDefault();

            if (foto != null)
            {
                string extension = Path.GetExtension(foto.FileName);
                string nombreUnico = $"base_{Guid.NewGuid()}{extension}";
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
        if (_baseEnEdicion == null) return;

        if (string.IsNullOrWhiteSpace(EditNombreEntry.Text) ||
            string.IsNullOrWhiteSpace(EditStockEntry.Text) ||
            string.IsNullOrWhiteSpace(EditPrecioEntry.Text) ||
            EditColorPicker.SelectedItem == null ||
            EditTamanoPicker.SelectedItem == null ||
            EditMedidaPicker.SelectedItem == null ||
            EditMaterialPicker.SelectedItem == null)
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
        var colorSel = (ColorBase)EditColorPicker.SelectedItem;
        var tamanoSel = (TamañoBase)EditTamanoPicker.SelectedItem;
        var medidaSel = (MedidaBase)EditMedidaPicker.SelectedItem;
        var materialSel = (MaterialBase)EditMaterialPicker.SelectedItem;

        bool duplicada = _todasLasBases.Any(b =>
            !string.IsNullOrWhiteSpace(b.Nombre) &&
            b.Nombre.Equals(nombreLimpio, StringComparison.OrdinalIgnoreCase) &&
            b.Id_MedidaBase == medidaSel.Id_MedidaBase &&
            b.Id_MaterialBase == materialSel.Id_MaterialBase &&
            b.Id_Base != _baseEnEdicion.Id_Base);

        if (duplicada)
        {
            await DisplayAlertAsync("Duplicado", "Ya existe otra base con ese mismo nombre, medida y material.", "OK");
            return;
        }

        if (!string.IsNullOrEmpty(_rutaImagenOriginalAntesDeEditar) &&
            _rutaImagenOriginalAntesDeEditar != _rutaImagenEdicion &&
            File.Exists(_rutaImagenOriginalAntesDeEditar))
        {
            File.Delete(_rutaImagenOriginalAntesDeEditar);
        }

        _baseEnEdicion.Nombre = nombreLimpio;
        _baseEnEdicion.Stock = stockValido;
        _baseEnEdicion.Precio = precioValido;
        _baseEnEdicion.Id_ColorBase = colorSel.Id_ColorBase;
        _baseEnEdicion.Id_TamañoBase = tamanoSel.Id_TamañoBase;
        _baseEnEdicion.Id_MedidaBase = medidaSel.Id_MedidaBase;
        _baseEnEdicion.Id_MaterialBase = materialSel.Id_MaterialBase;
        _baseEnEdicion.ImagenPathBase = _rutaImagenEdicion;

        await _dbService.ActualizarItemAsync(_baseEnEdicion);

        LimpiarEstadoEdicion();
        FondoOscuroFlotante.IsVisible = false;

        await RecargarDatos();
        await DisplayAlertAsync("Éxito", "Base actualizada.", "OK");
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
        _baseEnEdicion = null;
    }

    private async void OnEliminarBaseClicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        var baseSeleccionada = boton?.CommandParameter as BaseMaceta;

        if (baseSeleccionada == null) return;

        bool confirmacion = await DisplayAlertAsync("Confirmar", $"¿Seguro que deseas eliminar la base '{baseSeleccionada.Nombre}'?", "Sí, borrar", "Cancelar");
        if (!confirmacion) return;

        if (!string.IsNullOrEmpty(baseSeleccionada.ImagenPathBase) && File.Exists(baseSeleccionada.ImagenPathBase))
        {
            File.Delete(baseSeleccionada.ImagenPathBase);
        }

        await _dbService.BorrarItemAsync(baseSeleccionada);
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
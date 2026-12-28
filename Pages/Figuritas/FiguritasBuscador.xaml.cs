using Macetas.Data;
using Macetas.Models.Figuritas;
using System.Globalization;
using System.Text;

namespace Macetas;

public partial class FiguritasBuscador : ContentPage
{
    private readonly DataBaseService _dbService;
    private List<Figuritas> _todasLasFiguritas;

    private Figuritas? _figuritaEnEdicion;
    private string? _rutaImagenEdicion;
    private string? _rutaImagenOriginalAntesDeEditar;
    private bool _ajustandoStock;
    private bool _cargandoPickers;

    public FiguritasBuscador()
    {
        InitializeComponent();
        _dbService = new DataBaseService();
        _todasLasFiguritas = new List<Figuritas>();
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
            var materialesDb = await _dbService.ObtenerTodosAsync<FiguritasMaterial>();
            var disenosDb = await _dbService.ObtenerTodosAsync<FiguritasDiseño>();

            EditMaterialPicker.ItemsSource = materialesDb;
            EditDisenoPicker.ItemsSource = disenosDb;

            int? materialPrevio = (FiltroMaterialPicker.SelectedItem as FiguritasMaterial)?.Id_Material;
            int? disenoPrevio = (FiltroDisenoPicker.SelectedItem as FiguritasDiseño)?.Id_Diseño;

            var opcionesMaterial = new List<FiguritasMaterial> { new FiguritasMaterial { Id_Material = -1, Nombre = "Todos" } };
            opcionesMaterial.AddRange(materialesDb);

            var opcionesDiseno = new List<FiguritasDiseño> { new FiguritasDiseño { Id_Diseño = -1, Nombre = "Todos" } };
            opcionesDiseno.AddRange(disenosDb);

            FiltroMaterialPicker.ItemsSource = opcionesMaterial;
            FiltroDisenoPicker.ItemsSource = opcionesDiseno;

            FiltroMaterialPicker.SelectedItem = opcionesMaterial.FirstOrDefault(m => m.Id_Material == (materialPrevio ?? -1)) ?? opcionesMaterial[0];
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
        _todasLasFiguritas = await _dbService.ObtenerTodosAsync<Figuritas>();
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
            if (FiltroMaterialPicker.ItemsSource is IList<FiguritasMaterial> materiales && materiales.Count > 0)
                FiltroMaterialPicker.SelectedItem = materiales[0];

            if (FiltroDisenoPicker.ItemsSource is IList<FiguritasDiseño> disenos && disenos.Count > 0)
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

        if (FiltroMaterialPicker.SelectedItem is FiguritasMaterial material && material.Id_Material > 0)
            activos++;

        if (FiltroDisenoPicker.SelectedItem is FiguritasDiseño diseno && diseno.Id_Diseño > 0)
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

        int? idMaterial = (FiltroMaterialPicker.SelectedItem as FiguritasMaterial)?.Id_Material;
        int? idDiseno = (FiltroDisenoPicker.SelectedItem as FiguritasDiseño)?.Id_Diseño;

        bool filtrarMaterial = idMaterial.HasValue && idMaterial.Value > 0;
        bool filtrarDiseno = idDiseno.HasValue && idDiseno.Value > 0;
        bool filtrarTexto = !string.IsNullOrWhiteSpace(textoBusquedaLimpio);

        if (!filtrarTexto && !filtrarMaterial && !filtrarDiseno)
        {
            ResultadosLista.ItemsSource = _todasLasFiguritas;
            return;
        }

        var resultadosFiltrados = _todasLasFiguritas
            .Where(figurita =>
            {
                if (filtrarTexto)
                {
                    if (string.IsNullOrWhiteSpace(figurita.Nombre))
                        return false;

                    string nombreLimpio = QuitarAcentos(figurita.Nombre.ToLowerInvariant());
                    if (!nombreLimpio.Contains(textoBusquedaLimpio))
                        return false;
                }

                if (filtrarMaterial && figurita.Id_Material != idMaterial!.Value)
                    return false;

                if (filtrarDiseno && figurita.Id_Diseño != idDiseno!.Value)
                    return false;

                return true;
            })
            .ToList();

        ResultadosLista.ItemsSource = resultadosFiltrados;
    }

    private async void OnSumarStockClicked(object sender, EventArgs e)
    {
        var figurita = (sender as Button)?.CommandParameter as Figuritas;
        if (figurita == null) return;

        await AjustarStockAsync(figurita, 1);
    }

    private async void OnRestarStockClicked(object sender, EventArgs e)
    {
        var figurita = (sender as Button)?.CommandParameter as Figuritas;
        if (figurita == null) return;

        if (figurita.Stock <= 0)
        {
            await DisplayAlertAsync("Sin stock", $"'{figurita.Nombre}' ya tiene 0 unidades disponibles.", "OK");
            return;
        }

        await AjustarStockAsync(figurita, -1);
    }

    private async Task AjustarStockAsync(Figuritas figurita, int delta)
    {
        if (_ajustandoStock) return;
        _ajustandoStock = true;

        try
        {
            int nuevoStock = figurita.Stock + delta;
            if (nuevoStock < 0) nuevoStock = 0;

            figurita.Stock = nuevoStock;
            await _dbService.ActualizarItemAsync(figurita);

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

    private void OnEditarFiguritaClicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        _figuritaEnEdicion = boton?.CommandParameter as Figuritas;

        if (_figuritaEnEdicion == null) return;

        EditNombreEntry.Text = _figuritaEnEdicion.Nombre;
        EditStockEntry.Text = _figuritaEnEdicion.Stock.ToString();
        EditPrecioEntry.Text = _figuritaEnEdicion.Precio.ToString(CultureInfo.CurrentCulture);

        _rutaImagenOriginalAntesDeEditar = _figuritaEnEdicion.ImagenPathBase;
        _rutaImagenEdicion = _figuritaEnEdicion.ImagenPathBase;

        EditImagenPrevia.Source = !string.IsNullOrEmpty(_rutaImagenEdicion) && File.Exists(_rutaImagenEdicion)
            ? ImageSource.FromFile(_rutaImagenEdicion)
            : null;

        var materiales = EditMaterialPicker.ItemsSource as IEnumerable<FiguritasMaterial>;
        EditMaterialPicker.SelectedItem = materiales?.FirstOrDefault(m => m.Id_Material == _figuritaEnEdicion.Id_Material);

        var disenos = EditDisenoPicker.ItemsSource as IEnumerable<FiguritasDiseño>;
        EditDisenoPicker.SelectedItem = disenos?.FirstOrDefault(d => d.Id_Diseño == _figuritaEnEdicion.Id_Diseño);

        FondoOscuroFlotante.IsVisible = true;
    }

    private async void OnSeleccionarImagenEdicionClicked(object sender, EventArgs e)
    {
        try
        {
            var opciones = new MediaPickerOptions
            {
                Title = "Selecciona una foto de la figurita",
                SelectionLimit = 1
            };

            var fotos = await MediaPicker.Default.PickPhotosAsync(opciones);
            var foto = fotos?.FirstOrDefault();

            if (foto != null)
            {
                string extension = Path.GetExtension(foto.FileName);
                string nombreUnico = $"figurita_{Guid.NewGuid()}{extension}";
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
        if (_figuritaEnEdicion == null) return;

        if (string.IsNullOrWhiteSpace(EditNombreEntry.Text) ||
            string.IsNullOrWhiteSpace(EditStockEntry.Text) ||
            string.IsNullOrWhiteSpace(EditPrecioEntry.Text) ||
            EditMaterialPicker.SelectedItem == null ||
            EditDisenoPicker.SelectedItem == null)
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
        var materialSel = (FiguritasMaterial)EditMaterialPicker.SelectedItem;
        var disenoSel = (FiguritasDiseño)EditDisenoPicker.SelectedItem;

        bool duplicada = _todasLasFiguritas.Any(f =>
            !string.IsNullOrWhiteSpace(f.Nombre) &&
            f.Nombre.Equals(nombreLimpio, StringComparison.OrdinalIgnoreCase) &&
            f.Id_Material == materialSel.Id_Material &&
            f.Id_Diseño == disenoSel.Id_Diseño &&
            f.Id_Figurita != _figuritaEnEdicion.Id_Figurita);

        if (duplicada)
        {
            await DisplayAlertAsync("Duplicado", "Ya existe otra figurita con ese mismo nombre, material y diseño.", "OK");
            return;
        }

        if (!string.IsNullOrEmpty(_rutaImagenOriginalAntesDeEditar) &&
            _rutaImagenOriginalAntesDeEditar != _rutaImagenEdicion &&
            File.Exists(_rutaImagenOriginalAntesDeEditar))
        {
            File.Delete(_rutaImagenOriginalAntesDeEditar);
        }

        _figuritaEnEdicion.Nombre = nombreLimpio.Length > 100 ? nombreLimpio[..100] : nombreLimpio;
        _figuritaEnEdicion.Stock = stockValido;
        _figuritaEnEdicion.Precio = precioValido;
        _figuritaEnEdicion.Id_Material = materialSel.Id_Material;
        _figuritaEnEdicion.Id_Diseño = disenoSel.Id_Diseño;
        _figuritaEnEdicion.ImagenPathBase = _rutaImagenEdicion;

        await _dbService.ActualizarItemAsync(_figuritaEnEdicion);

        LimpiarEstadoEdicion();
        FondoOscuroFlotante.IsVisible = false;

        await RecargarDatos();
        await DisplayAlertAsync("Éxito", "Figurita actualizada.", "OK");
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
        _figuritaEnEdicion = null;
    }

    private async void OnEliminarFiguritaClicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        var figuritaSeleccionada = boton?.CommandParameter as Figuritas;

        if (figuritaSeleccionada == null) return;

        bool confirmacion = await DisplayAlertAsync("Confirmar", $"¿Seguro que deseas eliminar la figurita '{figuritaSeleccionada.Nombre}'?", "Sí, borrar", "Cancelar");
        if (!confirmacion) return;

        if (!string.IsNullOrEmpty(figuritaSeleccionada.ImagenPathBase) && File.Exists(figuritaSeleccionada.ImagenPathBase))
        {
            File.Delete(figuritaSeleccionada.ImagenPathBase);
        }

        await _dbService.BorrarItemAsync(figuritaSeleccionada);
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
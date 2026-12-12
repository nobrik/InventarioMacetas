using Macetas.Data;
using Macetas.Models;
using Macetas.Services;

namespace Macetas;


public partial class MainPage : ContentPage
{
    private DataBaseService _dbService;
    private Maceta _macetaEnEdicion = null;

    private string _rutaImagenTemporal = null;

    public MainPage(MacetaImportService MacetaImportService) 
    {
        InitializeComponent();
        _dbService = new DataBaseService();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarDatos();
    }

    private async Task CargarDatos()
    {
        ColorPicker.ItemsSource = await _dbService.ObtenerTodosAsync<Colores>();
        DisenoPicker.ItemsSource = await _dbService.ObtenerTodosAsync<Diseño>();
        ModeloPicker.ItemsSource = await _dbService.ObtenerTodosAsync<Modelos>();
        TamanoPicker.ItemsSource = await _dbService.ObtenerTodosAsync<Tamaño>();

        MacetasLista.ItemsSource = await _dbService.ObtenerTodosAsync<Maceta>();
    }

    private async void OnSeleccionarImagenClicked(object sender, EventArgs e)
    {
        try
        {
            var foto = await MediaPicker.Default.PickPhotoAsync();

            if (foto != null)
            {
                string extension = Path.GetExtension(foto.FileName);
                string nombreUnico = $"maceta_{Guid.NewGuid()}{extension}";

                string rutaLocal = Path.Combine(FileSystem.AppDataDirectory, nombreUnico);

                using Stream sourceStream = await foto.OpenReadAsync();
                using FileStream localFileStream = File.OpenWrite(rutaLocal);
                await sourceStream.CopyToAsync(localFileStream);

                _rutaImagenTemporal = rutaLocal;

                ImagenPrevia.Source = ImageSource.FromFile(rutaLocal);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo cargar la imagen: {ex.Message}", "OK");
        }
    }

    private async void OnGuardarMacetaClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NombreEntry.Text) ||
            string.IsNullOrWhiteSpace(StockEntry.Text) ||
            string.IsNullOrWhiteSpace(PrecioEntry.Text) ||
            ColorPicker.SelectedItem == null ||
            DisenoPicker.SelectedItem == null ||
            ModeloPicker.SelectedItem == null ||
            TamanoPicker.SelectedItem == null)
        {
            await DisplayAlert("Aviso", "Por favor llena todos los campos y selecciona las características.", "OK");
            return;
        }

        if (!int.TryParse(StockEntry.Text, out int stockValido))
        {
            await DisplayAlert("Error", "El Stock debe ser un número entero válido.", "OK");
            return;
        }

        if (!decimal.TryParse(PrecioEntry.Text, out decimal precioValido))
        {
            await DisplayAlert("Error", "El Precio debe ser un número válido.", "OK");
            return;
        }

        var colorSel = (Colores)ColorPicker.SelectedItem;
        var disenoSel = (Diseño)DisenoPicker.SelectedItem;
        var modeloSel = (Modelos)ModeloPicker.SelectedItem;
        var tamanoSel = (Tamaño)TamanoPicker.SelectedItem;

        var macetasActuales = await _dbService.ObtenerTodosAsync<Maceta>();
        bool nombreDuplicado = false;

        if (_macetaEnEdicion == null)
        {
            nombreDuplicado = macetasActuales.Any(m => m.Nombre.Equals(NombreEntry.Text, StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            nombreDuplicado = macetasActuales.Any(m =>
                m.Nombre.Equals(NombreEntry.Text, StringComparison.OrdinalIgnoreCase) &&
                m.Id_Maceta != _macetaEnEdicion.Id_Maceta);
        }

        if (nombreDuplicado)
        {
            await DisplayAlert("Nombre Repetido", "Ya tienes una maceta registrada con ese mismo nombre. Intenta con uno distinto.", "Entendido");
            return;
        }

        if (_macetaEnEdicion == null)
        {
            var nuevaMaceta = new Maceta
            {
                Nombre = NombreEntry.Text,
                Stock = stockValido,
                Precio = precioValido,
                Colores = colorSel.Id_Colores,
                Diseño = disenoSel.Id_Diseño,
                Modelos = modeloSel.Id_Modelos,
                Tamaños = tamanoSel.Id_Tamaño,
                ImagenPath = _rutaImagenTemporal 
            };

            await _dbService.AgregarItemAsync(nuevaMaceta);
            await DisplayAlert("¡Éxito!", "Maceta agregada al inventario.", "OK");
        }
        else
        {
            _macetaEnEdicion.Nombre = NombreEntry.Text;
            _macetaEnEdicion.Stock = stockValido;
            _macetaEnEdicion.Precio = precioValido;
            _macetaEnEdicion.Colores = colorSel.Id_Colores;
            _macetaEnEdicion.Diseño = disenoSel.Id_Diseño;
            _macetaEnEdicion.Modelos = modeloSel.Id_Modelos;
            _macetaEnEdicion.Tamaños = tamanoSel.Id_Tamaño;
            _macetaEnEdicion.ImagenPath = _rutaImagenTemporal;

            await _dbService.ActualizarItemAsync(_macetaEnEdicion);
            await DisplayAlert("¡Éxito!", "Maceta actualizada correctamente.", "OK");

            _macetaEnEdicion = null;
            BtnGuardar.Text = "Guardar Maceta";
        }

        NombreEntry.Text = string.Empty;
        StockEntry.Text = string.Empty;
        PrecioEntry.Text = string.Empty;
        ColorPicker.SelectedItem = null;
        DisenoPicker.SelectedItem = null;
        ModeloPicker.SelectedItem = null;
        TamanoPicker.SelectedItem = null;

        _rutaImagenTemporal = null;
        ImagenPrevia.Source = null;

        await CargarDatos();
    }

    private async void OnEliminarMacetaClicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        var macetaSeleccionada = boton.CommandParameter as Maceta;

        bool confirmacion = await DisplayAlert("Confirmar", $"¿Seguro que deseas eliminar la maceta '{macetaSeleccionada.Nombre}'?", "Sí, borrar", "Cancelar");
        if (!confirmacion) return;

        if (!string.IsNullOrEmpty(macetaSeleccionada.ImagenPath) && File.Exists(macetaSeleccionada.ImagenPath))
        {
            File.Delete(macetaSeleccionada.ImagenPath);
        }

        await _dbService.BorrarItemAsync(macetaSeleccionada);
        await CargarDatos();
    }

    private void OnEditarMacetaClicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        _macetaEnEdicion = boton.CommandParameter as Maceta;

        NombreEntry.Text = _macetaEnEdicion.Nombre;
        StockEntry.Text = _macetaEnEdicion.Stock.ToString();
        PrecioEntry.Text = _macetaEnEdicion.Precio.ToString();

        var colores = ColorPicker.ItemsSource as IEnumerable<Colores>;
        ColorPicker.SelectedItem = colores?.FirstOrDefault(c => c.Id_Colores == _macetaEnEdicion.Colores);

        var disenos = DisenoPicker.ItemsSource as IEnumerable<Diseño>;
        DisenoPicker.SelectedItem = disenos?.FirstOrDefault(d => d.Id_Diseño == _macetaEnEdicion.Diseño);

        var modelos = ModeloPicker.ItemsSource as IEnumerable<Modelos>;
        ModeloPicker.SelectedItem = modelos?.FirstOrDefault(m => m.Id_Modelos == _macetaEnEdicion.Modelos);

        var tamanos = TamanoPicker.ItemsSource as IEnumerable<Tamaño>;
        TamanoPicker.SelectedItem = tamanos?.FirstOrDefault(t => t.Id_Tamaño == _macetaEnEdicion.Tamaños);

        _rutaImagenTemporal = _macetaEnEdicion.ImagenPath;
        if (!string.IsNullOrEmpty(_rutaImagenTemporal) && File.Exists(_rutaImagenTemporal))
        {
            ImagenPrevia.Source = ImageSource.FromFile(_rutaImagenTemporal);
        }
        else
        {
            ImagenPrevia.Source = null; 
        }

        BtnGuardar.Text = "Actualizar Maceta";
    }
}
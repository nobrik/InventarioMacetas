using Macetas.Models;
using Macetas.Data;

namespace Macetas;

public partial class MainPage : ContentPage
{
    private DataBaseService _dbService;
    private Maceta _macetaEnEdicion = null;

    public MainPage()
    {
        InitializeComponent();
        _dbService = new DataBaseService();
    }

    // Se ejecuta al entrar a la pantalla
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarDatos();
    }

    // Llena los menús desplegables y la lista de inventario
    private async Task CargarDatos()
    {
        ColorPicker.ItemsSource = await _dbService.ObtenerTodosAsync<Colores>();
        DisenoPicker.ItemsSource = await _dbService.ObtenerTodosAsync<Diseño>();
        ModeloPicker.ItemsSource = await _dbService.ObtenerTodosAsync<Modelos>();
        TamanoPicker.ItemsSource = await _dbService.ObtenerTodosAsync<Tamaño>();

        // Cargamos las macetas guardadas
        MacetasLista.ItemsSource = await _dbService.ObtenerTodosAsync<Maceta>();
    }

    // Evento al presionar "Guardar Maceta"
    private async void OnGuardarMacetaClicked(object sender, EventArgs e)
    {
        // 1. Validar que no falten textos ni selecciones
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

        // 2. Validar que Stock y Precio sean números correctos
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

        // 3. Extraer los objetos seleccionados de los Pickers
        var colorSel = (Colores)ColorPicker.SelectedItem;
        var disenoSel = (Diseño)DisenoPicker.SelectedItem;
        var modeloSel = (Modelos)ModeloPicker.SelectedItem;
        var tamanoSel = (Tamaño)TamanoPicker.SelectedItem;

        // ======================================================================
        // 🛡️ BARRERA ANTI-DUPLICADOS
        // ======================================================================
        var macetasActuales = await _dbService.ObtenerTodosAsync<Maceta>();
        bool nombreDuplicado = false;

        if (_macetaEnEdicion == null)
        {
            // MODO CREAR: Buscamos si ALGUNA maceta tiene el mismo nombre
            nombreDuplicado = macetasActuales.Any(m => m.Nombre.Equals(NombreEntry.Text, StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            // MODO EDITAR: Buscamos si otra maceta (que NO sea la que estoy editando) tiene ese nombre
            nombreDuplicado = macetasActuales.Any(m =>
                m.Nombre.Equals(NombreEntry.Text, StringComparison.OrdinalIgnoreCase) &&
                m.Id_Maceta != _macetaEnEdicion.Id_Maceta); // Asegúrate de que tu modelo Maceta use "Id" como llave primaria
        }

        if (nombreDuplicado)
        {
            await DisplayAlert("Nombre Repetido", "Ya tienes una maceta registrada con ese mismo nombre. Intenta con uno distinto.", "Entendido");
            return; // Detiene el guardado
        }
        // ======================================================================

        // 4. MODO CREAR O ACTUALIZAR
        if (_macetaEnEdicion == null)
        {
            // MODO CREAR: No estábamos editando nada, así que hacemos un objeto nuevo
            var nuevaMaceta = new Maceta
            {
                Nombre = NombreEntry.Text,
                Stock = stockValido,
                Precio = precioValido,
                Colores = colorSel.Id_Colores,
                Diseño = disenoSel.Id_Diseño,
                Modelos = modeloSel.Id_Modelos,
                Tamaños = tamanoSel.Id_Tamaño
            };

            // AQUÍ usamos Agregar
            await _dbService.AgregarItemAsync(nuevaMaceta);
            await DisplayAlert("¡Éxito!", "Maceta agregada al inventario.", "OK");
        }
        else
        {
            // MODO ACTUALIZAR: Tomamos el objeto que ya existía y le cambiamos los valores
            _macetaEnEdicion.Nombre = NombreEntry.Text;
            _macetaEnEdicion.Stock = stockValido;
            _macetaEnEdicion.Precio = precioValido;
            _macetaEnEdicion.Colores = colorSel.Id_Colores;
            _macetaEnEdicion.Diseño = disenoSel.Id_Diseño;
            _macetaEnEdicion.Modelos = modeloSel.Id_Modelos;
            _macetaEnEdicion.Tamaños = tamanoSel.Id_Tamaño;

            // AQUÍ usamos Actualizar (SQLite usa el ID interno para reemplazar el viejo)
            await _dbService.ActualizarItemAsync(_macetaEnEdicion);
            await DisplayAlert("¡Éxito!", "Maceta actualizada correctamente.", "OK");

            // Soltamos la maceta de la memoria y regresamos el botón a la normalidad
            _macetaEnEdicion = null;
            BtnGuardar.Text = "Guardar Maceta";
        }

        // 5. Limpiar el formulario
        NombreEntry.Text = string.Empty;
        StockEntry.Text = string.Empty;
        PrecioEntry.Text = string.Empty;

        ColorPicker.SelectedItem = null;
        DisenoPicker.SelectedItem = null;
        ModeloPicker.SelectedItem = null;
        TamanoPicker.SelectedItem = null;

        // 6. Refrescar la lista inferior
        await CargarDatos();
    }


    // --- EVENTO PARA BORRAR ---
    private async void OnEliminarMacetaClicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        var macetaSeleccionada = boton.CommandParameter as Maceta;

        bool confirmacion = await DisplayAlert("Confirmar", $"¿Seguro que deseas eliminar la maceta '{macetaSeleccionada.Nombre}'?", "Sí, borrar", "Cancelar");
        if (!confirmacion) return;

        await _dbService.BorrarItemAsync(macetaSeleccionada);
        await CargarDatos(); // Recargamos la lista
    }


    // --- EVENTO PARA EDITAR (Sube los datos al formulario) ---
    private void OnEditarMacetaClicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        _macetaEnEdicion = boton.CommandParameter as Maceta;

        // 1. Llenamos los textos
        NombreEntry.Text = _macetaEnEdicion.Nombre;
        StockEntry.Text = _macetaEnEdicion.Stock.ToString();
        PrecioEntry.Text = _macetaEnEdicion.Precio.ToString();

        // 2. Buscamos en los Pickers el elemento que coincida con el ID guardado
        var colores = ColorPicker.ItemsSource as IEnumerable<Colores>;
        ColorPicker.SelectedItem = colores?.FirstOrDefault(c => c.Id_Colores == _macetaEnEdicion.Colores);

        var disenos = DisenoPicker.ItemsSource as IEnumerable<Diseño>;
        DisenoPicker.SelectedItem = disenos?.FirstOrDefault(d => d.Id_Diseño == _macetaEnEdicion.Diseño);

        var modelos = ModeloPicker.ItemsSource as IEnumerable<Modelos>;
        ModeloPicker.SelectedItem = modelos?.FirstOrDefault(m => m.Id_Modelos == _macetaEnEdicion.Modelos);

        var tamanos = TamanoPicker.ItemsSource as IEnumerable<Tamaño>;
        TamanoPicker.SelectedItem = tamanos?.FirstOrDefault(t => t.Id_Tamaño == _macetaEnEdicion.Tamaños);

        // 3. Cambiamos el texto del botón principal
        BtnGuardar.Text = "Actualizar Maceta";
    }
}
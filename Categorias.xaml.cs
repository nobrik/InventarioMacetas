using Macetas.Models;
using Macetas.Data;


namespace Macetas;

public partial class Categorias : ContentPage
{
    private DataBaseService _dbService;

    public Categorias()
    {
        InitializeComponent();
        _dbService = new DataBaseService();
    }

    // Este evento se dispara cada vez que el usuario cambia la opción en el Picker (ej. pasa de Color a Tamaño)
    private async void OnTipoSeleccionado(object sender, EventArgs e)
    {
        await CargarLista();
    }

    // El evento del botón Guardar
    private async void OnGuardarClicked(object sender, EventArgs e)
    {
        // Validaciones básicas
        if (TipoPicker.SelectedIndex == -1)
        {
            await DisplayAlert("Aviso", "Selecciona una característica primero (Color, Diseño, etc.).", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(NombreEntry.Text))
        {
            await DisplayAlert("Aviso", "El nombre no puede estar vacío.", "OK");
            return;
        }

        string nombre = NombreEntry.Text;
        string seleccion = TipoPicker.SelectedItem.ToString();

        // Dependiendo de lo que eligió, verificamos duplicados y creamos el objeto correcto
        switch (seleccion)
        {
            case "Color":
                // 1. Descargamos los colores actuales
                var coloresActuales = await _dbService.ObtenerTodosAsync<Colores>();
                // 2. Revisamos si ya existe uno igual
                if (coloresActuales.Any(c => c.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)))
                {
                    await DisplayAlert("Duplicado", "Ya existe un Color con ese nombre.", "Entendido");
                    return; // Detenemos el proceso
                }
                // 3. Si no existe, lo guardamos
                await _dbService.AgregarItemAsync(new Colores { Nombre = nombre });
                break;

            case "Diseño":
                var disenosActuales = await _dbService.ObtenerTodosAsync<Diseño>();
                if (disenosActuales.Any(d => d.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)))
                {
                    await DisplayAlert("Duplicado", "Ya existe un Diseño con ese nombre.", "Entendido");
                    return;
                }
                await _dbService.AgregarItemAsync(new Diseño { Nombre = nombre });
                break;

            case "Modelo":
                var modelosActuales = await _dbService.ObtenerTodosAsync<Modelos>();
                if (modelosActuales.Any(m => m.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)))
                {
                    await DisplayAlert("Duplicado", "Ya existe un Modelo con ese nombre.", "Entendido");
                    return;
                }
                await _dbService.AgregarItemAsync(new Modelos { Nombre = nombre });
                break;

            case "Tamaño":
                var tamanosActuales = await _dbService.ObtenerTodosAsync<Tamaño>();
                if (tamanosActuales.Any(t => t.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)))
                {
                    await DisplayAlert("Duplicado", "Ya existe un Tamaño con ese nombre.", "Entendido");
                    return;
                }
                await _dbService.AgregarItemAsync(new Tamaño { Nombre = nombre });
                break;
        }

        // Limpiamos y recargamos
        NombreEntry.Text = string.Empty;
        await CargarLista(); 
        await DisplayAlert("¡Éxito!", $"{seleccion} guardado correctamente.", "Genial");
    }

    // Método para cargar la lista inferior dependiendo de la tabla elegida
    private async Task CargarLista()
    {
        if (TipoPicker.SelectedIndex == -1) return;

        string seleccion = TipoPicker.SelectedItem.ToString();
        ListaTituloLabel.Text = $"Lista de {seleccion}s:";

        
        switch (seleccion)
        {
            case "Color":
                ElementosLista.ItemsSource = await _dbService.ObtenerTodosAsync<Colores>();
                break;
            case "Diseño":
                ElementosLista.ItemsSource = await _dbService.ObtenerTodosAsync<Diseño>();
                break;
            case "Modelo":
                ElementosLista.ItemsSource = await _dbService.ObtenerTodosAsync<Modelos>();
                break;
            case "Tamaño":
                ElementosLista.ItemsSource = await _dbService.ObtenerTodosAsync<Tamaño>();
                break;
        }
    }

    // --- EVENTO PARA BORRAR ---
    private async void OnEliminarClicked(object sender, EventArgs e)
    {
        // 1. Obtenemos qué botón se presionó y qué objeto tiene atado
        var boton = sender as Button;
        var itemSeleccionado = boton.CommandParameter;

        // 2. Pedimos confirmación al usuario
        bool confirmacion = await DisplayAlert("Confirmar", "¿Seguro que deseas eliminar esta característica?", "Sí, borrar", "Cancelar");
        if (!confirmacion) return;

        // 3. Borramos de la base de datos usando nuestro método genérico
        string seleccion = TipoPicker.SelectedItem.ToString();

        switch (seleccion)
        {
            case "Color":
                await _dbService.BorrarItemAsync((Colores)itemSeleccionado);
                break;
            case "Diseño":
                await _dbService.BorrarItemAsync((Diseño)itemSeleccionado);
                break;
            case "Modelo":
                await _dbService.BorrarItemAsync((Modelos)itemSeleccionado);
                break;
            case "Tamaño":
                await _dbService.BorrarItemAsync((Tamaño)itemSeleccionado);
                break;
        }

        // 4. Recargamos la lista
        await CargarLista();
    }

    // --- EVENTO PARA EDITAR ---
    private async void OnEditarClicked(object sender, EventArgs e)
    {
        var boton = sender as Button;
        var itemSeleccionado = boton.CommandParameter;

        // 1. Sacamos el nombre actual para mostrarlo en la ventanita
        string nombreActual = "";
        if (itemSeleccionado is Colores c) nombreActual = c.Nombre;
        else if (itemSeleccionado is Diseño d) nombreActual = d.Nombre;
        else if (itemSeleccionado is Modelos m) nombreActual = m.Nombre;
        else if (itemSeleccionado is Tamaño t) nombreActual = t.Nombre;

        // 2. Abrimos la ventana para que escriba el nuevo nombre
        string nuevoNombre = await DisplayPromptAsync("Editar", "Ingresa el nuevo nombre:", initialValue: nombreActual);

        // 3. Si canceló o lo dejó vacío, no hacemos nada
        if (string.IsNullOrWhiteSpace(nuevoNombre) || nuevoNombre == nombreActual) return;

        // 4. Actualizamos el objeto y lo guardamos en la base de datos
        string seleccion = TipoPicker.SelectedItem.ToString();
        switch (seleccion)
        {
            case "Color":
                var colorEdit = (Colores)itemSeleccionado;
                colorEdit.Nombre = nuevoNombre;
                await _dbService.ActualizarItemAsync(colorEdit);
                break;
            case "Diseño":
                var disenoEdit = (Diseño)itemSeleccionado;
                disenoEdit.Nombre = nuevoNombre;
                await _dbService.ActualizarItemAsync(disenoEdit);
                break;
            case "Modelo":
                var modeloEdit = (Modelos)itemSeleccionado;
                modeloEdit.Nombre = nuevoNombre;
                await _dbService.ActualizarItemAsync(modeloEdit);
                break;
            case "Tamaño":
                var tamanoEdit = (Tamaño)itemSeleccionado;
                tamanoEdit.Nombre = nuevoNombre;
                await _dbService.ActualizarItemAsync(tamanoEdit);
                break;
        }

        // 5. Recargamos la lista
        await CargarLista();
    }
}
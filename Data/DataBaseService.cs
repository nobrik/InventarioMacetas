using SQLite;
using Macetas.Models.Macetas;
using Macetas.Models.Bases;
using Macetas.Models.Figuritas;

namespace Macetas.Data
{
    public class DataBaseService
    {
        private SQLiteAsyncConnection _conexion;

        public async Task Init()
        {
            if (_conexion != null)
            {
                return;
            }

            string rutaBD = Path.Combine(FileSystem.AppDataDirectory, "InventarioLocal.db3");

            _conexion = new SQLiteAsyncConnection(rutaBD);

            await _conexion.CreateTableAsync<Colores>();
            await _conexion.CreateTableAsync<Diseño>();
            await _conexion.CreateTableAsync<Modelos>();
            await _conexion.CreateTableAsync<Tamaño>();

            await _conexion.CreateTableAsync<Maceta>();

            await _conexion.CreateTableAsync<TamañoBase>();
            await _conexion.CreateTableAsync<ColorBase>();
            await _conexion.CreateTableAsync<MedidaBase>();
            await _conexion.CreateTableAsync<BaseMaceta>();
            await _conexion.CreateTableAsync<MaterialBase>();

            await _conexion.CreateTableAsync<FiguritasMaterial>();
            await _conexion.CreateTableAsync<Figuritas>();
            await _conexion.CreateTableAsync<FiguritasDiseño>();


        }

        public async Task<int> AgregarItemAsync<T>(T item) where T : new()
        {
            await Init();
            return await _conexion.InsertAsync(item);
        }

        public async Task<List<T>> ObtenerTodosAsync<T>() where T : new()
        {
            await Init();
            return await _conexion.Table<T>().ToListAsync();
        }

        public async Task<int> ActualizarItemAsync<T>(T item) where T : new()
        {
            await Init();
            return await _conexion.UpdateAsync(item);
        }

        public async Task<int> BorrarItemAsync<T>(T item) where T : new()
        {
            await Init();
            return await _conexion.DeleteAsync(item);
        }


        public async Task EjecutarTransaccionAsync(Action<SQLiteConnection> accion)
        {
            await Init();
            await _conexion.RunInTransactionAsync(accion);
        }


    }
}
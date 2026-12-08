using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SQLite;
using Macetas.Models;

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

        }

        // 🟢 C: CREAR (Insertar un nuevo registro)
        public async Task<int> AgregarItemAsync<T>(T item) where T : new()
        {
            await Init();
            return await _conexion.InsertAsync(item);
        }

        // 🔵 R: LEER (Obtener toda la lista de una tabla)
        public async Task<List<T>> ObtenerTodosAsync<T>() where T : new()
        {
            await Init();
            return await _conexion.Table<T>().ToListAsync();
        }

        // 🟠 U: ACTUALIZAR (Modificar un registro existente)
        public async Task<int> ActualizarItemAsync<T>(T item) where T : new()
        {
            await Init();
            return await _conexion.UpdateAsync(item);
        }

        // 🔴 D: BORRAR (Eliminar un registro)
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
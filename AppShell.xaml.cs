namespace Macetas
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute(nameof(SubirDatos), typeof(SubirDatos));
        }
    }
}

namespace CatGame.Core.EditorTools
{
    /// <summary>
    /// Pacote que só entra na build quando o símbolo da plataforma está definido.
    /// </summary>
    public sealed class PlatformDependency
    {
        // Para uma nova loja, adicione o pacote dela aqui e crie um Build Profile com o símbolo.
        public static readonly PlatformDependency[] All =
        {
            new PlatformDependency(
                "STEAMWORKS_NET",
                "Packages/com.rlabrecque.steamworks.net/",
                new[] { "com.rlabrecque.steamworks.net.dll" },
                new[] { "steam_api.dll", "steam_api64.dll", "libsteam_api.so", "Steamworks.NET.txt" })
        };

        public string Define { get; }
        public string PackagePath { get; }
        public string[] Assemblies { get; }

        // Arquivos que podem sobrar na pasta Plugins, seja de uma build anterior ou gerados pelo próprio pacote.
        public string[] PluginFiles { get; }

        /// <summary>
        /// Define o símbolo e os arquivos que pertencem ao pacote.
        /// </summary>
        public PlatformDependency(string define, string packagePath, string[] assemblies, string[] pluginFiles)
        {
            Define = define;
            PackagePath = packagePath;
            Assemblies = assemblies;
            PluginFiles = pluginFiles;
        }
    }
}

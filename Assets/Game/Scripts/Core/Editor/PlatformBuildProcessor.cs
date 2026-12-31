using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CatGame.Core.EditorTools
{
    /// <summary>
    /// Inclui ou remove os pacotes de cada plataforma conforme os símbolos do Build Profile ativo.
    /// </summary>
    public sealed class PlatformBuildProcessor : IPreprocessBuildWithReport, IFilterBuildAssemblies, IPostprocessBuildWithReport
    {
        // Roda depois dos callbacks dos pacotes, que podem gravar arquivos na build.
        public int callbackOrder => 1000;

        #region Build Callbacks

        /// <inheritdoc/>
        public void OnPreprocessBuild(BuildReport report)
        {
            HashSet<string> defines = GetBuildDefines();
            PluginImporter[] importers = PluginImporter.GetAllImporters();

            foreach (PlatformDependency dependency in PlatformDependency.All)
            {
                bool isIncluded = defines.Contains(dependency.Define);

                foreach (PluginImporter importer in importers)
                {
                    if (importer.isNativePlugin && importer.assetPath.StartsWith(dependency.PackagePath, StringComparison.Ordinal))
                        importer.SetIncludeInBuildDelegate(_ => isIncluded);
                }

                Debug.Log($"[{nameof(PlatformBuildProcessor)}] {dependency.Define} {(isIncluded ? "incluído na" : "removido da")} build ({GetProfileName()}).");
            }
        }

        /// <inheritdoc/>
        public string[] OnFilterAssemblies(BuildOptions buildOptions, string[] assemblies)
        {
            HashSet<string> excludedAssemblies = new(GetExcludedDependencies().SelectMany(dependency => dependency.Assemblies));
            return assemblies.Where(assembly => !excludedAssemblies.Contains(Path.GetFileName(assembly))).ToArray();
        }

        /// <inheritdoc/>
        public void OnPostprocessBuild(BuildReport report)
        {
            string pluginsPath = GetPluginsPath(report.summary.outputPath);

            if (!Directory.Exists(pluginsPath))
                return;

            foreach (string fileName in GetExcludedDependencies().SelectMany(dependency => dependency.PluginFiles))
            {
                foreach (string filePath in Directory.GetFiles(pluginsPath, fileName, SearchOption.AllDirectories))
                    File.Delete(filePath);
            }
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Retorna os pacotes sem símbolo definido na build atual.
        /// </summary>
        private static IEnumerable<PlatformDependency> GetExcludedDependencies()
        {
            HashSet<string> defines = GetBuildDefines();
            return PlatformDependency.All.Where(dependency => !defines.Contains(dependency.Define));
        }

        /// <summary>
        /// Junta os símbolos do Player Settings com os do Build Profile ativo.
        /// </summary>
        private static HashSet<string> GetBuildDefines()
        {
            BuildTargetGroup targetGroup = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);
            PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(targetGroup), out string[] playerDefines);

            HashSet<string> defines = new(playerDefines);
            BuildProfile profile = BuildProfile.GetActiveBuildProfile();

            if (profile != null)
                defines.UnionWith(profile.scriptingDefines);

            return defines;
        }

        /// <summary>
        /// Retorna o nome do Build Profile ativo.
        /// </summary>
        private static string GetProfileName()
        {
            BuildProfile profile = BuildProfile.GetActiveBuildProfile();
            return profile != null ? profile.name : "sem Build Profile";
        }

        /// <summary>
        /// Retorna a pasta Plugins da build de Windows ou Linux.
        /// </summary>
        private static string GetPluginsPath(string outputPath)
        {
            string dataFolder = Path.GetFileNameWithoutExtension(outputPath) + "_Data";
            return Path.Combine(Path.GetDirectoryName(outputPath) ?? string.Empty, dataFolder, "Plugins");
        }

        #endregion
    }
}

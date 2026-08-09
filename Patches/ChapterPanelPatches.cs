using System;
using System.Reflection;
using PerfectRandom.Sulfur.Core.DevTools;
using PerfectRandom.Sulfur.Core.LevelGeneration;

namespace DevModeQoL.Patches
{
    /// <summary>
    /// Hooks the callback <see cref="ChapterPanel"/> runs once a world environment has loaded, which
    /// is the moment its level buttons exist.
    ///
    /// The callback is a closure, so it has no name this plugin may rely on. It is found by its
    /// signature instead - it is the only method on the panel's generated types that takes the
    /// "environment loaded" pair - and the patch is applied by hand so that a game build without a
    /// match costs a warning rather than a failed plugin load.
    /// </summary>
    internal static class ChapterPanelPatches
    {
        private static FieldInfo panelField;

        /// <summary>
        /// The compiler-generated method that fills a chapter panel with level buttons, or null
        /// when this game build has no method matching it.
        /// </summary>
        internal static MethodInfo FindLevelButtonBuilder()
        {
            Type[] generatedTypes = typeof(ChapterPanel).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic);

            for (int i = 0; i < generatedTypes.Length; i++)
            {
                MethodInfo[] methods = generatedTypes[i].GetMethods(
                    BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);

                for (int j = 0; j < methods.Length; j++)
                {
                    if (!Matches(methods[j]))
                    {
                        continue;
                    }

                    panelField = FindPanelField(generatedTypes[i]);
                    if (panelField == null)
                    {
                        continue;
                    }

                    return methods[j];
                }
            }

            return null;
        }

        internal static void LevelButtonsCreatedPostfix(object __instance, bool exists, WorldEnvironment environment)
        {
            if (!exists || Plugin.LevelMenu == null || panelField == null)
            {
                return;
            }

            try
            {
                ChapterPanel panel = panelField.GetValue(__instance) as ChapterPanel;
                Plugin.LevelMenu.OnLevelButtonsCreated(panel, environment);
            }
            catch (Exception exception)
            {
                Plugin.Log.LogError("Dev Mode QoL could not label the level buttons: " + exception);
            }
        }

        private static bool Matches(MethodInfo method)
        {
            if (method.ReturnType != typeof(void))
            {
                return false;
            }

            ParameterInfo[] parameters = method.GetParameters();
            return parameters.Length == 2
                && parameters[0].ParameterType == typeof(bool)
                && parameters[1].ParameterType == typeof(WorldEnvironment);
        }

        private static FieldInfo FindPanelField(Type generatedType)
        {
            FieldInfo[] fields = generatedType.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            for (int i = 0; i < fields.Length; i++)
            {
                if (fields[i].FieldType == typeof(ChapterPanel))
                {
                    return fields[i];
                }
            }

            return null;
        }
    }
}

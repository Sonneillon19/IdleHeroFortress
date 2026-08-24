#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace IdleHeroFortress.EditorTools.ContentStudio
{
    public static class ContentStudioModuleRegistry
    {
        public static List<IContentStudioModule> CreateDefaultModules()
        {
            List<IContentStudioModule> modules = new();

            foreach (Type type in TypeCache.GetTypesDerivedFrom<IContentStudioModule>())
            {
                if (type.IsAbstract || type.IsInterface || type.GetConstructor(Type.EmptyTypes) == null)
                    continue;

                try
                {
                    if (Activator.CreateInstance(type) is IContentStudioModule module)
                        modules.Add(module);
                }
                catch (Exception exception)
                {
                    UnityEngine.Debug.LogException(exception);
                }
            }

            return modules
                .GroupBy(module => module.Id)
                .Select(group => group.First())
                .OrderBy(module => module.SortOrder)
                .ToList();
        }
    }
}
#endif

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Collections.Concurrent;
using System.Reflection;

namespace RoyaClinic.Website.Filters
{
    public class ExcludeNavigationPropertiesAttribute : ActionFilterAttribute
    {
        // Cache property lookups per type to avoid repeated reflection
        private static readonly ConcurrentDictionary<Type, IReadOnlyList<string>> NavigationPropertiesCache = new();

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            // Early exit if no action arguments
            if (context.ActionArguments.Count == 0)
            {
                return;
            }

            foreach (var kvp in context.ActionArguments)
            {
                var modelValue = kvp.Value;
                if (modelValue == null)
                {
                    continue;
                }

                var modelType = modelValue.GetType();
                
                // Skip if type is not in DAL.Models namespace
                if (ShouldSkipType(modelType))
                {
                    continue;
                }

                var navigationPropertyNames = GetNavigationPropertyNames(modelType);
                
                // Early exit if no navigation properties found
                if (navigationPropertyNames.Count == 0)
                {
                    continue;
                }

                foreach (var propName in navigationPropertyNames)
                {
                    context.ModelState.Remove(propName);
                }
            }
            
            base.OnActionExecuting(context);
        }

        private static bool ShouldSkipType(Type type)
        {
            // Skip if it's not in the DAL namespace (likely a ViewModel or DTO)
            if (type.Namespace?.Contains("DAL.Models") != true)
            {
                return true;
            }

            return false;
        }

        private static IReadOnlyList<string> GetNavigationPropertyNames(Type modelType)
        {
            // Check cache first
            if (NavigationPropertiesCache.TryGetValue(modelType, out var cached))
            {
                return cached;
            }

            var properties = modelType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => IsNavigationProperty(p))
                .Select(p => p.Name)
                .ToList()
                .AsReadOnly();

            // Cache the result
            NavigationPropertiesCache.TryAdd(modelType, properties);
            
            return properties;
        }

        private static bool IsNavigationProperty(PropertyInfo property)
        {
            var getMethod = property.GetGetMethod();
            
            // Must be virtual (EF navigation properties are virtual)
            if (getMethod?.IsVirtual != true)
            {
                return false;
            }

            var propertyType = property.PropertyType;
            
            // Must not be a value type
            if (propertyType.IsValueType)
            {
                return false;
            }

            // Must not be string
            if (propertyType == typeof(string))
            {
                return false;
            }

            // Must be a class or collection
            return propertyType.IsClass || 
                   (propertyType.IsGenericType && 
                    propertyType.GetGenericTypeDefinition() == typeof(ICollection<>));
        }
    }
}

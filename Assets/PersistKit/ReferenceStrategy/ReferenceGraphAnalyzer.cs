using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using PersistKit.Types;

namespace PersistKit.ReferenceStrategy
{
    public static class ReferenceGraphAnalyzer
    {
        public static HashSet<object> Analyze(object root)
        {
            var tracked = new HashSet<object>(ReferenceEqualityComparer.Instance);
            var visitCounts = new Dictionary<object, int>(ReferenceEqualityComparer.Instance);
            var visiting = new HashSet<object>(ReferenceEqualityComparer.Instance);
            var expanded = new HashSet<object>(ReferenceEqualityComparer.Instance);

            Visit(root, tracked, visitCounts, visiting, expanded);
            return tracked;
        }

        private static void Visit(
            object value,
            HashSet<object> tracked,
            Dictionary<object, int> visitCounts,
            HashSet<object> visiting,
            HashSet<object> expanded)
        {
            if (value == null || value is string)
                return;

            if (value is IDictionary dictionary)
            {
                foreach (DictionaryEntry pair in dictionary)
                {
                    Visit(pair.Key, tracked, visitCounts, visiting, expanded);
                    Visit(pair.Value, tracked, visitCounts, visiting, expanded);
                }

                return;
            }

            if (value is IEnumerable enumerable)
            {
                foreach (var item in enumerable)
                    Visit(item, tracked, visitCounts, visiting, expanded);

                return;
            }

            var type = value.GetType();
            if (TypeRegistry.Get(type) is not ReflectionHandler)
                return;

            if (visitCounts.TryGetValue(value, out var count))
            {
                visitCounts[value] = count + 1;
                tracked.Add(value);

                if (visiting.Contains(value) || expanded.Contains(value))
                    return;
            }
            else
            {
                visitCounts[value] = 1;
            }

            if (!visiting.Add(value))
            {
                tracked.Add(value);
                return;
            }

            var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            foreach (var field in fields)
            {
                Visit(field.GetValue(value), tracked, visitCounts, visiting, expanded);
            }

            visiting.Remove(value);
            expanded.Add(value);
        }
    }
}

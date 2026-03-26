using System;
using System.Collections.Generic;

namespace PersistKit.Types
{
    public static class TypeRegistry
    {
        private static readonly Dictionary<Type, TypeHandler> Handlers = new();
        private static readonly Dictionary<Type, Func<Type, TypeHandler>> GenericHandlers = new();

        static TypeRegistry()
        {
            Register(new IntHandler());
            Register(new BoolHandler());
            Register(new FloatHandler());
            Register(new StringHandler());
            Register(new DoubleHandler());
            
            RegisterGeneric(typeof(List<>), t => new ListHandler(t));
            RegisterGeneric(typeof(Dictionary<,>), t => new DictionaryHandler(t));
        }
        
        public static void RegisterGeneric(Type genericType, Func<Type, TypeHandler> factory)
        {
            GenericHandlers.TryAdd(genericType, factory);
        }

        public static void Register(TypeHandler handler)
        {
            Handlers.TryAdd(handler.Type, handler);
        }

        public static TypeHandler Get(Type type)
        {
            if (Handlers.TryGetValue(type, out var handler))
                return handler;

            if (type.IsGenericType)
            {
                var def = type.GetGenericTypeDefinition();

                if (GenericHandlers.TryGetValue(def, out var factory))
                    return factory(type); 
            }
        
            return new ReflectionHandler(type);
        }
    }
}
using System;
using PersistKit.Core;
using PersistKit.Serialization;

namespace PersistKit.Types
{
   public abstract class TypeHandler
   {
      public abstract Type Type { get; }

      public abstract IDataNode Write(object value, SerializeContext ctx);

      public abstract object Read(IDataNode node, SerializeContext ctx);
   }
}
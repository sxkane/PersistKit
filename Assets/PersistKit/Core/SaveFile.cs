using System;
using Newtonsoft.Json.Linq;

namespace PersistKit.Core
{
    using System.Collections.Generic;

    [Serializable]
    public class SaveFile
    {
        public Dictionary<string, JToken> Object = new();
        public Dictionary<string, JToken> Root = new();
    }
}
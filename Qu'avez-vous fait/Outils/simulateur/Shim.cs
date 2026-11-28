using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Web.Script.Serialization;

// Remplace JsonUtility (natif Unity) pour faire tourner les règles du jeu hors d'Unity.
// Comme JsonUtility : seulement les champs publics (pas les propriétés), sans les champs [NonSerialized].
namespace UnityEngine
{
    public static class JsonUtility
    {
        static readonly JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 500 };
        public static T FromJson<T>(string s) => js.Deserialize<T>(s);
        public static string ToJson(object o, bool pretty = false) => js.Serialize(Fields(o));

        static object Fields(object o)
        {
            if (o == null) return null;
            var t = o.GetType();
            if (t.IsPrimitive || o is string || o is decimal || t.IsEnum) return o;
            if (o is IDictionary) return o;
            if (o is IEnumerable e)
            {
                var list = new List<object>();
                foreach (var x in e) list.Add(Fields(x));
                return list;
            }
            var d = new Dictionary<string, object>();
            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (f.IsNotSerialized) continue;
                d[f.Name] = Fields(f.GetValue(o));
            }
            return d;
        }
    }

    public static class Application
    {
        public static string persistentDataPath => System.IO.Path.GetTempPath();
    }

    public static class Debug
    {
        public static void Log(object o) { }
        public static void LogWarning(object o) { }
    }
}

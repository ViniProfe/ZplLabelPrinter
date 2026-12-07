using System.Web.Script.Serialization;

namespace ZplLabelPrinter.Helpers
{
    public static class JsonHelper
    {
        private static readonly JavaScriptSerializer _ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        public static string Serialize<T>(T obj) => _ser.Serialize(obj);
        public static T Deserialize<T>(string json) => _ser.Deserialize<T>(json);
    }
}
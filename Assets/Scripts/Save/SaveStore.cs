using System.Runtime.InteropServices;
using UnityEngine;

// text that outlives the page: localStorage on the web (Plugins/WebGL/SaveStore.jslib), PlayerPrefs elsewhere
public static class SaveStore
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern string SaveStoreRead(string key);
    [DllImport("__Internal")] private static extern void SaveStoreWrite(string key, string text);
    [DllImport("__Internal")] private static extern void SaveStoreDelete(string key);
    [DllImport("__Internal")] private static extern void SaveStoreWhenHidden(string objectName, string method);

    public static string Read(string key) => SaveStoreRead(key);
    public static void Write(string key, string text) => SaveStoreWrite(key, text);
    public static void Delete(string key) => SaveStoreDelete(key);
    public static void WhenHidden(string objectName, string method) => SaveStoreWhenHidden(objectName, method);
#else
    public static void WhenHidden(string objectName, string method) { } // only the web hides its page
    public static string Read(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
    public static void Delete(string key) => PlayerPrefs.DeleteKey(key);

    public static void Write(string key, string text)
    {
        PlayerPrefs.SetString(key, text);
        PlayerPrefs.Save();
    }
#endif
}

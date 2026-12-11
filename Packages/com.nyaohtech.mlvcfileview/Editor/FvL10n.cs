// 表示言語（日本語 / English）。既定は「自動」で、OS が日本語なら日本語、それ以外は英語。
// メニュー（…）の「Language - 言語」から切り替えられる。記録は EditorPrefs（PC ごとの設定）。
using UnityEditor;
using UnityEngine;

namespace Nyaohtech.MLVCFileView
{
    internal static class FvL10n
    {
        const string Pref = "MLVCFileView.language";  // "" = 自動, "ja", "en"

        static int _en = -1;

        // 読み込み時にメインスレッドで決めておく（EditorPrefs はバックグラウンドスレッドから読めないため）
        [InitializeOnLoadMethod]
        static void Init() { _en = Resolve() ? 1 : 0; }

        static bool Resolve()
        {
            string s = Setting;
            if (s == "ja") return false;
            if (s == "en") return true;
            return Application.systemLanguage != SystemLanguage.Japanese;
        }

        public static string Setting => EditorPrefs.GetString(Pref, "");

        public static bool English
        {
            get
            {
                if (_en < 0) _en = Resolve() ? 1 : 0;
                return _en == 1;
            }
        }

        public static string T(string ja, string en) => English ? en : ja;

        // 切り替えたら、開いているウィンドウを確実に作り直すためにスクリプトを再読み込みする
        public static void Set(string value)
        {
            if (value == Setting) return;
            EditorPrefs.SetString(Pref, value);
            _en = Resolve() ? 1 : 0;
            EditorUtility.RequestScriptReload();
        }
    }
}

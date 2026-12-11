// プレハブ等のプレビュー画像。本体の読み込みは Unity が止まるので、操作していない間に 1 件ずつ行う。
// 出来た画像は Library に保存し、次からは本体を読まない
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;

namespace Nyaohtech.MLVCFileView
{
    // ドラッグ中は自分のウィンドウにイベントが来ないことがあるので、OS にボタンの状態を聞く
    internal static class FvMouse
    {
#if UNITY_EDITOR_WIN
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        static bool Down(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;
        public static bool Held => Down(1) || Down(2) || Down(4);  // 左・右・中
        public static bool Released => !Held;
#else
        public static bool Held => false;
        public static bool Released => false;  // 分からないので「離した」とは言わない
#endif
    }

    internal static class FvPreview
    {
        const long MaxSrcBytes = 64L * 1024 * 1024;
        const int Keep = 400;        // メモリに持つ枚数。画面に並ぶ最大数より多くする
        const int MaxPending = 4;    // 同時に生成を待つ数。Unity 側の保持数を超えると、作っては捨てるを繰り返す
        public const double Poll = 0.2;
        const double GiveUp = 10, GiveUpBusy = 60;

        sealed class Item { public string Key; public Texture2D Tex; }
        sealed class Wait { public string Key; public UnityEngine.Object Obj; public double Since; }

        static readonly LinkedList<Item> Lru = new LinkedList<Item>();
        static readonly Dictionary<string, LinkedListNode<Item>> Map = new Dictionary<string, LinkedListNode<Item>>();
        static readonly Dictionary<string, Wait> Waiting = new Dictionary<string, Wait>();
        static readonly HashSet<string> None = new HashSet<string>();  // プレビューが作れないもの
        static double _nextLoad;

        // 画像が増えるたびに上がる。開いている画面がそれぞれ見て描き直す
        public static int Version { get; private set; }

        static string Dir => Path.Combine(FvPaths.ProjectRoot, "Library", "MLVCFileView", "previews");
        static string PngOf(string key) => Path.Combine(Dir, key + ".png");
        static string NoneOf(string key) => Path.Combine(Dir, key + ".none");

        // 中身や依存先が変わるとキーも変わる
        static string KeyOf(string path)
        {
            string guid = AssetDatabase.AssetPathToGUID(path);
            return guid.Length == 0 ? null : guid + "_" + AssetDatabase.GetAssetDependencyHash(path);
        }

        // 手元にある画像だけを返す。本体は読まない
        public static Texture2D Get(string path)
        {
            string key = KeyOf(path);
            if (key == null) return null;
            if (Map.TryGetValue(key, out var node))
            {
                Lru.Remove(node);
                if (node.Value.Tex != null) { Lru.AddFirst(node); return node.Value.Tex; }
                Map.Remove(key);
            }
            try
            {
                if (!File.Exists(PngOf(key))) return null;
                var tex = NewTex(2, 2);
                if (ImageConversion.LoadImage(tex, File.ReadAllBytes(PngOf(key)), true)) return Add(key, tex);
                UnityEngine.Object.DestroyImmediate(tex);
                File.Delete(PngOf(key));
            }
            catch { }
            return null;
        }

        // visible は画面に出ているパス。canLoad が false の間は本体を読み込まない
        public static void Tick(IEnumerable<string> visible, bool canLoad)
        {
            double now = EditorApplication.timeSinceStartup;
            Collect(now);
            if (!canLoad || now < _nextLoad || Waiting.Count >= MaxPending) return;

            foreach (var path in visible)
            {
                if (Waiting.ContainsKey(path) || Get(path) != null) continue;
                string key = KeyOf(path);
                if (key == null || None.Contains(key)) continue;
                if (File.Exists(NoneOf(key))) { None.Add(key); continue; }
                Load(path, key);
                break;
            }
        }

        static void Load(string path, string key)
        {
            double t0 = EditorApplication.timeSinceStartup;
            UnityEngine.Object o = null;
            try { if (new FileInfo(FvPaths.Abs(path)).Length <= MaxSrcBytes) o = AssetDatabase.LoadMainAssetAtPath(path); }
            catch { }
            if (o == null) None.Add(key);
            else
            {
                var pv = AssetPreview.GetAssetPreview(o);
                if (pv != null) Store(key, pv);
                else Waiting[path] = new Wait { Key = key, Obj = o, Since = EditorApplication.timeSinceStartup };
            }
            // 重いものを読んだ後ほど間を空けて、操作できる時間を残す
            double t1 = EditorApplication.timeSinceStartup;
            _nextLoad = t1 + Math.Min(t1 - t0, 1.5);
        }

        static void Collect(double now)
        {
            if (Waiting.Count == 0) return;
            foreach (var path in new List<string>(Waiting.Keys))
            {
                var w = Waiting[path];
                if (w.Obj == null) { Waiting.Remove(path); continue; }
                var pv = AssetPreview.GetAssetPreview(w.Obj);
                if (pv != null) { Store(w.Key, pv); Waiting.Remove(path); continue; }
                double limit = AssetPreview.IsLoadingAssetPreview(w.Obj.GetInstanceID()) ? GiveUpBusy : GiveUp;
                if (now - w.Since < limit) continue;
                // 描くものが無いプレハブは画像が出来ない。覚えておいて、次からは読み込まない
                None.Add(w.Key);
                try { Directory.CreateDirectory(Dir); File.WriteAllBytes(NoneOf(w.Key), new byte[0]); } catch { }
                Waiting.Remove(path);
            }
        }

        // Unity のプレビューは保持数を超えると破棄されるので、複製して持つ
        static void Store(string key, Texture2D src)
        {
            Texture2D tex = null;
            try
            {
                tex = Copy(src);
                Directory.CreateDirectory(Dir);
                foreach (var old in Directory.GetFiles(Dir, key.Substring(0, 32) + "_*")) File.Delete(old);
                File.WriteAllBytes(PngOf(key), tex.EncodeToPNG());
            }
            catch (Exception ex) { Debug.LogWarning(FvL10n.T("[MLVCFileView] プレビューを保存できません: ", "[MLVCFileView] Could not save preview: ") + ex.Message); }
            if (tex == null) { None.Add(key); return; }
            Add(key, tex);
            Version++;
        }

        static Texture2D Copy(Texture2D src)
        {
            var tex = NewTex(src.width, src.height);
            if (src.isReadable) tex.SetPixels32(src.GetPixels32());
            else
            {
                var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
                var prev = RenderTexture.active;
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
            }
            tex.Apply();
            return tex;
        }

        static Texture2D NewTex(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, false)
            { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };

        static Texture2D Add(string key, Texture2D tex)
        {
            if (Map.TryGetValue(key, out var old)) Drop(old);
            Map[key] = Lru.AddFirst(new Item { Key = key, Tex = tex });
            while (Lru.Count > Keep) Drop(Lru.Last);
            return tex;
        }

        static void Drop(LinkedListNode<Item> node)
        {
            Lru.Remove(node);
            Map.Remove(node.Value.Key);
            if (node.Value.Tex != null) UnityEngine.Object.DestroyImmediate(node.Value.Tex);
        }

        // 画像が作れなかったものを、もう一度試せるようにする
        public static void Retry()
        {
            None.Clear();
            try { if (Directory.Exists(Dir)) foreach (var f in Directory.GetFiles(Dir, "*.none")) File.Delete(f); } catch { }
        }

        public static void Clear()
        {
            while (Lru.Count > 0) Drop(Lru.Last);
            Waiting.Clear();
        }

        [InitializeOnLoadMethod]
        static void Hook()
        {
            AssemblyReloadEvents.beforeAssemblyReload += Clear;
            EditorApplication.quitting += Clear;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.Text;

namespace Nyaohtech.MLVCFileView
{
    // 画面の文言。日本語の原文をキーにする（訳が無ければ原文が出る）
    internal static class FvText
    {
        // 日本語の後ろは VRChat の利用者が多いと推定した順。訳の表の列もこの並び
        public static readonly string[] Codes = { "ja", "en", "ru", "de", "zh", "ko" };
        public static readonly string[] Names = { "日本語", "English", "Русский", "Deutsch", "简体中文", "한국어" };

        const string Pref = "MLVCFileView.lang";
        static int _lang = -1;

        // 空は自動（OS の言語）
        public static string Choice
        {
            get => EditorPrefs.GetString(Pref, "");
            set { EditorPrefs.SetString(Pref, value); _lang = -1; }
        }

        static int Lang
        {
            get
            {
                if (_lang < 0)
                {
                    _lang = Array.IndexOf(Codes, Choice);
                    if (_lang < 0) _lang = Array.IndexOf(Codes, SystemCode());
                }
                return _lang;
            }
        }

        static string SystemCode()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Japanese: return "ja";
                case SystemLanguage.Russian: return "ru";
                case SystemLanguage.German: return "de";
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified:
                case SystemLanguage.ChineseTraditional: return "zh";
                case SystemLanguage.Korean: return "ko";
                default: return "en";
            }
        }

        // 中国語は指定しないと、日本語のフォントに無い字だけ別の書体になって太さが揃わない
        static FontAsset _zhFont;
        public static FontAsset UiFont
        {
            get
            {
                if (Codes[Lang] != "zh") return null;
                if (_zhFont == null)
                    foreach (var name in new[] { "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC" })
                    {
                        _zhFont = FontAsset.CreateFontAsset(name, "Regular");
                        if (_zhFont != null) { _zhFont.hideFlags = HideFlags.HideAndDontSave; break; }
                    }
                return _zhFont;
            }
        }

        // 消さないと、スクリプトの再読み込みのたびにフォントがメモリに残る
        public static void Release()
        {
            if (_zhFont == null) return;
            foreach (var t in _zhFont.atlasTextures) UnityEngine.Object.DestroyImmediate(t);
            UnityEngine.Object.DestroyImmediate(_zhFont.material);
            UnityEngine.Object.DestroyImmediate(_zhFont);
            _zhFont = null;
        }

        // "原文|区別" は、同じ日本語で訳を分けたいときに使う
        public static string T(string key)
        {
            if (Lang > 0 && Table.TryGetValue(key, out var v)) return v[Lang - 1];
            int bar = key.IndexOf('|');
            return bar < 0 ? key : key.Substring(0, bar);
        }

        public static string T(string key, params object[] args) => string.Format(T(key), args);

        // メニュー名に "/" を入れると階層になるので、訳にも使わない
        static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            // タブ
            { "ファイル|タブ", new[] { "Files", "Файлы", "Dateien", "文件", "파일" } },
            { "アバター|タブ", new[] { "Avatars", "Аватары", "Avatare", "模型", "아바타" } },
            { "衣装|タブ", new[] { "Outfits", "Одежда", "Kleidung", "服装", "의상" } },
            { "小物|タブ", new[] { "Props", "Предметы", "Zubehör", "配饰", "소품" } },
            { "ギミック|タブ", new[] { "Gimmicks", "Механики", "Gimmicks", "机关", "기믹" } },

            // 役割
            { "アバター", new[] { "Avatar", "Аватар", "Avatar", "模型", "아바타" } },
            { "衣装", new[] { "Outfit", "Одежда", "Kleidung", "服装", "의상" } },
            { "小物", new[] { "Prop", "Предмет", "Zubehör", "配饰", "소품" } },
            { "ギミック", new[] { "Gimmick", "Механика", "Gimmick", "机关", "기믹" } },

            // 種類
            { "フォルダ", new[] { "Folder", "Папка", "Ordner", "文件夹", "폴더" } },
            { "プレハブ", new[] { "Prefab", "Префаб", "Prefab", "预制体", "프리팹" } },
            { "シーン", new[] { "Scene", "Сцена", "Szene", "场景", "씬" } },
            { "モデル", new[] { "Model", "Модель", "Modell", "模型文件", "모델" } },
            { "テクスチャ", new[] { "Texture", "Текстура", "Textur", "贴图", "텍스처" } },
            { "マテリアル", new[] { "Material", "Материал", "Material", "材质", "머티리얼" } },
            { "アニメーション", new[] { "Animation", "Анимация", "Animation", "动画", "애니메이션" } },
            { "スクリプト", new[] { "Script", "Скрипт", "Skript", "脚本", "스크립트" } },
            { "オーディオ", new[] { "Audio", "Аудио", "Audio", "音频", "오디오" } },
            { "シェーダー", new[] { "Shader", "Шейдер", "Shader", "着色器", "셰이더" } },
            { "ファイル", new[] { "File", "Файл", "Datei", "文件", "파일" } },

            // 検索の絞り込み
            { "3Dモデル", new[] { "3D models", "3D-модели", "3D-Modelle", "3D模型", "3D 모델" } },
            { "画像", new[] { "Images", "Картинки", "Bilder", "图片", "이미지" } },
            { "マテリアル|絞り込み", new[] { "Materials", "Материалы", "Materialien", "材质", "머티리얼" } },
            { "その他", new[] { "Other", "Другое", "Sonstige", "其他", "기타" } },

            // ツールバー・左ペイン
            { "検索", new[] { "Search", "Поиск", "Suchen", "搜索", "검색" } },
            { "取り込み順", new[] { "Imported", "Импорт", "Importiert", "导入顺序", "가져온 순" } },
            { "名前", new[] { "Name", "Имя", "Name", "名称", "이름" } },
            { "更新日時", new[] { "Modified", "Изменён", "Geändert", "修改时间", "수정일" } },
            { "表示サイズ（左端でリスト表示）", new[] { "Icon size (far left: list view)", "Размер значков (крайнее левое — список)", "Symbolgröße (ganz links: Liste)", "显示大小（最左为列表）", "표시 크기 (맨 왼쪽은 목록)" } },
            { "更新", new[] { "Refresh", "Обновить", "Neu laden", "刷新", "새로고침" } },
            { "一覧を読み直す", new[] { "Reload the list", "Перечитать список", "Liste neu einlesen", "重新读取列表", "목록 다시 읽기" } },
            { "メニュー", new[] { "Menu", "Меню", "Menü", "菜单", "메뉴" } },
            { "フォルダ|見出し", new[] { "Folders", "Папки", "Ordner", "文件夹", "폴더" } },
            { "取り込み", new[] { "Imports", "Импорт", "Importe", "导入记录", "가져오기" } },

            // メニュー・ダイアログ
            { "今ある Assets 直下を既読にする", new[] { "Mark current top-level Assets folders as seen", "Отметить текущие папки в Assets как просмотренные", "Vorhandene Assets-Ordner als gesehen markieren", "将 Assets 下现有文件夹标记为已读", "현재 Assets 바로 아래 폴더를 읽음으로 표시" } },
            { "役割の解析をやり直す", new[] { "Re-analyze prefab types", "Повторить анализ типов префабов", "Prefab-Typen neu analysieren", "重新分析预制体类型", "프리팹 유형 다시 분석" } },
            { "MLVC 連携データの場所を開く", new[] { "Open the MLVC link data folder", "Открыть папку данных MLVC", "Ordner der MLVC-Daten öffnen", "打开 MLVC 联动数据位置", "MLVC 연동 데이터 위치 열기" } },
            { "連携データ(.mlvc)はまだありません。\nMLVC または VLA でアイテムを取り込むと作られます。", new[] {
                "There is no link data (.mlvc) yet.\nIt is created when you import an item with MLVC or VLA.",
                "Данных связи (.mlvc) пока нет.\nОни создаются при импорте предмета через MLVC или VLA.",
                "Es gibt noch keine Verknüpfungsdaten (.mlvc).\nSie entstehen, wenn du mit MLVC oder VLA etwas importierst.",
                "还没有联动数据（.mlvc）。\n用 MLVC 或 VLA 导入物品后会自动生成。",
                "연동 데이터(.mlvc)가 아직 없습니다.\nMLVC 또는 VLA로 아이템을 가져오면 만들어집니다." } },
            { "今ある Assets 直下のフォルダをすべて「触れた」扱いにしますか？\n\n「はい」: これから増えたフォルダだけが未開封としてハイライトされます。\n「いいえ」: 今あるフォルダも、開くまで未開封として表示されます。", new[] {
                "Mark all existing top-level folders in Assets as seen?\n\nYes: only folders added from now on are highlighted as new.\nNo: existing folders also show as new until you open them.",
                "Отметить все папки верхнего уровня в Assets как просмотренные?\n\n«Да»: как новые будут выделяться только добавленные позже папки.\n«Нет»: текущие папки тоже считаются новыми, пока вы их не откроете.",
                "Alle vorhandenen Ordner direkt unter Assets als gesehen markieren?\n\n„Ja“: Nur künftig hinzukommende Ordner werden als neu hervorgehoben.\n„Nein“: Auch vorhandene Ordner gelten als neu, bis du sie öffnest.",
                "要将 Assets 下现有的所有文件夹标记为已读吗？\n\n“是”：仅高亮显示今后新增的文件夹。\n“否”：现有文件夹在打开之前也显示为未读。",
                "Assets 바로 아래의 기존 폴더를 모두 읽음으로 표시할까요?\n\n'예': 앞으로 추가되는 폴더만 새 항목으로 강조합니다.\n'아니요': 기존 폴더도 열기 전까지 새 항목으로 표시합니다." } },
            { "はい（既存は既読）", new[] { "Yes (mark as seen)", "Да (отметить)", "Ja (als gesehen)", "是（标记已读）", "예 (읽음 처리)" } },
            { "いいえ", new[] { "No", "Нет", "Nein", "否", "아니요" } },

            // 一覧・ツールチップ・下のバー
            { "取り込み日時 {0}", new[] { "Imported {0}", "Импортировано: {0}", "Importiert am {0}", "导入时间 {0}", "가져온 시각 {0}" } },
            { "展開先 {0}", new[] { "Extracted to {0}", "Распаковано в {0}", "Entpackt nach {0}", "解压位置 {0}", "설치 위치 {0}" } },
            { "展開先は不明", new[] { "Destination unknown", "Папка распаковки неизвестна", "Zielordner unbekannt", "解压位置未知", "설치 위치를 알 수 없음" } },
            { "クリックでフォルダを開く", new[] { "Click to open the folder", "Щёлкните, чтобы открыть папку", "Klicken, um den Ordner zu öffnen", "点击打开文件夹", "클릭하면 폴더를 엽니다" } },
            { "更新 {0}", new[] { "Modified {0}", "Изменён: {0}", "Geändert {0}", "修改于 {0}", "수정 {0}" } },
            { "取り込み元 {0}", new[] { "Source: {0}", "Источник: {0}", "Quelle: {0}", "来源 {0}", "출처 {0}" } },
            { "未開封", new[] { "New", "Новое", "Neu", "未读", "새 항목" } },
            { "商品ページ", new[] { "Item page", "Страница товара", "Produktseite", "商品页面", "상품 페이지" } },
            { "Projectで表示", new[] { "Show in Project", "Показать в Project", "In Project zeigen", "在 Project 中显示", "Project에서 보기" } },
            { "{0} 件", new[] { "Items: {0}", "Объектов: {0}", "Elemente: {0}", "{0} 项", "{0}개" } },
            { "プレハブ解析中 {0}/{1}", new[] { "Analyzing prefabs {0}/{1}", "Анализ префабов {0}/{1}", "Prefabs werden analysiert {0}/{1}", "正在分析预制体 {0}/{1}", "프리팹 분석 중 {0}/{1}" } },
            { "検索中…", new[] { "Searching…", "Поиск…", "Suche läuft…", "搜索中…", "검색 중…" } },
            { "見つかりませんでした", new[] { "Nothing found", "Ничего не найдено", "Nichts gefunden", "未找到任何内容", "찾을 수 없습니다" } },
            { "プレハブを解析中…", new[] { "Analyzing prefabs…", "Анализ префабов…", "Prefabs werden analysiert…", "正在分析预制体…", "프리팹 분석 중…" } },
            { "{0}として判定されたプレハブはありません", new[] { "No prefabs detected as {0}", "Нет префабов в категории «{0}»", "Keine Prefabs in der Kategorie „{0}“", "没有被识别为{0}的预制体", "{0}(으)로 판정된 프리팹이 없습니다" } },
            { "このフォルダは空です", new[] { "This folder is empty", "Эта папка пуста", "Dieser Ordner ist leer", "此文件夹为空", "빈 폴더입니다" } },
            { "「{0}」の検索結果", new[] { "Search results for “{0}”", "Результаты поиска «{0}»", "Suchergebnisse für „{0}“", "“{0}”的搜索结果", "'{0}' 검색 결과" } },
            { "{0}（Assets 全体）", new[] { "{0} (all of Assets)", "{0} (весь Assets)", "{0} (gesamtes Assets)", "{0}（整个 Assets）", "{0} (Assets 전체)" } },
            { "ModularAvatarがないため判定できませんでした。", new[] { "Can't detect: Modular Avatar is not installed.", "Не определено: Modular Avatar не установлен.", "Nicht erkennbar: Modular Avatar fehlt.", "未安装 Modular Avatar，无法判定。", "Modular Avatar가 없어 판정할 수 없습니다." } },

            // 通知
            { "読み込みました。もう一度ドラッグしてください", new[] { "Loaded. Please drag it again.", "Загружено. Перетащите ещё раз.", "Geladen. Bitte noch einmal ziehen.", "已加载，请再拖动一次。", "불러왔습니다. 다시 한 번 드래그해 주세요." } },
            { "展開先フォルダを特定できませんでした（VLA ライブラリに元の unitypackage が無い場合など）", new[] {
                "Couldn't find the extracted folder (e.g. the original unitypackage is no longer in the VLA library).",
                "Не удалось найти папку распаковки (например, исходного unitypackage нет в библиотеке VLA).",
                "Zielordner nicht ermittelbar (z. B. weil das unitypackage nicht mehr in der VLA-Bibliothek liegt).",
                "无法确定解压文件夹（例如 VLA 库中已没有原始 unitypackage）。",
                "설치 폴더를 확인할 수 없습니다 (VLA 라이브러리에 원본 unitypackage가 없는 경우 등)." } },
            { "フォルダが見つかりません（削除済み？）: {0}", new[] { "Folder not found (deleted?): {0}", "Папка не найдена (удалена?): {0}", "Ordner nicht gefunden (gelöscht?): {0}", "找不到文件夹（已删除？）：{0}", "폴더를 찾을 수 없습니다 (삭제됨?): {0}" } },

            // 経過時間
            { "たった今", new[] { "just now", "только что", "gerade eben", "刚刚", "방금" } },
            { "{0}分前", new[] { "{0} min ago", "{0} мин назад", "vor {0} Min.", "{0}分钟前", "{0}분 전" } },
            { "{0}時間前", new[] { "{0} h ago", "{0} ч назад", "vor {0} Std.", "{0}小时前", "{0}시간 전" } },
            { "{0}日前", new[] { "{0} d ago", "{0} дн. назад", "vor {0} T.", "{0}天前", "{0}일 전" } },

            // BOOTH の案内
            { "VLAのご利用ありがとうございます！", new[] { "Thank you for using VLA!", "Спасибо, что пользуетесь VLA!", "Danke, dass du VLA nutzt!", "感谢使用 VLA！", "VLA를 이용해 주셔서 감사합니다!" } },
            { "サムネイル表示、BOOTH からの直インポートはこちら", new[] { "Get thumbnails and direct import from BOOTH", "Миниатюры и прямой импорт из BOOTH — здесь", "Vorschaubilder und Direktimport aus BOOTH", "缩略图显示与 BOOTH 直接导入请看这里", "썸네일 표시와 BOOTH 바로 가져오기" } },
            { "BOOTH で見る", new[] { "View on BOOTH", "Открыть на BOOTH", "Auf BOOTH ansehen", "在 BOOTH 查看", "BOOTH에서 보기" } },
        };
    }
}

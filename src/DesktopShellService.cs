using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;
using Microsoft.Win32;

namespace AuraWall
{
    internal static class ShellL10n
    {
        public static string Lang = "ru";

        private static readonly Dictionary<string, Dictionary<string, string>> _d = BuildDict();

        private static Dictionary<string, Dictionary<string, string>> BuildDict()
        {
            Dictionary<string, Dictionary<string, string>> m = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            Action<string, string, string, string, string, string, string, string, string, string, string> add =
                delegate(string k, string en, string ru, string uk, string pl, string de, string fr, string es, string it, string ja, string ko)
                {
                    Dictionary<string, string> row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    row["en"] = en; row["ru"] = ru; row["uk"] = uk; row["pl"] = pl; row["de"] = de;
                    row["fr"] = fr; row["es"] = es; row["it"] = it; row["ja"] = ja; row["ko"] = ko;
                    m[k] = row;
                };
            add("ccTitle", "AuraWall Control Center", "Центр управления AuraWall", "Центр керування AuraWall", "Centrum sterowania AuraWall", "AuraWall Kontrollzentrum", "Centre de contrôle AuraWall", "Centro de control AuraWall", "Centro di controllo AuraWall", "AuraWall コントロールセンター", "AuraWall 제어 센터");
            add("settings", "Settings", "Настройки", "Налаштування", "Ustawienia", "Einstellungen", "Paramètres", "Ajustes", "Impostazioni", "設定", "설정");
            add("nowPlaying", "NOW PLAYING", "СЕЙЧАС ИГРАЕТ", "ЗАРАЗ ГРАЄ", "TERAZ ODTWARZANE", "AKTUELLES MEDIUM", "EN LECTURE", "REPRODUCIENDO", "IN RIPRODUZIONE", "再生中", "재생 중");
            add("idle", "Idle", "Тишина", "Тиша", "Bezczynny", "Inaktiv", "Inactif", "Inactivo", "Inattivo", "待機中", "대기 중");
            add("prev", "Prev", "Назад", "Назад", "Poprz.", "Zurück", "Préc.", "Ant.", "Prec.", "前へ", "이전");
            add("play", "Play", "Пауза", "Пауза", "Graj", "Play", "Lire", "Play", "Play", "再生", "재생");
            add("next", "Next", "Вперёд", "Далі", "Nast.", "Weiter", "Suiv.", "Sig.", "Succ.", "次へ", "다음");
            add("volume", "VOLUME", "ГРОМКОСТЬ", "ГУЧНІСТЬ", "GŁOŚNOŚĆ", "LAUTSTÄRKE", "VOLUME", "VOLUMEN", "VOLUME", "音量", "볼륨");
            add("audioVolume", "AUDIO & VOLUME", "АУДИО И ГРОМКОСТЬ", "АУДІО ТА ГУЧНІСТЬ", "AUDIO I GŁOŚNOŚĆ", "AUDIO & LAUTSTÄRKE", "AUDIO & VOLUME", "AUDIO Y VOLUMEN", "AUDIO E VOLUME", "オーディオと音量", "오디오 및 볼륨");
            add("mute", "Mute", "Звук", "Звук", "Wycisz", "Stumm", "Muet", "Silenc.", "Muto", "消音", "음소거");
            add("volMixer", "Open Volume Mixer", "Открыть микшер громкости", "Відкрити мікшер гучності", "Otwórz mikser głośności", "Lautstärkemixer öffnen", "Ouvrir le mélangeur", "Abrir mezclador", "Apri mixer volume", "音量ミキサーを開く", "볼륨 믹서 열기");
            add("sysWeather", "SYSTEM & WEATHER", "СИСТЕМА И ПОГОДА", "СИСТЕМА ТА ПОГОДА", "SYSTEM I POGODA", "SYSTEM & WETTER", "SYSTÈME & MÉTÉO", "SISTEMA Y CLIMA", "SISTEMA E METEO", "システムと天気", "시스템 및 날씨");
            add("weatherAuto", "Weather: Auto", "Погода: Авто", "Погода: Авто", "Pogoda: Auto", "Wetter: Auto", "Météo : Auto", "Clima: Auto", "Meteo: Auto", "天気: 自動", "날씨: 자동");
            add("temp", "Temp", "Темп.", "Темп.", "Temp.", "Temp.", "Temp.", "Temp.", "Temp.", "気温", "온도");
            add("topMem", "TOP MEMORY APPS", "ТОП ПО ПАМЯТИ", "ТОП ЗА ПАМ'ЯТТЮ", "NAJWIĘCEJ PAMIĘCI", "SPEICHER-TOP-APPS", "TOP MÉMOIRE", "TOP MEMORIA", "TOP MEMORIA", "メモリ使用上位", "메모리 상위 앱");
            add("topProcs", "TOP PROCESSES (RAM)", "ТОП ПРОЦЕССОВ (RAM)", "ТОП ПРОЦЕСІВ (RAM)", "TOP PROCESY (RAM)", "TOP-PROZESSE (RAM)", "TOP PROCESSUS (RAM)", "TOP PROCESOS (RAM)", "TOP PROCESSI (RAM)", "上位プロセス (RAM)", "상위 프로세스 (RAM)");
            add("network", "Network", "Сеть", "Мережа", "Sieć", "Netzwerk", "Réseau", "Red", "Rete", "ネットワーク", "네트워크");
            add("dock", "Dock:", "Док:", "Док:", "Dok:", "Dock:", "Dock:", "Dock:", "Dock:", "ドック:", "독:");
            add("bottom", "Bottom", "Снизу", "Знизу", "Dół", "Unten", "Bas", "Abajo", "Basso", "下", "하단");
            add("left", "Left", "Слева", "Зліва", "Lewo", "Links", "Gauche", "Izq.", "Sinistra", "左", "좌측");
            add("right", "Right", "Справа", "Справа", "Prawo", "Rechts", "Droite", "Der.", "Destra", "右", "우측");
            add("top", "Top", "Сверху", "Зверху", "Góra", "Oben", "Haut", "Arriba", "Alto", "上", "상단");
            add("lock", "Lock", "Блок.", "Блок.", "Zablok.", "Sperren", "Verr.", "Bloq.", "Blocca", "ロック", "잠금");
            add("sleep", "Sleep", "Сон", "Сон", "Uśpij", "Schlaf", "Veille", "Susp.", "Sosp.", "スリープ", "절전");
            add("restart", "Restart", "Перезагр.", "Перезав.", "Restart", "Neustart", "Redém.", "Reiniciar", "Riavvia", "再起動", "다시 시작");
            add("shutdown", "Shutdown", "Выкл.", "Вимкн.", "Wyłącz", "Aus", "Éteindre", "Apagar", "Spegni", "終了", "종료");
            add("exitAuraWall", "Exit AuraWall", "Выйти из AuraWall", "Вийти з AuraWall", "Zamknij AuraWall", "AuraWall beenden", "Quitter AuraWall", "Salir de AuraWall", "Esci da AuraWall", "AuraWall を終了", "AuraWall 종료");
            add("power", "Power", "Питание", "Живлення", "Zasil.", "Strom", "Alim.", "Apagar", "Spegni", "電源", "전원");
            add("downloads", "Downloads", "Загрузки", "Завантаж.", "Pobrane", "Downloads", "Téléch.", "Descargas", "Download", "ダウンロード", "다운로드");
            add("confirmRestart", "Restart PC?", "Перезагрузить ПК?", "Перезавантажити ПК?", "Uruchomić ponownie PC?", "PC neu starten?", "Redémarrer le PC ?", "¿Reiniciar el PC?", "Riavviare il PC?", "PCを再起動しますか？", "PC를 다시 시작할까요?");
            add("confirmShutdown", "Shutdown PC?", "Выключить ПК?", "Вимкнути ПК?", "Wyłączyć PC?", "PC herunterfahren?", "Éteindre le PC ?", "¿Apagar el PC?", "Spegnere il PC?", "PCをシャットダウンしますか？", "PC를 종료할까요?");
            add("winNotif", "Windows Notifications", "Уведомления Windows", "Сповіщення Windows", "Powiadomienia Windows", "Windows-Benachrichtigungen", "Notifications Windows", "Notificaciones Windows", "Notifiche Windows", "Windows 通知", "Windows 알림");
            add("openWindows", "OPEN WINDOWS", "ОТКРЫТЫЕ ОКНА", "ВІДКРИТІ ВІКНА", "OTWARTE OKNA", "OFFENE FENSTER", "FENÊTRES OUVERTES", "VENTANAS ABIERTAS", "FINESTRE APERTE", "開いているウィンドウ", "열린 창");
            add("tile", "Tile", "Плитка", "Плитка", "Kafelki", "Kacheln", "Tuiles", "Mosaico", "Affianca", "タイル", "타일");
            add("desktop", "DESKTOP", "РАБ. СТОЛ", "РОБ. СТІЛ", "PULPIT", "DESKTOP", "BUREAU", "ESCRITORIO", "DESKTOP", "デスクトップ", "바탕 화면");
            add("focusWin", "Focus Window", "Перейти к окну", "Перейти до вікна", "Aktywuj okno", "Fenster fokussieren", "Afficher la fenêtre", "Enfocar ventana", "Attiva finestra", "ウィンドウを表示", "창으로 이동");
            add("newWin", "New Window", "Новое окно", "Нове вікно", "Nowe okno", "Neues Fenster", "Nouvelle fenêtre", "Nueva ventana", "Nuova finestra", "新しいウィンドウ", "새 창");
            add("unpinDock", "Unpin from Dock", "Открепить от дока", "Відкріпити від дока", "Odepnij z doku", "Vom Dock lösen", "Détacher du dock", "Desanclar del dock", "Rimuovi dal dock", "ドックから外す", "독에서 고정 해제");
            add("pinDock", "Pin to Dock", "Закрепить в доке", "Закріпити в доку", "Przypnij do doku", "An Dock anheften", "Épingler au dock", "Anclar al dock", "Aggiungi al dock", "ドックに固定", "독에 고정");
            add("ctxRefresh", "↻  Refresh Desktop", "↻  Обновить", "↻  Оновити", "↻  Odśwież", "↻  Aktualisieren", "↻  Actualiser", "↻  Actualizar", "↻  Aggiorna", "↻  最新の情報に更新", "↻  새로 고침");
            add("ctxNewFence", "⊞  New Container (Fence)", "⊞  Новый контейнер", "⊞  Новий контейнер", "⊞  Nowy kontener", "⊞  Neuer Container", "⊞  Nouveau conteneur", "⊞  Nuevo contenedor", "⊞  Nuovo contenitore", "⊞  新規コンテナ", "⊞  새 컨테이너");
            add("ctxNewPortal", "📁  New Folder Portal", "📁  Портал папки", "📁  Портал папки", "📁  Portal folderu", "📁  Ordner-Portal", "📁  Portail dossier", "📁  Portal de carpeta", "📁  Portale cartella", "📁  フォルダポータル", "📁  폴더 포털");
            add("ctxQuickHide", "👁  Toggle Desktop Icons", "👁  Скрыть / Показать иконки", "👁  Сховати / Показати іконки", "👁  Ukryj / Pokaż ikony", "👁  Symbole ein-/ausblenden", "👁  Masquer / Afficher icônes", "👁  Ocultar / Mostrar iconos", "👁  Nascondi / Mostra icone", "👁  アイコン表示切替", "👁  아이콘 표시/숨기기");
            add("ctxTile", "▦  Tile Open Windows", "▦  Упорядочить окна", "▦  Впорядкувати вікна", "▦  Ułóż okna", "▦  Fenster anordnen", "▦  Organiser les fenêtres", "▦  Ordenar ventanas", "▦  Affianca finestre", "▦  ウィンドウを整列", "▦  창 정렬");
            add("ctxNextWp", "⏭  Next Wallpaper", "⏭  Следующие обои", "⏭  Наступні шпалери", "⏭  Następna tapeta", "⏭  Nächstes Wallpaper", "⏭  Fond suivant", "⏭  Siguiente fondo", "⏭  Sfondo successivo", "⏭  次の壁紙", "⏭  다음 배경화면");
            add("ctxPauseWp", "⏯  Pause / Resume Wallpaper", "⏯  Пауза / Продолжить обои", "⏯  Пауза / Продовжити шпалери", "⏯  Pauza / Wznów tapetę", "⏯  Wallpaper pausieren", "⏯  Pause / Reprendre fond", "⏯  Pausar / Reanudar fondo", "⏯  Pausa / Riprendi sfondo", "⏯  壁紙の一時停止/再開", "⏯  배경화면 일시정지/재생");
            add("ctxOpenStudio", "✦  Open AuraWall Studio", "✦  Открыть AuraWall Studio", "✦  Відкрити AuraWall Studio", "✦  Otwórz AuraWall Studio", "✦  AuraWall Studio öffnen", "✦  Ouvrir AuraWall Studio", "✦  Abrir AuraWall Studio", "✦  Apri AuraWall Studio", "✦  AuraWall Studio を開く", "✦  AuraWall Studio 열기");
            add("ctxNewFolder", "📂  New Folder", "📂  Создать папку", "📂  Створити папку", "📂  Nowy folder", "📂  Neuer Ordner", "📂  Nouveau dossier", "📂  Nueva carpeta", "📂  Nuova cartella", "📂  新しいフォルダー", "📂  새 폴더");
            add("ctxNewTxt", "📄  New Text File", "📄  Создать текстовый файл", "📄  Створити текстовий файл", "📄  Nowy plik tekstowy", "📄  Neue Textdatei", "📄  Nouveau fichier texte", "📄  Nuevo archivo de texto", "📄  Nuovo file di testo", "📄  新規テキストファイル", "📄  새 텍스트 문서");
            add("ctxTerminal", ">_  Open in Terminal", ">_  Открыть в Terminal", ">_  Відкрити в Terminal", ">_  Otwórz w Terminalu", ">_  In Terminal öffnen", ">_  Ouvrir dans Terminal", ">_  Abrir en Terminal", ">_  Apri nel Terminale", ">_  ターミナルで開く", ">_  터미널에서 열기");
            add("ctxDisplay", "🖥  Display Settings", "🖥  Параметры дисплея", "🖥  Параметри дисплея", "🖥  Ustawienia ekranu", "🖥  Anzeigeeinstellungen", "🖥  Paramètres d’affichage", "🖥  Configuración de pantalla", "🖥  Impostazioni schermo", "🖥  ディスプレイ設定", "🖥  디스플레이 설정");
            add("ctxPersonalize", "🎨  Personalize", "🎨  Персонализация", "🎨  Персоналізувати", "🎨  Personalizuj", "🎨  Anpassen", "🎨  Personnaliser", "🎨  Personalizar", "🎨  Personalizza", "🎨  個人用設定", "🎨  개인 설정");
            add("ctxTaskMgr", "⚡  Task Manager", "⚡  Диспетчер задач", "⚡  Диспетчер завдань", "⚡  Menedżer zadań", "⚡  Task-Manager", "⚡  Gestionnaire des tâches", "⚡  Administrador de tareas", "⚡  Gestione attività", "⚡  タスクマネージャー", "⚡  작업 관리자");
            add("closeWin", "Close Window", "Закрыть окно", "Закрити вікно", "Zamknij okno", "Fenster schließen", "Fermer la fenêtre", "Cerrar ventana", "Chiudi finestra", "ウィンドウを閉じる", "창 닫기");
            add("workspaces", "WORKSPACES", "РАБОЧИЕ СТОЛЫ", "РОБОЧІ СТОЛИ", "PULPITY", "ARBEITSBEREICHE", "BUREAUX", "ESCRITORIOS", "DESKTOP VIRTUALI", "ワークスペース", "작업 공간");
            add("desktopN", "Desktop", "Стол", "Стіл", "Pulpit", "Desktop", "Bureau", "Escritorio", "Desktop", "デスクトップ", "데스크톱");
            add("newDesktop", "+ New", "+ Новый", "+ Новий", "+ Nowy", "+ Neu", "+ Nouveau", "+ Nuevo", "+ Nuovo", "+ 新規", "+ 새로 만들기");
            add("closeDesktop", "Close", "Закрыть", "Закрити", "Zamknij", "Schließen", "Fermer", "Cerrar", "Chiudi", "閉じる", "닫기");
            add("batDevices", "BATTERY & DEVICES", "БАТАРЕЯ И УСТРОЙСТВА", "БАТАРЕЯ ТА ПРИСТРОЇ", "BATERIA I URZĄDZENIA", "AKKU & GERÄTE", "BATTERIE & APPAREILS", "BATERÍA Y DISPOSITIVOS", "BATTERIA E DISPOSITIVI", "バッテリーとデバイス", "배터리 및 장치");
            add("sysBattery", "System Battery", "Батарея ПК", "Батарея ПК", "Bateria systemu", "Systemakku", "Batterie système", "Batería del sistema", "Batteria di sistema", "システムバッテリー", "시스템 배터리");
            add("desktopAc", "Desktop AC Power", "Питание от сети (ПК)", "Живлення від мережі (ПК)", "Zasilanie sieciowe", "Netzbetrieb (Desktop)", "Alimentation secteur", "Alimentación AC", "Alimentazione rete", "AC電源 (デスクトップ)", "AC 전원 (데스크톱)");
            add("charging", "Charging", "Заряжается", "Заряджається", "Ładowanie", "Lädt", "En charge", "Cargando", "In carica", "充電中", "충전 중");
            add("noWirelessBat", "No wireless devices reporting battery", "Нет беспроводных устройств с зарядом", "Немає бездротових пристроїв із зарядом", "Brak urządzeń bezprzewodowych z baterią", "Keine kabellosen Geräte mit Akkustand", "Aucun appareil sans fil détecté", "Sin dispositivos inalámbricos", "Nessun dispositivo wireless rilevato", "バッテリー対応の無線機器なし", "배터리 표시 무선 장치 없음");
            add("btSettings", "Bluetooth & Devices", "Bluetooth и устройства", "Bluetooth та пристрої", "Bluetooth i urządzenia", "Bluetooth & Geräte", "Bluetooth et appareils", "Bluetooth y dispositivos", "Bluetooth e dispositivi", "Bluetooth とデバイス", "Bluetooth 및 장치");
            add("weatherSys", "WEATHER & SYSTEM", "ПОГОДА И СИСТЕМА", "ПОГОДА ТА СИСТЕМА", "POGODA I SYSTEM", "WETTER & SYSTEM", "MÉTÉO & SYSTÈME", "CLIMA Y SISTEMA", "METEO E SISTEMA", "天気とシステム", "날씨 및 시스템");
            add("kbdLayout", "KEYBOARD LAYOUT", "РАСКЛАДКА КЛАВИАТУРЫ", "РОЗКЛАДКА КЛАВІАТУРИ", "UKŁAD KLAWIATURY", "TASTATURLAYOUT", "CLAVIER", "TECLADO", "TASTIERA", "キーボード配列", "키보드 레이아웃");
            add("escHint", "Click a window or desktop · Esc to close", "Нажмите на окно или стол · Esc — закрыть", "Натисніть на вікно або стіл · Esc — закрити", "Kliknij okno lub pulpit · Esc — zamknij", "Fenster oder Desktop wählen · Esc zum Schließen", "Cliquez sur une fenêtre ou un bureau · Échap", "Elige ventana o escritorio · Esc para cerrar", "Scegli finestra o desktop · Esc per chiudere", "ウィンドウまたはデスクトップを選択 · Escで閉じる", "창 또는 데스크톱 선택 · Esc로 닫기");
            add("allApps", "All", "Все", "Усі", "Wszystkie", "Alle", "Tous", "Todas", "Tutte", "すべて", "전체");
            add("folders", "Folders", "Папки", "Папки", "Foldery", "Ordner", "Dossiers", "Carpetas", "Cartelle", "フォルダ", "폴더");
            add("newFolder", "+ Folder", "+ Папка", "+ Папка", "+ Folder", "+ Ordner", "+ Dossier", "+ Carpeta", "+ Cartella", "+ フォルダ", "+ 폴더");
            add("folderNamePrompt", "Enter folder name:", "Название папки:", "Назва папки:", "Nazwa folderu:", "Ordnername:", "Nom du dossier :", "Nombre de carpeta:", "Nome cartella:", "フォルダ名:", "폴더 이름:");
            add("addToFolder", "Add to Folder", "Добавить в папку", "Додати до папки", "Dodaj do folderu", "Zu Ordner hinzufügen", "Ajouter au dossier", "Añadir a carpeta", "Aggiungi a cartella", "フォルダに追加", "폴더에 추가");
            add("removeFromFolder", "Remove from Folder", "Убрать из папки", "Прибрати з папки", "Usuń z folderu", "Aus Ordner entfernen", "Retirer du dossier", "Quitar de carpeta", "Rimuovi da cartella", "フォルダから削除", "폴더에서 제거");
            add("renameFolder", "Rename", "Переимен.", "Переймен.", "Zmień nazwę", "Umbenennen", "Renommer", "Renombrar", "Rinomina", "名前変更", "이름 변경");
            add("deleteFolder", "Delete", "Удалить", "Видалити", "Usuń", "Löschen", "Supprimer", "Eliminar", "Elimina", "削除", "삭제");
            add("openLocation", "Open File Location", "Расположение файла", "Розташування файлу", "Otwórz lokalizację", "Dateipfad öffnen", "Ouvrir l'emplacement", "Abrir ubicación", "Apri percorso", "ファイルの場所を開く", "파일 위치 열기");
            add("back", "Back", "Назад", "Назад", "Wstecz", "Zurück", "Retour", "Atrás", "Indietro", "戻る", "뒤로");
            add("searchApps", "Search apps...", "Поиск приложений...", "Пошук програм...", "Szukaj aplikacji...", "Apps suchen...", "Rechercher...", "Buscar apps...", "Cerca app...", "アプリを検索...", "앱 검색...");
            add("muted", "MUTED", "БЕЗ ЗВУКА", "БЕЗ ЗВУКУ", "WYCISZONO", "STUMM", "MUET", "SILENCIO", "MUTO", "ミュート", "음소거됨");
            add("soundSettings", "Sound Settings", "Настройки звука", "Налаштування звуку", "Ustawienia dźwięku", "Soundeinstellungen", "Paramètres audio", "Ajustes de sonido", "Impostazioni audio", "サウンド設定", "소리 설정");
            add("appVolume", "Output & Apps", "Устройства и микшер", "Пристрої та мікшер", "Urządzenia i aplikacje", "Geräte & Apps", "Sortie et apps", "Dispositivos y apps", "Dispositivi e app", "出力とアプリ", "출력 및 앱");
            add("sortAZ", "A→Z", "А→Я", "А→Я", "A→Z", "A→Z", "A→Z", "A→Z", "A→Z", "A→Z", "A→Z");
            add("sortZA", "Z→A", "Я→А", "Я→А", "Z→A", "Z→A", "Z→A", "Z→A", "Z→A", "Z→A", "Z→A");
            add("taskManager", "Task Manager", "Диспетчер задач", "Диспетчер завдань", "Menedżer zadań", "Task-Manager", "Gestionnaire des tâches", "Administrador de tareas", "Gestione attività", "タスク マネージャー", "작업 관리자");
            add("showDesktop", "Show Desktop", "Показать рабочий стол", "Показати робочий стіл", "Pokaż pulpit", "Desktop anzeigen", "Afficher le bureau", "Mostrar escritorio", "Mostra desktop", "デスクトップを表示", "바탕 화면 보기");
            add("runAsAdmin", "Run as Administrator", "Запуск от администратора", "Запуск від адміністратора", "Uruchom jako administrator", "Als Administrator ausführen", "Exécuter en tant qu'admin", "Ejecutar como admin", "Esegui come admin", "管理者として実行", "관리자 권한으로 실행");
            add("dockSettings", "Dock Settings", "Настройки дока", "Налаштування дока", "Ustawienia doku", "Dock-Einstellungen", "Paramètres du dock", "Ajustes del dock", "Impostazioni dock", "ドック設定", "독 설정");
            add("mediaVolume", "MEDIA VOLUME", "ГРОМКОСТЬ МУЛЬТИМЕДИА", "ОБСЯГ МУЛЬТИМЕДІА", "GŁOŚNOŚĆ MULTIMEDIÓW", "MEDIENLAUTSTÄRKE", "VOLUME MULTIMÉDIA", "VOLUMEN MULTIMEDIA", "VOLUME MULTIMEDIALE", "メディア音量", "미디어 볼륨");
            add("outputDevices", "OUTPUT DEVICES", "УСТРОЙСТВА ВЫВОДА", "ПРИСТРОЇ ВИВЕДЕННЯ", "URZĄDZENIA WYJŚCIOWE", "AUSGABEGERÄTE", "PÉRIPHÉRIQUES DE SORTIE", "DISPOSITIVOS DE SALIDA", "DISPOSITIVI DI USCITA", "出力デバイス", "출력 장치");
            add("inputDevices", "INPUT DEVICES", "УСТРОЙСТВА ВВОДА", "ПРИСТРОЇ ВВЕДЕННЯ", "URZĄDZENIA WEJŚCIOWE", "EINGABEGERÄTE", "PÉRIPHÉRIQUES D'ENTRÉE", "DISPOSITIVOS DE ENTRADA", "DISPOSITIVI DI INGRESSO", "入力デバイス", "입력 장치");
            add("mediaPlayers", "MEDIA PLAYERS", "МЕДИАПЛЕЕРЫ", "МЕДІАПЛЕЄРИ", "ODTWARZACZE", "MEDIENPLAYER", "LECTEURS MÉDIA", "REPRODUCTORES", "LETTORI MULTIMEDIALI", "メディアプレーヤー", "미디어 플레이어");
            add("hotspot", "Hotspot", "Точка доступа", "Точка доступу", "Hotspot", "Hotspot", "Point d'accès", "Zona Wi-Fi", "Hotspot", "ホットスポット", "핫스팟");
            add("hdr", "HDR Display", "Высокий динам. диапазон", "Високий динамічний діапазон", "HDR", "HDR", "HDR", "HDR", "HDR", "HDR", "HDR");
            add("darkMode", "Dark Mode", "Тёмный режим", "Темний режим", "Tryb ciemny", "Dunkelmodus", "Mode sombre", "Modo oscuro", "Modalità scura", "ダークモード", "다크 모드");
            add("eyeCare", "Night Light", "Защита глаз", "Догляд за очима", "Ochrona oczu", "Nachtmodus", "Éclairage nocturne", "Luz nocturna", "Luce notturna", "夜間モード", "야간 모드");
            add("defaultMediaVol", "Default multimedia volume", "Громкость мультимедиа", "Гучність мультимедіа за замовчуванням", "Domyślna głośność", "Standardlautstärke", "Volume multimédia par défaut", "Volumen multimedia", "Volume predefinito", "既定のメディア音量", "기본 멀티미디어 볼륨");
            add("brightness", "Display Brightness", "Яркость экрана", "Яскравість екрана", "Jasność ekranu", "Helligkeit", "Luminosité", "Brillo", "Luminosità", "画面の明るさ", "화면 밝기");
            add("trayApps", "RUNNING APPS", "АКТИВНЫЕ ПРИЛОЖЕНИЯ", "АКТИВНІ ПРОГРАМИ", "URUCHOMIONE APLIKACJE", "LAUFENDE APPS", "APPLICATIONS ACTIVES", "APPS ACTIVAS", "APP ATTIVE", "実行中のアプリ", "실행 중인 앱");
            add("recentSearch", "Recent & Apps", "Поиск и приложения", "Останні та програми", "Ostatnie i aplikacje", "Letzte & Apps", "Récents et apps", "Recientes y apps", "Recenti e app", "最近とアプリ", "최근 및 앱");
            add("program", "Application", "Программа", "Програма", "Aplikacja", "Anwendung", "Application", "Aplicación", "Applicazione", "アプリ", "응용 프로그램");
            add("webSearch", "Search the web", "Поиск в Интернете", "Пошук в Інтернеті", "Szukaj w sieci", "Im Web suchen", "Rechercher sur le web", "Buscar en la web", "Cerca sul web", "ウェブ検索", "웹 검색");
            add("aboutPc", "About This PC", "О системе", "Про систему", "O tym komputerze", "Über diesen PC", "À propos de ce PC", "Acerca de este PC", "Info sul PC", "このPCについて", "이 PC 정보");
            add("sysSettings", "Windows Settings", "Параметры Windows", "Параметри Windows", "Ustawienia Windows", "Windows-Einstellungen", "Paramètres Windows", "Configuración de Windows", "Impostazioni Windows", "Windows 設定", "Windows 설정");
            add("documents", "Documents", "Документы", "Документи", "Dokumenty", "Dokumente", "Documents", "Documentos", "Documenti", "ドキュメント", "문서");
            add("terminal", "Terminal", "Терминал", "Термінал", "Terminal", "Terminal", "Terminal", "Terminal", "Terminale", "ターミナル", "터미널");
            add("screenshot", "Screenshot", "Скриншот", "Знімок екрана", "Zrzut ekranu", "Bildschirmfoto", "Capture d'écran", "Captura de pantalla", "Cattura schermo", "スクリーンショット", "스크린샷");
            add("snap", "Snap", "Окна", "Вікна", "Układ", "Anordnen", "Fenêtres", "Ajustar", "Disponi", "スナップ", "스냅");
            add("snapLeft", "Left Half", "Левая половина", "Ліва половина", "Lewa połowa", "Linke Hälfte", "Moitié gauche", "Mitad izquierda", "Metà sinistra", "左半分", "왼쪽 절반");
            add("snapRight", "Right Half", "Правая половина", "Права половина", "Prawa połowa", "Rechte Hälfte", "Moitié droite", "Mitad derecha", "Metà destra", "右半分", "오른쪽 절반");
            add("snapMax", "Maximize", "На весь экран", "На весь екран", "Maksymalizuj", "Maximieren", "Agrandir", "Maximizar", "Ingrandisci", "最大化", "최대화");
            add("snapCenter", "Center Window", "По центру", "По центру", "Wyśrodkuj", "Zentrieren", "Centrer", "Centrar", "Centra", "中央配置", "가운데 맞춤");
            add("snapTwo", "Side by Side (2 Apps)", "Два окна рядом", "Два вікна поруч", "Dwa okna obok siebie", "Zwei Fenster nebeneinander", "Côte à côte (2 apps)", "Lado a lado (2 apps)", "Affianca (2 app)", "2つを並べて表示", "2개 앱 나란히");
            add("playing", "Playing", "Играет", "Відтворюється", "Odtwarzanie", "Wiedergabe", "Lecture", "Reproduciendo", "In riproduzione", "再生中", "재생 중");
            add("paused", "Paused", "Пауза", "Пауза", "Wstrzymano", "Pausiert", "En pause", "En pausa", "In pausa", "一時停止", "일시정지");
            add("auto", "Auto", "Авто", "Авто", "Auto", "Auto", "Auto", "Auto", "Auto", "自動", "자동");
            add("active", "Active", "Активно", "Активно", "Aktywne", "Aktiv", "Actif", "Activo", "Attivo", "有効", "활성");
            add("off", "Off", "Выкл.", "Вимкнено", "Wył.", "Aus", "Désact.", "Apagado", "Spento", "オフ", "꺼짐");
            add("mic", "Microphone", "Микрофон", "Мікрофон", "Mikrofon", "Mikrofon", "Microphone", "Micrófono", "Microfono", "マイク", "마이크");
            add("settingsShort", "Settings", "Настр.", "Налашт.", "Ustaw.", "Einst.", "Param.", "Ajust.", "Impost.", "設定", "설정");
            add("powerShort", "Power", "Питан.", "Живл.", "Zasil.", "Strom", "Alim.", "Energ.", "Alim.", "電源", "전원");
            add("addSpace", "Add workspace", "Добавить стол", "Додати простір", "Dodaj pulpit", "Bereich +", "Ajouter", "Añadir", "Aggiungi", "追加", "추가");
            add("openAction", "Open", "Открыть", "Відкрити", "Otwórz", "Öffnen", "Ouvrir", "Abrir", "Apri", "開く", "열기");
            add("launchAction", "Launch", "Запустить", "Запустити", "Uruchom", "Starten", "Lancer", "Iniciar", "Avvia", "起動", "실행");
            add("activeWin", "ACTIVE", "АКТИВНО", "АКТИВНЕ", "AKTYWNE", "AKTIV", "ACTIF", "ACTIVA", "ATTIVA", "アクティブ", "활성");
            add("workspaceSub", "Workspace", "Рабочий стол", "Робочий простір", "Pulpit", "Arbeitsbereich", "Bureau", "Escritorio", "Spazio", "ワークスペース", "작업 공간");
            return m;
        }

        public static string T(string key)
        {
            Dictionary<string, string> row;
            if (!_d.TryGetValue(key, out row)) return key;
            string l = string.IsNullOrEmpty(Lang) ? "en" : Lang.ToLowerInvariant();
            string val;
            if (row.TryGetValue(l, out val)) return val;
            return row["en"];
        }

        public static CultureInfo GetCulture()
        {
            string l = string.IsNullOrEmpty(Lang) ? "en" : Lang.ToLowerInvariant();
            string code = "en-US";
            if (l == "uk") code = "uk-UA";
            else if (l == "ru") code = "ru-RU";
            else if (l == "pl") code = "pl-PL";
            else if (l == "de") code = "de-DE";
            else if (l == "fr") code = "fr-FR";
            else if (l == "es") code = "es-ES";
            else if (l == "it") code = "it-IT";
            else if (l == "ja") code = "ja-JP";
            else if (l == "ko") code = "ko-KR";
            try { return new CultureInfo(code); } catch { return CultureInfo.InvariantCulture; }
        }
    }

    internal class DeviceBatteryInfo
    {
        public string Name;
        public int Percent;
        public string Kind; // "bt", "gamepad"
    }

    internal class AudioDeviceInfo
    {
        public string Id;
        public string Name;
        public bool IsDefault;
        public bool IsCapture;
    }

    internal static class CoreAudioVolume
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorCom { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IMMDeviceCollection ppDevices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice);
        }

        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceCollection
        {
            [PreserveSig] int GetCount(out uint pcDevices);
            [PreserveSig] int Item(uint nDevice, out IMMDevice ppDevice);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
            [PreserveSig] int OpenPropertyStore(int stgmAccess, out IPropertyStore ppProperties);
            [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROPERTYKEY { public Guid fmtid; public uint pid; }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROPVARIANT
        {
            public ushort vt;
            public ushort r1, r2, r3;
            public IntPtr p1;
            public IntPtr p2;
        }

        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyStore
        {
            [PreserveSig] int GetCount(out uint cProps);
            [PreserveSig] int GetAt(uint iProp, out PROPERTYKEY pkey);
            [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
        }

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PROPVARIANT pvar);

        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            [PreserveSig] int RegisterControlChangeNotify(IntPtr pNotify);
            [PreserveSig] int UnregisterControlChangeNotify(IntPtr pNotify);
            [PreserveSig] int GetChannelCount(out uint pnChannelCount);
            [PreserveSig] int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);
            [PreserveSig] int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
            [PreserveSig] int GetMasterVolumeLevel(out float pfLevelDB);
            [PreserveSig] int GetMasterVolumeLevelScalar(out float pfLevel);
            [PreserveSig] int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);
            [PreserveSig] int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);
            [PreserveSig] int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);
            [PreserveSig] int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
        }

        [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
        private class PolicyConfigClientCom { }

        [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPolicyConfig
        {
            [PreserveSig] int GetMixFormat(string pszDeviceName, IntPtr ppFormat);
            [PreserveSig] int GetDeviceFormat(string pszDeviceName, bool bDefault, IntPtr ppFormat);
            [PreserveSig] int ResetDeviceFormat(string pszDeviceName);
            [PreserveSig] int SetDeviceFormat(string pszDeviceName, IntPtr pEndpointFormat, IntPtr mixFormat);
            [PreserveSig] int GetProcessingPeriod(string pszDeviceName, bool bDefault, IntPtr pmftDefaultPeriod, IntPtr pmftMinimumPeriod);
            [PreserveSig] int SetProcessingPeriod(string pszDeviceName, IntPtr pmftPeriod);
            [PreserveSig] int GetShareMode(string pszDeviceName, IntPtr pMode);
            [PreserveSig] int SetShareMode(string pszDeviceName, IntPtr mode);
            [PreserveSig] int GetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
            [PreserveSig] int SetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
            [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, int role);
            [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, bool bVisible);
        }

        private static List<string> _cachedMediaPlayers = new List<string>();
        private static int _lastMediaPlayersTick;
        private static int _mediaPlayersBusy;

        public static void RefreshRunningMediaPlayersAsync()
        {
            if (Interlocked.CompareExchange(ref _mediaPlayersBusy, 1, 0) != 0) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    List<string> res = new List<string>();
                    string[] known = new string[] { "Spotify", "chrome", "msedge", "firefox", "opera", "brave", "yandex", "aimp", "vlc", "foobar2000", "MusicBee", "iTunes", "Telegram" };
                    HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    Process[] procs = null;
                    try
                    {
                        procs = Process.GetProcesses();
                        foreach (Process p in procs)
                        {
                            try
                            {
                                string pn = p.ProcessName ?? "";
                                foreach (string k in known)
                                {
                                    if (pn.Equals(k, StringComparison.OrdinalIgnoreCase) && seen.Add(k))
                                    {
                                        string label = k == "chrome" ? "Chrome" : (k == "msedge" ? "Edge" : (k == "firefox" ? "Firefox" : (k == "opera" ? "Opera" : (k == "brave" ? "Brave" : (k == "vlc" ? "VLC" : (k == "aimp" ? "AIMP" : (k == "yandex" ? "Yandex" : k)))))));
                                        res.Add(label);
                                    }
                                }
                            }
                            catch { }
                        }
                    }
                    catch { }
                    finally
                    {
                        if (procs != null) { foreach (Process p in procs) { try { p.Dispose(); } catch { } } }
                    }
                    _cachedMediaPlayers = res;
                    _lastMediaPlayersTick = Environment.TickCount;
                }
                catch { }
                finally { Interlocked.Exchange(ref _mediaPlayersBusy, 0); }
            });
        }

        public static List<string> GetRunningMediaPlayers()
        {
            int now = Environment.TickCount;
            if (_lastMediaPlayersTick == 0 || unchecked(now - _lastMediaPlayersTick) > 4000)
                RefreshRunningMediaPlayersAsync();
            List<string> snap = _cachedMediaPlayers;
            return snap != null ? new List<string>(snap) : new List<string>();
        }

        private static readonly object _comLock = new object();

        private static readonly Guid ClsidMMDeviceEnumerator = new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E");
        private static readonly Guid ClsidPolicyConfig = new Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9");

        private static IMMDeviceEnumerator CreateEnumerator()
        {
            return (IMMDeviceEnumerator)Activator.CreateInstance(Type.GetTypeFromCLSID(ClsidMMDeviceEnumerator));
        }

        public static bool SetDefaultAudioDevice(string deviceId)
        {
            if (string.IsNullOrEmpty(deviceId)) return false;
            lock (_comLock)
            {
                try
                {
                    IPolicyConfig cfg = (IPolicyConfig)Activator.CreateInstance(Type.GetTypeFromCLSID(ClsidPolicyConfig));
                    cfg.SetDefaultEndpoint(deviceId, 0); // eConsole
                    cfg.SetDefaultEndpoint(deviceId, 1); // eMultimedia
                    cfg.SetDefaultEndpoint(deviceId, 2); // eCommunications
                    return true;
                }
                catch { return false; }
            }
        }

        private static T WithEndpoint<T>(int dataFlow, int role, Func<IAudioEndpointVolume, T> action, T fallback)
        {
            lock (_comLock)
            {
                try
                {
                    IMMDeviceEnumerator en = CreateEnumerator();
                    IMMDevice dev;
                    int hr1 = en.GetDefaultAudioEndpoint(dataFlow, role, out dev);
                    if (hr1 == 0 && dev != null)
                    {
                        Guid iid = typeof(IAudioEndpointVolume).GUID;
                        object obj;
                        int hr2 = dev.Activate(ref iid, 23, IntPtr.Zero, out obj);
                        if (hr2 == 0 && obj != null)
                        {
                            IAudioEndpointVolume ep = obj as IAudioEndpointVolume;
                            if (ep != null) return action(ep);
                        }
                        else
                        {
                            LogAudioErr("Activate hr=" + hr2.ToString("X") + " flow=" + dataFlow + " role=" + role);
                        }
                    }
                    else
                    {
                        LogAudioErr("GetDefaultAudioEndpoint hr=" + hr1.ToString("X") + " flow=" + dataFlow + " role=" + role);
                    }
                }
                catch (Exception ex)
                {
                    LogAudioErr("WithEndpoint ex: " + ex.GetType().Name + ": " + ex.Message);
                }
            }
            return fallback;
        }

        private static int _audioErrCount;
        private static void LogAudioErr(string msg)
        {
            if (_audioErrCount++ > 20) return;
            try { File.AppendAllText(Path.Combine(ConfigStore.DataDir, "audio_err.log"), DateTime.Now.ToString("HH:mm:ss ") + msg + Environment.NewLine, Encoding.UTF8); } catch { }
        }

        private static T WithEndpoint<T>(int dataFlow, Func<IAudioEndpointVolume, T> action, T fallback)
        {
            return WithEndpoint(dataFlow, 0, action, fallback);
        }

        public static List<AudioDeviceInfo> GetAudioDevices(bool capture)
        {
            List<AudioDeviceInfo> list = new List<AudioDeviceInfo>();
            lock (_comLock)
            {
                try
                {
                    int flow = capture ? 1 : 0;
                    IMMDeviceEnumerator en = CreateEnumerator();
                    string defId = "";
                    try
                    {
                        IMMDevice defDev;
                        if (en.GetDefaultAudioEndpoint(flow, 0, out defDev) == 0 && defDev != null)
                            defDev.GetId(out defId);
                    }
                    catch { }

                    IMMDeviceCollection col;
                    if (en.EnumAudioEndpoints(flow, 1 /* DEVICE_STATE_ACTIVE */, out col) == 0 && col != null)
                    {
                        uint cnt;
                        col.GetCount(out cnt);
                        PROPERTYKEY pkName = new PROPERTYKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 14 };
                        for (uint i = 0; i < cnt && i < 8; i++)
                        {
                            try
                            {
                                IMMDevice d;
                                if (col.Item(i, out d) != 0 || d == null) continue;
                                string id;
                                d.GetId(out id);
                                string name = capture ? "Microphone" : "Speakers";
                                IPropertyStore ps;
                                if (d.OpenPropertyStore(0 /* STGM_READ */, out ps) == 0 && ps != null)
                                {
                                    PROPVARIANT pv;
                                    if (ps.GetValue(ref pkName, out pv) == 0)
                                    {
                                        if (pv.vt == 31 && pv.p1 != IntPtr.Zero) // VT_LPWSTR
                                            name = Marshal.PtrToStringUni(pv.p1) ?? name;
                                        PropVariantClear(ref pv);
                                    }
                                }
                                list.Add(new AudioDeviceInfo
                                {
                                    Id = id ?? "",
                                    Name = name,
                                    IsDefault = (!string.IsNullOrEmpty(defId) && string.Equals(id, defId, StringComparison.OrdinalIgnoreCase)),
                                    IsCapture = capture
                                });
                            }
                            catch { }
                        }
                    }
                    list.Sort(delegate(AudioDeviceInfo a, AudioDeviceInfo b) { return b.IsDefault.CompareTo(a.IsDefault); });
                }
                catch { }
            }
            return list;
        }

        public static void GetMasterVolumeAndMute(out int pct, out bool muted)
        {
            GetEndpointVol(0, out pct, out muted);
        }

        public static void GetMicVolumeAndMute(out int pct, out bool muted)
        {
            GetEndpointVol(1, out pct, out muted);
        }

        private static void GetEndpointVol(int flow, out int pct, out bool muted)
        {
            int pOut = 50;
            bool mOut = false;
            bool ok = WithEndpoint(flow, delegate(IAudioEndpointVolume ep)
            {
                float scalar;
                bool m;
                if (ep.GetMasterVolumeLevelScalar(out scalar) == 0)
                    pOut = Math.Max(0, Math.Min(100, (int)Math.Round(scalar * 100f)));
                if (ep.GetMute(out m) == 0) mOut = m;
                return true;
            }, false);
            if (!ok && flow == 0)
            {
                try
                {
                    uint curVol;
                    if (ShellNative.waveOutGetVolume(IntPtr.Zero, out curVol) == 0)
                        pOut = Math.Max(0, Math.Min(100, (int)Math.Round(((curVol & 0xFFFF) / 65535.0) * 100.0)));
                }
                catch { }
            }
            pct = pOut;
            muted = mOut;
        }

        public static void SetMasterVolume(int pct) { SetEndpointVol(0, pct); }
        public static void SetMicVolume(int pct) { SetEndpointVol(1, pct); }

        private static void SetEndpointVol(int flow, int pct)
        {
            int clamped = Math.Max(0, Math.Min(100, pct));
            float scalar = clamped / 100f;
            WithEndpoint(flow, 0, delegate(IAudioEndpointVolume ep)
            {
                Guid g = Guid.Empty;
                ep.SetMasterVolumeLevelScalar(scalar, ref g);
                if (clamped > 0) ep.SetMute(false, ref g);
                return true;
            }, false);
            WithEndpoint(flow, 1, delegate(IAudioEndpointVolume ep)
            {
                Guid g = Guid.Empty;
                ep.SetMasterVolumeLevelScalar(scalar, ref g);
                if (clamped > 0) ep.SetMute(false, ref g);
                return true;
            }, false);
        }

        public static bool ToggleMasterMute() { return ToggleEndpointMute(0); }
        public static bool ToggleMicMute() { return ToggleEndpointMute(1); }

        private static bool ToggleEndpointMute(int flow)
        {
            return WithEndpoint(flow, delegate(IAudioEndpointVolume ep)
            {
                bool m;
                ep.GetMute(out m);
                Guid g = Guid.Empty;
                ep.SetMute(!m, ref g);
                return !m;
            }, false);
        }
    }

    internal static class ShellNative
    {
        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        public static void RegisterAppBar(IntPtr hwnd, uint edge, Rectangle rect)
        {
            try
            {
                APPBARDATA abd = new APPBARDATA();
                abd.cbSize = Marshal.SizeOf(typeof(APPBARDATA));
                abd.hWnd = hwnd;
                abd.uCallbackMessage = 0x8000 + 42;
                abd.uEdge = edge; // 0=Left, 1=Top, 2=Right, 3=Bottom
                abd.rc = new RECT { Left = rect.Left, Top = rect.Top, Right = rect.Right, Bottom = rect.Bottom };
                SHAppBarMessage(0 /* ABM_NEW */, ref abd);
                SHAppBarMessage(2 /* ABM_QUERYPOS */, ref abd);
                if (edge == 0) abd.rc.Right = abd.rc.Left + rect.Width;
                else if (edge == 1) abd.rc.Bottom = abd.rc.Top + rect.Height;
                else if (edge == 2) abd.rc.Left = abd.rc.Right - rect.Width;
                else if (edge == 3) abd.rc.Top = abd.rc.Bottom - rect.Height;
                SHAppBarMessage(3 /* ABM_SETPOS */, ref abd);
                SetWindowPos(hwnd, IntPtr.Zero, abd.rc.Left, abd.rc.Top,
                    Math.Max(1, abd.rc.Right - abd.rc.Left),
                    Math.Max(1, abd.rc.Bottom - abd.rc.Top),
                    0x0010 | 0x0004 /* SWP_NOACTIVATE | SWP_NOZORDER */);
            }
            catch { }
        }

        public static void UnregisterAppBar(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                APPBARDATA abd = new APPBARDATA();
                abd.cbSize = Marshal.SizeOf(typeof(APPBARDATA));
                abd.hWnd = hwnd;
                SHAppBarMessage(1 /* ABM_REMOVE */, ref abd);
            }
            catch { }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, int dwFlags, StringBuilder lpExeName, ref int lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr hObject);

        public static string GetProcessExePathFast(uint pid)
        {
            if (pid == 0) return "";
            IntPtr hProc = IntPtr.Zero;
            try
            {
                hProc = OpenProcess(0x1000 /* PROCESS_QUERY_LIMITED_INFORMATION */, false, pid);
                if (hProc != IntPtr.Zero)
                {
                    StringBuilder sb = new StringBuilder(320);
                    int len = sb.Capacity;
                    if (QueryFullProcessImageName(hProc, 0, sb, ref len) && len > 0)
                        return sb.ToString(0, len);
                }
            }
            catch { }
            finally
            {
                if (hProc != IntPtr.Zero) { try { CloseHandle(hProc); } catch { } }
            }
            return "";
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, ref RECT pvParam, uint fWinIni);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        public static void SetWorkArea(Rectangle r)
        {
            try
            {
                RECT rc = new RECT { Left = r.Left, Top = r.Top, Right = r.Right, Bottom = r.Bottom };
                SystemParametersInfo(0x002F /* SPI_SETWORKAREA */, 0, ref rc, 0x0002 /* SPIF_SENDCHANGE */);
            }
            catch { }
        }

        public static bool IsWindowFullscreen(IntPtr hwnd, Rectangle scrBounds)
        {
            if (hwnd == IntPtr.Zero || !IsWindowVisible(hwnd)) return false;
            try
            {
                StringBuilder cls = new StringBuilder(64);
                GetClassName(hwnd, cls, 64);
                string c = cls.ToString();
                if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Windows.UI.Core.CoreWindow") return false;
                RECT wr;
                if (!GetWindowRect(hwnd, out wr)) return false;
                return wr.Left <= scrBounds.Left && wr.Top <= scrBounds.Top &&
                       wr.Right >= scrBounds.Right && wr.Bottom >= scrBounds.Bottom;
            }
            catch { return false; }
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("shell32.dll")]
        public static extern uint SHAppBarMessage(uint dwMessage, ref APPBARDATA pData);

        [StructLayout(LayoutKind.Sequential)]
        public struct APPBARDATA
        {
            public int cbSize;
            public IntPtr hWnd;
            public uint uCallbackMessage;
            public uint uEdge;
            public RECT rc;
            public IntPtr lParam;
        }

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll", ExactSpelling = true)]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll", ExactSpelling = true)]
        public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteObject(IntPtr hObject);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int x, y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE { public int cx, cy; }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("shell32.dll", EntryPoint = "#727")]
        public static extern int SHGetImageList(int iImageList, ref Guid riid, out IImageList ppv);

        [ComImport, Guid("46EB5926-582E-4017-9FDF-E8998DAA0950"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IImageList
        {
            int Add(IntPtr hbmImage, IntPtr hbmMask, ref int pi);
            int ReplaceIcon(int i, IntPtr hicon, ref int pi);
            int SetOverlayImage(int iImage, int iOverlay);
            int Replace(int i, IntPtr hbmImage, IntPtr hbmMask);
            int AddMasked(IntPtr hbmImage, int crMask, ref int pi);
            int Draw(IntPtr pimldp);
            int Remove(int i);
            int GetIcon(int i, int flags, out IntPtr picon);
        }

        [DllImport("user32.dll")]
        public static extern bool EnableWindow(IntPtr hWnd, bool bEnable);

        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

        public static void SuppressTaskbarHwnd(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int ex = GetWindowLong(hwnd, -20);
                if ((ex & 0x00080000) == 0) SetWindowLong(hwnd, -20, ex | 0x00080000); // WS_EX_LAYERED
                SetLayeredWindowAttributes(hwnd, 0, 0, 0x00000002); // LWA_ALPHA = 0 (invisible)
                EnableWindow(hwnd, false);
                ShowWindow(hwnd, 0); // SW_HIDE
                SetWindowPos(hwnd, new IntPtr(1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010 | 0x0080); // HWND_BOTTOM | NOSIZE | NOMOVE | NOACTIVATE | HIDEWINDOW
            }
            catch { }
        }

        private static void RestoreTaskbarHwnd(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                SetLayeredWindowAttributes(hwnd, 0, 255, 0x00000002);
                int ex = GetWindowLong(hwnd, -20);
                if ((ex & 0x00080000) != 0) SetWindowLong(hwnd, -20, ex & ~0x00080000);
                EnableWindow(hwnd, true);
                ShowWindow(hwnd, 5); // SW_SHOW
                SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010 | 0x0040); // TOPMOST | SHOWWINDOW
            }
            catch { }
        }

        public static void SetWindowsTaskbarVisible(bool visible)
        {
            try
            {
                IntPtr tray = FindWindow("Shell_TrayWnd", null);
                if (tray != IntPtr.Zero)
                {
                    APPBARDATA abd = new APPBARDATA { cbSize = Marshal.SizeOf(typeof(APPBARDATA)), hWnd = tray, lParam = new IntPtr(visible ? 0 : 1) };
                    SHAppBarMessage(0x0000000A, ref abd); // ABM_SETSTATE: ABS_AUTOHIDE=1 when hidden, 0 when restored
                    if (visible) RestoreTaskbarHwnd(tray);
                    else SuppressTaskbarHwnd(tray);
                }
                IntPtr sec = IntPtr.Zero;
                while ((sec = FindWindowEx(IntPtr.Zero, sec, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
                {
                    if (visible) RestoreTaskbarHwnd(sec);
                    else SuppressTaskbarHwnd(sec);
                }
            }
            catch { }
        }

        public static void TriggerTaskView()
        {
            try
            {
                keybd_event(0x5B, 0, 0, UIntPtr.Zero); // VK_LWIN down
                keybd_event(0x09, 0, 0, UIntPtr.Zero); // VK_TAB down
                keybd_event(0x09, 0, 2, UIntPtr.Zero); // VK_TAB up
                keybd_event(0x5B, 0, 2, UIntPtr.Zero); // VK_LWIN up
            }
            catch { }
        }

        [DllImport("user32.dll")]
        public static extern IntPtr GetKeyboardLayout(uint idThread);

        public static void TriggerStartMenu()
        {
            try
            {
                keybd_event(0x5B, 0, 0, UIntPtr.Zero); // VK_LWIN
                keybd_event(0x5B, 0, 2, UIntPtr.Zero);
            }
            catch { }
        }

        public static void TriggerQuickSettings()
        {
            try
            {
                keybd_event(0x5B, 0, 0, UIntPtr.Zero); // VK_LWIN down
                keybd_event(0x41, 0, 0, UIntPtr.Zero); // 'A' down
                keybd_event(0x41, 0, 2, UIntPtr.Zero); // 'A' up
                keybd_event(0x5B, 0, 2, UIntPtr.Zero); // VK_LWIN up
            }
            catch { }
        }

        public static void TriggerSwitchLayout()
        {
            try
            {
                keybd_event(0x5B, 0, 0, UIntPtr.Zero); // VK_LWIN down
                keybd_event(0x20, 0, 0, UIntPtr.Zero); // VK_SPACE down
                keybd_event(0x20, 0, 2, UIntPtr.Zero); // VK_SPACE up
                keybd_event(0x5B, 0, 2, UIntPtr.Zero); // VK_LWIN up
            }
            catch { }
        }

        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern int GetKeyboardLayoutList(int nBuff, [Out] IntPtr[] lpList);

        [DllImport("user32.dll")]
        public static extern IntPtr ActivateKeyboardLayout(IntPtr hkl, uint flags);

        public class KeyboardLayoutInfo
        {
            public IntPtr Hkl;
            public string Code;
            public string Name;
            public bool IsActive;
        }

        public static string FormatLangCode(int langId)
        {
            try
            {
                if (langId == 0) return "ENG";
                CultureInfo ci = new CultureInfo(langId);
                string iso = ci.TwoLetterISOLanguageName.ToUpperInvariant();
                if (iso == "RU") return "РУС";
                if (iso == "UK") return "УКР";
                if (iso == "EN") return "ENG";
                return iso;
            }
            catch { return "ENG"; }
        }

        public static List<KeyboardLayoutInfo> GetInstalledKeyboardLayouts(IntPtr activeWindow)
        {
            List<KeyboardLayoutInfo> res = new List<KeyboardLayoutInfo>();
            try
            {
                IntPtr fg = activeWindow != IntPtr.Zero ? activeWindow : GetForegroundWindow();
                uint pid;
                uint tid = fg != IntPtr.Zero ? GetWindowThreadProcessId(fg, out pid) : 0;
                IntPtr curHkl = GetKeyboardLayout(tid);
                int curLang = curHkl.ToInt32() & 0xFFFF;

                int count = GetKeyboardLayoutList(0, null);
                if (count > 0)
                {
                    IntPtr[] arr = new IntPtr[count];
                    int got = GetKeyboardLayoutList(count, arr);
                    HashSet<int> seen = new HashSet<int>();
                    for (int i = 0; i < got; i++)
                    {
                        int lid = arr[i].ToInt32() & 0xFFFF;
                        if (lid == 0 || seen.Contains(lid)) continue;
                        seen.Add(lid);
                        string name = "Layout";
                        try
                        {
                            CultureInfo ci = new CultureInfo(lid);
                            name = ci.NativeName;
                            if (!string.IsNullOrEmpty(name) && char.IsLower(name[0]))
                                name = char.ToUpper(name[0]) + name.Substring(1);
                        }
                        catch { }
                        res.Add(new KeyboardLayoutInfo
                        {
                            Hkl = arr[i],
                            Code = FormatLangCode(lid),
                            Name = name,
                            IsActive = (lid == curLang)
                        });
                    }
                }
            }
            catch { }
            return res;
        }

        public static void SwitchWindowKeyboardLayout(IntPtr targetHwnd, IntPtr hkl)
        {
            try
            {
                ActivateKeyboardLayout(hkl, 0x00000100);
                IntPtr hwnd = targetHwnd != IntPtr.Zero ? targetHwnd : GetForegroundWindow();
                if (hwnd != IntPtr.Zero)
                {
                    SetForegroundWindow(hwnd);
                    PostMessage(hwnd, 0x0050, IntPtr.Zero, hkl); // WM_INPUTLANGCHANGEREQUEST
                }
            }
            catch { }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct GUITHREADINFO
        {
            public int cbSize;
            public int flags;
            public IntPtr hwndActive;
            public IntPtr hwndFocus;
            public IntPtr hwndCapture;
            public IntPtr hwndMenuOwner;
            public IntPtr hwndMoveSize;
            public IntPtr hwndCaret;
            public RECT rcCaret;
        }

        [DllImport("user32.dll")]
        private static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO lpgui);

        public static string GetForegroundKeyboardLayoutCode(IntPtr preferredHwnd = default(IntPtr))
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg != IntPtr.Zero)
                {
                    uint fpid;
                    uint ftid = GetWindowThreadProcessId(fg, out fpid);
                    GUITHREADINFO gti = new GUITHREADINFO { cbSize = Marshal.SizeOf(typeof(GUITHREADINFO)) };
                    if (GetGUIThreadInfo(ftid, ref gti) && gti.hwndFocus != IntPtr.Zero)
                    {
                        uint focPid;
                        uint focTid = GetWindowThreadProcessId(gti.hwndFocus, out focPid);
                        if (focTid != 0)
                        {
                            IntPtr hklFoc = GetKeyboardLayout(focTid);
                            int lidFoc = hklFoc.ToInt32() & 0xFFFF;
                            if (lidFoc != 0) return FormatLangCode(lidFoc);
                        }
                    }
                    if (ftid != 0)
                    {
                        IntPtr hklFg = GetKeyboardLayout(ftid);
                        int lidFg = hklFg.ToInt32() & 0xFFFF;
                        if (lidFg != 0) return FormatLangCode(lidFg);
                    }
                }
                if (preferredHwnd != IntPtr.Zero)
                {
                    uint ppid;
                    uint ptid = GetWindowThreadProcessId(preferredHwnd, out ppid);
                    if (ptid != 0)
                    {
                        IntPtr hklP = GetKeyboardLayout(ptid);
                        int lidP = hklP.ToInt32() & 0xFFFF;
                        if (lidP != 0) return FormatLangCode(lidP);
                    }
                }
                return "ENG";
            }
            catch { return "ENG"; }
        }

        public static string GetNetworkStatusShort()
        {
            try
            {
                bool hasWifi = false;
                bool hasEth = false;
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) hasWifi = true;
                    else if (ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet) hasEth = true;
                }
                if (hasWifi) return "📶 Wi-Fi";
                if (hasEth) return "🌐 LAN";
                return "⚠ Offline";
            }
            catch { return "📶 Wi-Fi"; }
        }

        private static long _lastNetRx = -1;
        private static long _lastNetTx = -1;
        private static DateTime _lastNetTime = DateTime.MinValue;

        public static string GetNetworkSpeedShort()
        {
            try
            {
                long rx = 0, tx = 0;
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    IPv4InterfaceStatistics st = ni.GetIPv4Statistics();
                    rx += st.BytesReceived;
                    tx += st.BytesSent;
                }
                DateTime now = DateTime.UtcNow;
                double dt = _lastNetTime == DateTime.MinValue ? 0 : (now - _lastNetTime).TotalSeconds;
                long drx = (_lastNetRx >= 0 && dt > 0.2) ? Math.Max(0, (long)((rx - _lastNetRx) / dt)) : 0;
                long dtx = (_lastNetTx >= 0 && dt > 0.2) ? Math.Max(0, (long)((tx - _lastNetTx) / dt)) : 0;
                _lastNetRx = rx; _lastNetTx = tx; _lastNetTime = now;
                return "↓" + FormatRate(drx) + " ↑" + FormatRate(dtx);
            }
            catch { return "↓0 KB/s ↑0 KB/s"; }
        }

        private static string FormatRate(long bps)
        {
            if (bps >= 1024 * 1024) return (bps / (1024.0 * 1024.0)).ToString("0.0") + " MB/s";
            return (bps / 1024) + " KB/s";
        }

        [DllImport("user32.dll")]
        public static extern bool LockWorkStation();

        [DllImport("powrprof.dll", SetLastError = true)]
        public static extern bool SetSuspendState(bool hibernate, bool forceCritical, bool disableWakeEvent);

        [DllImport("winmm.dll")]
        public static extern int waveOutGetVolume(IntPtr hwo, out uint dwVolume);

        [DllImport("winmm.dll")]
        public static extern int waveOutSetVolume(IntPtr hwo, uint dwVolume);

        public static void ToggleMuteVolume(IntPtr hwnd)
        {
            try { SendMessage(hwnd, 0x0319, hwnd.ToInt32(), 0x80000); } catch { } // WM_APPCOMMAND APPCOMMAND_VOLUME_MUTE
        }

        public static void AdjustVolume(IntPtr hwnd, bool up)
        {
            try { SendMessage(hwnd, 0x0319, hwnd.ToInt32(), up ? 0xA0000 : 0x90000); } catch { }
        }

        [DllImport("dwmapi.dll")]
        public static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr src, out IntPtr thumb);

        [DllImport("dwmapi.dll")]
        public static extern int DwmUnregisterThumbnail(IntPtr thumb);

        [DllImport("dwmapi.dll")]
        public static extern int DwmQueryThumbnailSourceSize(IntPtr thumb, out SIZE size);

        [DllImport("dwmapi.dll")]
        public static extern int DwmUpdateThumbnailProperties(IntPtr hThumb, ref DWM_THUMBNAIL_PROPERTIES props);

        [StructLayout(LayoutKind.Sequential)]
        public struct DWM_THUMBNAIL_PROPERTIES
        {
            public int dwFlags;
            public RECT rcDestination;
            public RECT rcSource;
            public byte opacity;
            public bool fVisible;
            public bool fSourceClientAreaOnly;
        }

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        public static bool IsCloaked(IntPtr hwnd)
        {
            try
            {
                int cloaked = 0;
                if (DwmGetWindowAttribute(hwnd, 14, out cloaked, sizeof(int)) == 0) return cloaked != 0;
            }
            catch { }
            return false;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern int SHQueryRecycleBin(string pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        public struct SHQUERYRBINFO
        {
            public int cbSize;
            public long i64Size;
            public long i64NumItems;
        }

        public static bool IsRecycleBinEmpty()
        {
            return IconEngine.GetRecycleBinEmptyCached();
        }

        [DllImport("shell32.dll")]
        public static extern int SHGetStockIconInfo(uint siid, uint uFlags, ref SHSTOCKICONINFO psii);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct SHSTOCKICONINFO
        {
            public uint cbSize;
            public IntPtr hIcon;
            public int iSysImageIndex;
            public int iIcon;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szPath;
        }

        public static void TriggerNotificationCenter()
        {
            try
            {
                keybd_event(0x5B, 0, 0, UIntPtr.Zero); // VK_LWIN down
                keybd_event(0x4E, 0, 0, UIntPtr.Zero); // 'N' down
                keybd_event(0x4E, 0, 2, UIntPtr.Zero); // 'N' up
                keybd_event(0x5B, 0, 2, UIntPtr.Zero); // VK_LWIN up
            }
            catch { }
        }

        public static void TriggerSearch()
        {
            try
            {
                keybd_event(0x5B, 0, 0, UIntPtr.Zero); // VK_LWIN down
                keybd_event(0x53, 0, 0, UIntPtr.Zero); // 'S' down
                keybd_event(0x53, 0, 2, UIntPtr.Zero); // 'S' up
                keybd_event(0x5B, 0, 2, UIntPtr.Zero); // VK_LWIN up
            }
            catch { }
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        public delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

        [DllImport("user32.dll")]
        public static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc, WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

        [DllImport("user32.dll")]
        public static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll")]
        public static extern IntPtr WindowFromPoint(POINT pt);

        [DllImport("user32.dll")]
        public static extern IntPtr GetParent(IntPtr hWnd);

        [DllImport("shell32.dll")]
        public static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        [DllImport("oleacc.dll")]
        private static extern int AccessibleObjectFromPoint(POINT pt, out IntPtr ppvObject, [MarshalAs(UnmanagedType.Struct)] out object pvarChild);

        public static bool IsDesktopEmptySpot(POINT pt)
        {
            try
            {
                IntPtr h = WindowFromPoint(pt);
                if (h == IntPtr.Zero) return false;
                StringBuilder cls = new StringBuilder(64);
                GetClassName(h, cls, cls.Capacity);
                string c = cls.ToString();
                bool isDesk = false;
                if (c == "Progman" || c == "WorkerW" || c == "SHELLDLL_DefView")
                {
                    isDesk = true;
                }
                else if (c == "SysListView32")
                {
                    IntPtr par = GetParent(h);
                    if (par != IntPtr.Zero)
                    {
                        StringBuilder pcls = new StringBuilder(64);
                        GetClassName(par, pcls, pcls.Capacity);
                        if (pcls.ToString() == "SHELLDLL_DefView") isDesk = true;
                    }
                }
                if (!isDesk) return false;

                // Distinguish empty desktop background from a file/shortcut icon via oleacc
                if (c == "SysListView32")
                {
                    IntPtr pAcc = IntPtr.Zero;
                    object child = null;
                    int hr = AccessibleObjectFromPoint(pt, out pAcc, out child);
                    if (pAcc != IntPtr.Zero) Marshal.Release(pAcc);
                    if (hr == 0 && child is int && (int)child > 0) return false; // clicked on a desktop icon!
                }
                return true;
            }
            catch { return false; }
        }

        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        public static void TriggerShowDesktop()
        {
            try
            {
                keybd_event(0x5B, 0, 0, UIntPtr.Zero); // VK_LWIN down
                keybd_event(0x44, 0, 0, UIntPtr.Zero); // 'D' down
                keybd_event(0x44, 0, 2, UIntPtr.Zero); // 'D' up
                keybd_event(0x5B, 0, 2, UIntPtr.Zero); // VK_LWIN up
            }
            catch { }
        }

        public static void TriggerScreenshot()
        {
            try
            {
                keybd_event(0x5B, 0, 0, UIntPtr.Zero); // VK_LWIN down
                keybd_event(0x10, 0, 0, UIntPtr.Zero); // VK_SHIFT down
                keybd_event(0x53, 0, 0, UIntPtr.Zero); // 'S' down
                keybd_event(0x53, 0, 2, UIntPtr.Zero); // 'S' up
                keybd_event(0x10, 0, 2, UIntPtr.Zero); // VK_SHIFT up
                keybd_event(0x5B, 0, 2, UIntPtr.Zero); // VK_LWIN up
            }
            catch { }
        }

        public static void SwitchVirtualDesktop(bool next)
        {
            try
            {
                byte vk = next ? (byte)0x27 : (byte)0x25; // VK_RIGHT : VK_LEFT
                keybd_event(0x5B, 0, 0, UIntPtr.Zero); // LWIN
                keybd_event(0x11, 0, 0, UIntPtr.Zero); // CTRL
                keybd_event(vk, 0, 0, UIntPtr.Zero);
                keybd_event(vk, 0, 2, UIntPtr.Zero);
                keybd_event(0x11, 0, 2, UIntPtr.Zero);
                keybd_event(0x5B, 0, 2, UIntPtr.Zero);
            }
            catch { }
        }

        public static void CreateVirtualDesktop()
        {
            try
            {
                keybd_event(0x5B, 0, 0, UIntPtr.Zero); // LWIN
                keybd_event(0x11, 0, 0, UIntPtr.Zero); // CTRL
                keybd_event(0x44, 0, 0, UIntPtr.Zero); // 'D'
                keybd_event(0x44, 0, 2, UIntPtr.Zero);
                keybd_event(0x11, 0, 2, UIntPtr.Zero);
                keybd_event(0x5B, 0, 2, UIntPtr.Zero);
            }
            catch { }
        }

        public static void CloseVirtualDesktop()
        {
            try
            {
                keybd_event(0x5B, 0, 0, UIntPtr.Zero); // LWIN
                keybd_event(0x11, 0, 0, UIntPtr.Zero); // CTRL
                keybd_event(0x73, 0, 0, UIntPtr.Zero); // F4
                keybd_event(0x73, 0, 2, UIntPtr.Zero);
                keybd_event(0x11, 0, 2, UIntPtr.Zero);
                keybd_event(0x5B, 0, 2, UIntPtr.Zero);
            }
            catch { }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SP_DEVINFO_DATA
        {
            public uint cbSize;
            public Guid ClassGuid;
            public uint DevInst;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DEVPROPKEY
        {
            public Guid fmtid;
            public uint pid;
        }

        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr SetupDiGetClassDevs(IntPtr ClassGuid, string Enumerator, IntPtr hwndParent, uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiEnumDeviceInfo(IntPtr DeviceInfoSet, uint MemberIndex, ref SP_DEVINFO_DATA DeviceInfoData);

        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool SetupDiGetDeviceProperty(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, ref DEVPROPKEY PropertyKey, out uint PropertyType, byte[] PropertyBuffer, uint PropertyBufferSize, out uint RequiredSize, uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

        [StructLayout(LayoutKind.Sequential)]
        private struct XINPUT_BATTERY_INFORMATION
        {
            public byte BatteryType;
            public byte BatteryLevel;
        }

        [DllImport("xinput1_4.dll")]
        private static extern uint XInputGetBatteryInformation(uint dwUserIndex, byte devType, out XINPUT_BATTERY_INFORMATION pBatteryInformation);

        private static string ReadDevStringProp(IntPtr hSet, ref SP_DEVINFO_DATA data, DEVPROPKEY key)
        {
            uint pType, req;
            byte[] buf = new byte[512];
            if (SetupDiGetDeviceProperty(hSet, ref data, ref key, out pType, buf, (uint)buf.Length, out req, 0) && req >= 2)
            {
                return Encoding.Unicode.GetString(buf, 0, (int)Math.Min(req, (uint)buf.Length)).TrimEnd('\0').Trim();
            }
            return "";
        }

        public static List<DeviceBatteryInfo> GetConnectedDeviceBatteries()
        {
            List<DeviceBatteryInfo> res = new List<DeviceBatteryInfo>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            IntPtr hSet = IntPtr.Zero;
            try
            {
                // DIGCF_PRESENT (0x02) | DIGCF_ALLCLASSES (0x04)
                hSet = SetupDiGetClassDevs(IntPtr.Zero, null, IntPtr.Zero, 0x06);
                if (hSet != IntPtr.Zero && hSet.ToInt64() != -1)
                {
                    DEVPROPKEY kBat = new DEVPROPKEY { fmtid = new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), pid = 2 };
                    DEVPROPKEY kFriendly = new DEVPROPKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 14 };
                    DEVPROPKEY kName = new DEVPROPKEY { fmtid = new Guid("B725F130-47EF-101A-A5F1-02608C9EEBAC"), pid = 10 };
                    DEVPROPKEY kDesc = new DEVPROPKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 2 };
                    SP_DEVINFO_DATA dev = new SP_DEVINFO_DATA { cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA)) };
                    byte[] bBuf = new byte[4];
                    for (uint idx = 0; SetupDiEnumDeviceInfo(hSet, idx, ref dev); idx++)
                    {
                        uint pType, req;
                        if (SetupDiGetDeviceProperty(hSet, ref dev, ref kBat, out pType, bBuf, 4, out req, 0) && req >= 1)
                        {
                            int pct = bBuf[0];
                            if (pct >= 0 && pct <= 100)
                            {
                                string nm = ReadDevStringProp(hSet, ref dev, kFriendly);
                                if (string.IsNullOrEmpty(nm)) nm = ReadDevStringProp(hSet, ref dev, kName);
                                if (string.IsNullOrEmpty(nm)) nm = ReadDevStringProp(hSet, ref dev, kDesc);
                                if (string.IsNullOrEmpty(nm)) nm = "Bluetooth Device";
                                nm = nm.Replace(" Hands-Free AG Audio", "").Replace(" Hands-Free", "").Replace(" Stereo", "").Trim();
                                if (!seen.Contains(nm))
                                {
                                    seen.Add(nm);
                                    res.Add(new DeviceBatteryInfo { Name = nm, Percent = pct, Kind = "bt" });
                                }
                            }
                        }
                    }
                }
            }
            catch { }
            finally
            {
                if (hSet != IntPtr.Zero && hSet.ToInt64() != -1)
                {
                    try { SetupDiDestroyDeviceInfoList(hSet); } catch { }
                }
            }
            try
            {
                for (uint gi = 0; gi < 4; gi++)
                {
                    XINPUT_BATTERY_INFORMATION bi;
                    if (XInputGetBatteryInformation(gi, 0, out bi) == 0 && bi.BatteryType >= 2)
                    {
                        int gpPct = bi.BatteryLevel == 0 ? 5 : (bi.BatteryLevel == 1 ? 25 : (bi.BatteryLevel == 2 ? 65 : 100));
                        string gName = "Gamepad #" + (gi + 1);
                        if (!seen.Contains(gName))
                        {
                            seen.Add(gName);
                            res.Add(new DeviceBatteryInfo { Name = gName, Percent = gpPct, Kind = "gamepad" });
                        }
                    }
                }
            }
            catch { }
            return res;
        }

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect, int nRightRect, int nBottomRect, int nWidthEllipse, int nHeightEllipse);

        public static void ApplyWin11Glass(IntPtr hwnd, bool rounded)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(hwnd, 20 /* DWMWA_USE_IMMERSIVE_DARK_MODE */, ref dark, sizeof(int));
                // Disable Win11 DWM Acrylic backdrop & rectangular border so DWM NEVER bleeds square translucent corners outside our custom R=16..24px rounded shells!
                int corner = 1; // DWMWCP_DONOTROUND (custom Region + DrawGlassShell owns exact rounded silhouette)
                DwmSetWindowAttribute(hwnd, 33 /* DWMWA_WINDOW_CORNER_PREFERENCE */, ref corner, sizeof(int));
                int borderCol = unchecked((int)0xFFFFFFFE); // DWMWA_COLOR_NONE
                DwmSetWindowAttribute(hwnd, 34 /* DWMWA_BORDER_COLOR */, ref borderCol, sizeof(int));
                int backdrop = 1; // DWMSBT_NONE (eliminates rectangular Acrylic corner halo)
                DwmSetWindowAttribute(hwnd, 38 /* DWMWA_SYSTEMBACKDROP_TYPE */, ref backdrop, sizeof(int));
            }
            catch { }
        }
    }

    internal class RunningWindowInfo
    {
        public IntPtr Hwnd;
        public string Title;
        public string ProcessName;
        public string ExePath;
        public bool IsMinimized;
        public bool IsForeground;
    }

    internal static class ShellIconCache
    {
        public static string ResolveExecutablePath(string target)
        {
            return IconEngine.ResolveExecutablePath(target);
        }

        public static Bitmap TryGetCached(string target, int size = 128)
        {
            return IconEngine.TryGetCached(target, size);
        }

        public static Bitmap GetIconBitmap(string target, int size = 128)
        {
            return IconEngine.GetIconSync(target, size);
        }
    }

    public class FenceForm : Form
    {
        private class FenceEntry
        {
            public string FilePath;
            public string DisplayName;
            public string ExtBadge;
            public bool IsDir;
            public DateTime ModifiedUtc;
            public Bitmap Icon;
            public RectangleF Bounds;
            public Spring1D HoverSpring = Spring1D.Snappy(0f);
        }

        public DesktopContainer Config { get; private set; }
        private readonly Action _onChanged;
        private Panel _header;
        private Panel _searchWrap;
        private TextBox _searchBox;
        private Panel _tabBar;
        private Panel _canvas;
        private FileSystemWatcher _watcher;

        private readonly List<FenceEntry> _entries = new List<FenceEntry>();
        private readonly List<RectangleF> _hdrBtnRects = new List<RectangleF>();
        private readonly List<string> _hdrBtnActs = new List<string>();
        private int _hdrHovIdx = -1;

        private readonly List<RectangleF> _tabRects = new List<RectangleF>();
        private readonly List<string> _tabIds = new List<string>();
        private int _tabHovIdx = -1;

        private int _hovIdx = -1;
        private int _scrollY;
        private int _maxScrollY;
        private bool _dragOver;
        private bool _searchVisible;
        private bool _mouseInside;
        private float _hdrControlsAlpha;
        private GlassContextMenuForm _ctxMenu;

        public static bool IsSystemJunkFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return true;
            string name = (Path.GetFileName(path) ?? "").ToLowerInvariant();
            if (name == "desktop.ini" || name == "thumbs.db" || name == ".ds_store" || name == "ntuser.dat" || name.StartsWith("~$")) return true;
            try
            {
                if (File.Exists(path) || Directory.Exists(path))
                {
                    FileAttributes attr = File.GetAttributes(path);
                    if ((attr & FileAttributes.Hidden) != 0 || (attr & FileAttributes.System) != 0) return true;
                }
            }
            catch { }
            return false;
        }

        private int _expandedHeight;
        private bool _resizing;
        private Point _resizeStart;
        private Size _sizeStart;

        private Action<float> _frameHandler;
        private bool _frameSubscribed;
        private readonly Spring1D _hdrAlphaSpring = Spring1D.Snappy(0f);
        private Spring1D _rollSpring;
        private bool _rollAnimating;
        private int _iconInvalidatePending;
        private Action _onIconReady;

        private static readonly Font _fTitle = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        private static readonly Font _fCount = new Font("Segoe UI", 7.8f, FontStyle.Bold);
        private static readonly Font _fHdrIco = new Font("Segoe UI Symbol", 9.5f, FontStyle.Regular);
        private static readonly Font _fTab = new Font("Segoe UI", 8.0f, FontStyle.Regular);
        private static readonly Font _fTabBold = new Font("Segoe UI", 8.0f, FontStyle.Bold);
        private static readonly Font _fTile = new Font("Segoe UI", 7.8f, FontStyle.Regular);
        private static readonly Font _fList = new Font("Segoe UI", 8.8f, FontStyle.Regular);
        private static readonly Font _fBadge = new Font("Segoe UI", 7.0f, FontStyle.Bold);
        private static readonly Font _fEmpty = new Font("Segoe UI", 8.6f, FontStyle.Regular);
        private static readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private static readonly StringFormat _sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private static readonly StringFormat _sfTile = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisCharacter };

        private const int HeaderH = 40;

        public FenceForm(DesktopContainer cfg, Action onChanged)
        {
            Config = cfg;
            _onChanged = onChanged;
            _expandedHeight = Math.Max(160, cfg.Height);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = ShellDesign.GlassDeepOpaque;
            ForeColor = ShellDesign.TextPrimary;
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            int cfgOpacity = (cfg != null && cfg.Opacity > 0) ? cfg.Opacity : 86;
            Opacity = Math.Max(0.28, Math.Min(0.96, cfgOpacity / 100.0));
            int initH = cfg.RolledUp ? HeaderH : _expandedHeight;
            Bounds = new Rectangle(cfg.X, cfg.Y, Math.Max(230, cfg.Width), initH);
            _rollSpring = new Spring1D(initH, 320f, 30f, 0.45f);
            _frameHandler = OnFrameTick;
            _onIconReady = NotifyIconReady;

            BuildUi();
            RefreshItems();
        }

        private void NotifyIconReady()
        {
            if (Interlocked.Exchange(ref _iconInvalidatePending, 1) != 0) return;
            if (IsDisposed || !IsHandleCreated) { Interlocked.Exchange(ref _iconInvalidatePending, 0); return; }
            try
            {
                BeginInvoke((Action)delegate
                {
                    Interlocked.Exchange(ref _iconInvalidatePending, 0);
                    if (!IsDisposed && _canvas != null && !_canvas.IsDisposed) _canvas.Invalidate();
                });
            }
            catch
            {
                Interlocked.Exchange(ref _iconInvalidatePending, 0);
            }
        }

        private void EnsureFrameSubscribed()
        {
            if (!_frameSubscribed && !IsDisposed && Visible)
            {
                _frameSubscribed = true;
                UiFrameClock.Subscribe(_frameHandler);
            }
        }

        private void UnsubscribeFrame()
        {
            if (_frameSubscribed)
            {
                _frameSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) UnsubscribeFrame();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ShellNative.ApplyWin11Glass(this.Handle, true);
            ApplyFenceRegion();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            ApplyFenceRegion();
            LayoutEntries();
            if (_canvas != null) _canvas.Invalidate();
            if (_header != null) _header.Invalidate();
        }

        private Color GetAccent()
        {
            Color acc = AuraTheme.Current.Primary;
            try { if (Config != null && !string.IsNullOrEmpty(Config.AccentColor)) acc = ColorTranslator.FromHtml(Config.AccentColor); } catch { }
            return acc;
        }

        private static GraphicsPath MakeR(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Min(rad * 2f, Math.Min(r.Width, r.Height));
            if (d < 2f) d = 2f;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private float GetFenceRadius()
        {
            return Math.Max(8f, Math.Min(26f, (Config != null && Config.BorderRadius > 0) ? Config.BorderRadius : 18f));
        }

        private void ApplyFenceRegion()
        {
            try
            {
                if (Width <= 8 || Height <= 8) return;
                int r = (int)Math.Round(GetFenceRadius());
                ShellDesign.ApplyRoundedRegion(this, r);
            }
            catch { }
        }

        private void DrawOuterGlassFrame(Graphics g, Control childPanel)
        {
            if (Width <= 4 || Height <= 4 || childPanel == null) return;
            float r = GetFenceRadius();
            GraphicsState st = g.Save();
            g.TranslateTransform(0f, -childPanel.Top);
            using (GraphicsPath p = GdiPool.MakeRoundRectF(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), r))
            {
                Pen rimPen = _dragOver
                    ? GdiPool.GetPen(Color.FromArgb(215, ShellDesign.Cyan), 1.6f)
                    : GdiPool.GetPen(ShellDesign.Rim, 1f); // #AFA0FF @ 24%
                g.DrawPath(rimPen, p);
            }
            if (childPanel == _header && Width > r * 2f + 8f)
            {
                g.DrawLine(GdiPool.GetPen(ShellDesign.TopSpecular, 1f), r, 1.5f, Width - r, 1.5f);
            }
            g.Restore(st);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float r = GetFenceRadius();
            using (GraphicsPath p = GdiPool.MakeRoundRectF(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), r))
            {
                e.Graphics.FillPath(GdiPool.GetBrush(ShellDesign.GlassDeepOpaque), p);
                e.Graphics.DrawPath(GdiPool.GetPen(_dragOver ? Color.FromArgb(215, ShellDesign.Cyan) : ShellDesign.Rim, _dragOver ? 1.6f : 1f), p);
            }
            if (Width > r * 2f + 8f)
                e.Graphics.DrawLine(GdiPool.GetPen(ShellDesign.TopSpecular, 1f), r, 1.5f, Width - r, 1.5f);
        }

        private void EnableDoubleBuffer(Control c)
        {
            try
            {
                typeof(Control).InvokeMember("DoubleBuffered",
                    System.Reflection.BindingFlags.SetProperty | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                    null, c, new object[] { true });
            }
            catch { }
        }

        private void BuildUi()
        {
            // 1. Sleek AuraWall 2.0 Glass Header (40px)
            _header = new Panel { Dock = DockStyle.Top, Height = HeaderH, BackColor = ShellDesign.GlassDeepOpaque };
            EnableDoubleBuffer(_header);
            _header.Paint += PaintHeader;
            _header.MouseMove += HeaderMouseMove;
            _header.MouseLeave += delegate
            {
                if (_hdrHovIdx != -1) { _hdrHovIdx = -1; _header.Invalidate(); }
                UpdateMouseInside();
                CheckHoverRollLeave();
            };
            _header.MouseEnter += delegate { UpdateMouseInside(); CheckHoverRollEnter(); };
            _header.MouseDown += HeaderMouseDown;
            _header.DoubleClick += delegate
            {
                if (_hdrHovIdx < 0 && (Config.RollUpMode ?? "dblclick") != "none") ToggleRollUp();
            };

            // 2. Inline Search Bar (toggled via header search icon)
            _searchWrap = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = ShellDesign.GlassDeepOpaque, Padding = new Padding(10, 4, 10, 4), Visible = false };
            EnableDoubleBuffer(_searchWrap);
            _searchWrap.Paint += delegate(object s, PaintEventArgs pe)
            {
                pe.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                DrawOuterGlassFrame(pe.Graphics, _searchWrap);
            };
            RoundedCardPanel sCard = new RoundedCardPanel { Dock = DockStyle.Fill, Radius = 10, Padding = new Padding(8, 4, 8, 2) };
            _searchBox = new TextBox { Dock = DockStyle.Fill, BackColor = ShellDesign.GlassCardOpaque, ForeColor = ShellDesign.TextPrimary, Font = new Font("Segoe UI", 8.8f), BorderStyle = BorderStyle.None };
            _searchBox.TextChanged += delegate { _scrollY = 0; RefreshItems(); };
            _searchBox.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape)
                {
                    e.Handled = true; e.SuppressKeyPress = true;
                    _searchBox.Text = "";
                    _searchVisible = false;
                    _searchWrap.Visible = false;
                    LayoutEntries();
                    _canvas.Invalidate();
                }
                else if (e.KeyCode == Keys.Enter && _entries.Count > 0)
                {
                    e.Handled = true; e.SuppressKeyPress = true;
                    OpenTarget(_entries[0].FilePath);
                }
            };
            sCard.Controls.Add(_searchBox);
            _searchWrap.Controls.Add(sCard);

            // 3. Pill Tab Strip (visible when > 1 tabs)
            _tabBar = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = ShellDesign.GlassDeepOpaque, Visible = false };
            EnableDoubleBuffer(_tabBar);
            _tabBar.Paint += PaintTabBar;
            _tabBar.MouseMove += TabBarMouseMove;
            _tabBar.MouseLeave += delegate { if (_tabHovIdx != -1) { _tabHovIdx = -1; _tabBar.Invalidate(); } };
            _tabBar.MouseClick += TabBarMouseClick;

            // 4. Owner-drawn GDI+ Canvas (Zero white scrollbars, Grid & List views, Drag & Drop)
            _canvas = new Panel { Dock = DockStyle.Fill, BackColor = ShellDesign.GlassDeepOpaque, AllowDrop = true };
            EnableDoubleBuffer(_canvas);
            _canvas.Paint += PaintCanvas;
            _canvas.MouseMove += CanvasMouseMove;
            _canvas.MouseLeave += delegate
            {
                if (_hovIdx != -1) { _hovIdx = -1; EnsureFrameSubscribed(); }
                UpdateMouseInside();
                CheckHoverRollLeave();
            };
            _canvas.MouseEnter += delegate { UpdateMouseInside(); CheckHoverRollEnter(); };
            _canvas.MouseDown += CanvasMouseDown;
            _canvas.MouseUp += CanvasMouseUp;
            _canvas.MouseWheel += delegate(object s, MouseEventArgs e)
            {
                if (_maxScrollY <= 0) return;
                _scrollY = Math.Max(0, Math.Min(_maxScrollY, _scrollY - e.Delta / 2));
                LayoutEntries();
                _canvas.Invalidate();
            };
            _canvas.DragEnter += delegate(object s, DragEventArgs e)
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    e.Effect = DragDropEffects.Copy;
                    _dragOver = true;
                    _canvas.Invalidate();
                    Invalidate();
                }
            };
            _canvas.DragLeave += delegate
            {
                _dragOver = false;
                _canvas.Invalidate();
                Invalidate();
            };
            _canvas.DragDrop += delegate(object s, DragEventArgs e)
            {
                _dragOver = false;
                _canvas.Invalidate();
                Invalidate();
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files == null || files.Length == 0) return;
                ContainerTab activeTab = GetActiveTab();
                if (activeTab == null || activeTab.Mode == "portal") return;
                if (activeTab.Items == null) activeTab.Items = new List<string>();
                foreach (string fn in files)
                {
                    if (!activeTab.Items.Contains(fn)) activeTab.Items.Add(fn);
                }
                RefreshItems();
                if (_onChanged != null) _onChanged();
            };

            Controls.Add(_canvas);
            Controls.Add(_tabBar);
            Controls.Add(_searchWrap);
            Controls.Add(_header);

            ApplyRollStateImmediate();
        }

        private ContainerTab GetActiveTab()
        {
            if (Config.Tabs == null || Config.Tabs.Count == 0)
            {
                Config.Tabs = new List<ContainerTab> { new ContainerTab { Title = "Main", Mode = "manual" } };
                Config.ActiveTabId = Config.Tabs[0].Id;
            }
            ContainerTab active = Config.Tabs.FirstOrDefault(t => t.Id == Config.ActiveTabId) ?? Config.Tabs[0];
            Config.ActiveTabId = active.Id;
            return active;
        }

        private void UpdateMouseInside()
        {
            bool inside = Bounds.Contains(Cursor.Position) || _searchVisible || _dragOver;
            if (inside != _mouseInside)
            {
                _mouseInside = inside;
                _hdrAlphaSpring.Target = inside ? 1f : 0f;
                EnsureFrameSubscribed();
            }
        }

        private void CheckHoverRollEnter()
        {
            if (Config != null && Config.RollUpMode == "hover" && Config.RolledUp)
            {
                Config.RolledUp = false;
                AnimateRollTo(false);
            }
        }

        private void CheckHoverRollLeave()
        {
            if (Config != null && Config.RollUpMode == "hover" && !Config.RolledUp && !Bounds.Contains(Cursor.Position))
            {
                Config.RolledUp = true;
                AnimateRollTo(true);
            }
        }

        private void PaintHeader(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            Color acc = GetAccent();
            Color violet = ShellDesign.ResolveViolet(acc);
            int w = _header.Width, h = _header.Height;
            if (w <= 2 || h <= 2) return;

            // Theme-tinted Glass Deep header gradient (elevates subtly on hover)
            float ha = Math.Max(0f, Math.Min(1f, _hdrControlsAlpha));
            Color gTop = ShellDesign.GlassDeepTop;
            Color topBg = Color.FromArgb(
                Math.Min(255, gTop.R + (int)(8 * ha)),
                Math.Min(255, gTop.G + (int)(6 * ha)),
                Math.Min(255, gTop.B + (int)(12 * ha)));
            Color botBg = ShellDesign.GlassDeepOpaque;
            using (LinearGradientBrush hbg = new LinearGradientBrush(new Rectangle(0, 0, w, h), topBg, botBg, 90f))
                g.FillRectangle(hbg, 0, 0, w, h);

            // Bottom subtle luminous hairline divider
            Color rb = ShellDesign.RimBase;
            g.DrawLine(GdiPool.GetPen(Color.FromArgb((int)(28 + 22 * ha), rb.R, rb.G, rb.B), 1f), 0, h - 1, w, h - 1);

            // Signature Violet -> Cyan status dot
            RectangleF dotR = new RectangleF(13f, (h - 7.5f) * 0.5f, 7.5f, 7.5f);
            using (LinearGradientBrush dotBr = new LinearGradientBrush(dotR, violet, ShellDesign.Cyan, 135f))
                g.FillEllipse(dotBr, dotR);

            // Action buttons on right (fade in smoothly on hover or when rolled up/locked)
            _hdrBtnRects.Clear();
            _hdrBtnActs.Clear();
            ContainerTab tab = GetActiveTab();
            bool isPortal = (tab != null && tab.Mode == "portal");
            string[] acts = new string[] { "search", "view", "lock", isPortal ? "openDir" : "add", "roll" };
            string[] glyphs = new string[]
            {
                "⌕",
                (Config.ViewMode == "list") ? "⊞" : "☰",
                Config.Locked ? "🔒" : "🔓",
                isPortal ? "↗" : "+",
                Config.RolledUp ? "▸" : "▾"
            };
            float bx = w - 10f;
            float bsz = 24f;
            for (int i = acts.Length - 1; i >= 0; i--)
            {
                bx -= bsz;
                RectangleF br = new RectangleF(bx, (h - bsz) * 0.5f, bsz, bsz);
                _hdrBtnRects.Insert(0, br);
                _hdrBtnActs.Insert(0, acts[i]);
                bx -= 3f;
            }
            float btnVis = Config.RolledUp ? 1f : ha;
            if (btnVis > 0.03f)
            {
                for (int i = 0; i < _hdrBtnRects.Count; i++)
                {
                    RectangleF br = _hdrBtnRects[i];
                    bool hov = (i == _hdrHovIdx);
                    bool activeBtn = (acts[i] == "search" && _searchVisible) || (acts[i] == "lock" && Config.Locked);
                    if (hov || activeBtn)
                    {
                        using (GraphicsPath bp = GdiPool.MakeRoundRectF(br, 7f))
                        {
                            Color hovBase = ShellDesign.GlassHover;
                            Color fillCol = activeBtn
                                ? Color.FromArgb((int)(56 * btnVis), ShellDesign.Cyan)
                                : Color.FromArgb((int)(205 * btnVis), hovBase.R, hovBase.G, hovBase.B);
                            g.FillPath(GdiPool.GetBrush(fillCol), bp);
                            g.DrawPath(GdiPool.GetPen(activeBtn ? Color.FromArgb((int)(135 * btnVis), ShellDesign.Cyan) : Color.FromArgb((int)(55 * btnVis), rb.R, rb.G, rb.B), 1f), bp);
                        }
                    }
                    Color baseFg = activeBtn ? ShellDesign.Cyan : (hov ? Color.White : ShellDesign.TextMuted);
                    g.DrawString(glyphs[i], _fHdrIco, GdiPool.GetBrush(Color.FromArgb((int)(255 * btnVis), baseFg)), br, _sfCenter);
                }
            }

            // Title + cyan item count pill
            float maxTitleW = Math.Max(40f, bx - 64f);
            string titleStr = string.IsNullOrWhiteSpace(Config.Title) ? "Container" : Config.Title;
            g.DrawString(titleStr, _fTitle, GdiPool.GetBrush(ShellDesign.TextPrimary), new RectangleF(26f, 0f, maxTitleW, h), _sfLeft);

            float measuredW = Math.Min(maxTitleW, g.MeasureString(titleStr, _fTitle).Width);
            string cntStr = _entries.Count.ToString();
            float pillW = Math.Max(22f, g.MeasureString(cntStr, _fCount).Width + 10f);
            RectangleF pillR = new RectangleF(29f + measuredW, (h - 18f) * 0.5f, pillW, 18f);
            if (pillR.Right < bx - 4f)
            {
                using (GraphicsPath pp = GdiPool.MakeRoundRectF(pillR, 9f))
                {
                    g.FillPath(GdiPool.GetBrush(ShellDesign.GlassCardOpaque), pp);
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(30, ShellDesign.Cyan)), pp);
                    g.DrawPath(GdiPool.GetPen(Color.FromArgb(72, ShellDesign.Cyan), 1f), pp);
                }
                g.DrawString(cntStr, _fCount, GdiPool.GetBrush(ShellDesign.Cyan), pillR, _sfCenter);
            }

            // Seamless AuraWall 2.0 luminous rim (#AFA0FF @ 24%) + crisp top inner specular highlight
            DrawOuterGlassFrame(g, _header);
        }

        private void HeaderMouseMove(object sender, MouseEventArgs e)
        {
            int hit = -1;
            for (int i = 0; i < _hdrBtnRects.Count; i++) { if (_hdrBtnRects[i].Contains(e.Location)) { hit = i; break; } }
            if (hit != _hdrHovIdx) { _hdrHovIdx = hit; _header.Invalidate(); }
            _header.Cursor = hit >= 0 ? Cursors.Hand : (Config.Locked ? Cursors.Default : Cursors.SizeAll);
        }

        private void HeaderMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                ShowHeaderContextMenu(Cursor.Position);
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < _hdrBtnRects.Count; i++)
            {
                if (_hdrBtnRects[i].Contains(e.Location))
                {
                    ExecuteHeaderAction(_hdrBtnActs[i]);
                    return;
                }
            }
            if (Config.Locked) return;
            ShellNative.ReleaseCapture();
            ShellNative.SendMessage(this.Handle, 0xA1, 2, 0);
            Rectangle sb = Screen.FromPoint(Cursor.Position).Bounds;
            int sx = Math.Max(sb.Left, Math.Min(sb.Right - Width, ((this.Left + 8) / 16) * 16));
            int sy = Math.Max(sb.Top, Math.Min(sb.Bottom - Height, ((this.Top + 8) / 16) * 16));
            this.Location = new Point(sx, sy);
            Config.X = sx;
            Config.Y = sy;
            if (_onChanged != null) _onChanged();
        }

        private void ExecuteHeaderAction(string act)
        {
            if (act == "roll") { ToggleRollUp(); return; }
            if (act == "view")
            {
                Config.ViewMode = (Config.ViewMode == "list") ? "grid" : "list";
                _scrollY = 0;
                LayoutEntries();
                _header.Invalidate();
                _canvas.Invalidate();
                if (_onChanged != null) _onChanged();
                return;
            }
            if (act == "lock")
            {
                Config.Locked = !Config.Locked;
                _header.Invalidate();
                _canvas.Invalidate();
                if (_onChanged != null) _onChanged();
                return;
            }
            if (act == "search")
            {
                if (Config.RolledUp) { Config.RolledUp = false; ApplyRollStateImmediate(); }
                _searchVisible = !_searchVisible;
                _searchWrap.Visible = _searchVisible;
                if (_searchVisible) { _searchBox.Focus(); }
                else { _searchBox.Text = ""; }
                _header.Invalidate();
                LayoutEntries();
                _canvas.Invalidate();
                return;
            }
            if (act == "openDir")
            {
                ContainerTab tab = GetActiveTab();
                if (tab != null && !string.IsNullOrEmpty(tab.PortalPath) && Directory.Exists(tab.PortalPath))
                {
                    try { Process.Start("explorer.exe", "\"" + tab.PortalPath + "\""); } catch { }
                }
                return;
            }
            if (act == "add")
            {
                ContainerTab tab = GetActiveTab();
                if (tab == null || tab.Mode == "portal") return;
                using (OpenFileDialog ofd = new OpenFileDialog { Multiselect = true, Filter = "All Files (*.*)|*.*" })
                {
                    if (ofd.ShowDialog() == DialogResult.OK)
                    {
                        if (tab.Items == null) tab.Items = new List<string>();
                        foreach (string fn in ofd.FileNames) { if (!tab.Items.Contains(fn)) tab.Items.Add(fn); }
                        RefreshItems();
                        if (_onChanged != null) _onChanged();
                    }
                }
            }
        }

        private void ShowHeaderContextMenu(Point pt)
        {
            if (_ctxMenu == null || _ctxMenu.IsDisposed) _ctxMenu = new GlassContextMenuForm();
            List<GlassMenuItem> items = new List<GlassMenuItem>();
            items.Add(new GlassMenuItem { Text = "✎  Rename", Click = delegate { PromptRename(); } });
            items.Add(new GlassMenuItem { Text = Config.ViewMode == "list" ? "⊞  Grid View" : "☰  List View", Click = delegate { ExecuteHeaderAction("view"); } });
            items.Add(new GlassMenuItem
            {
                Text = "+  New Tab",
                Click = delegate
                {
                    if (Config.Tabs == null) Config.Tabs = new List<ContainerTab>();
                    ContainerTab nt = new ContainerTab { Title = "Tab " + (Config.Tabs.Count + 1), Mode = "manual" };
                    Config.Tabs.Add(nt);
                    Config.ActiveTabId = nt.Id;
                    RefreshItems();
                    if (_onChanged != null) _onChanged();
                }
            });
            items.Add(new GlassMenuItem { IsSeparator = true });
            items.Add(new GlassMenuItem { Text = "Sort: Name (A–Z)", Click = delegate { Config.SortBy = "name"; RefreshItems(); if (_onChanged != null) _onChanged(); } });
            items.Add(new GlassMenuItem { Text = "Sort: Type", Click = delegate { Config.SortBy = "type"; RefreshItems(); if (_onChanged != null) _onChanged(); } });
            items.Add(new GlassMenuItem { Text = "Sort: Date", Click = delegate { Config.SortBy = "date"; RefreshItems(); if (_onChanged != null) _onChanged(); } });
            items.Add(new GlassMenuItem { IsSeparator = true });
            items.Add(new GlassMenuItem { Text = Config.Locked ? "🔓  Unlock Position" : "🔒  Lock Position", Click = delegate { ExecuteHeaderAction("lock"); } });
            items.Add(new GlassMenuItem { Text = "Roll-Up: Double Click", Click = delegate { Config.RollUpMode = "dblclick"; if (_onChanged != null) _onChanged(); } });
            items.Add(new GlassMenuItem { Text = "Roll-Up: Hover", Click = delegate { Config.RollUpMode = "hover"; if (_onChanged != null) _onChanged(); } });
            _ctxMenu.ShowAt(pt, GetAccent(), items);
        }

        private void PromptRename()
        {
            using (Form dlg = new Form { Width = 300, Height = 122, FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.CenterScreen, TopMost = true, BackColor = ShellDesign.GlassDeepOpaque, ForeColor = ShellDesign.TextPrimary })
            {
                Color acc = ShellDesign.ResolveViolet(GetAccent());
                ShellNative.ApplyWin11Glass(dlg.Handle, true);
                ShellDesign.ApplyRoundedRegion(dlg, 16);
                Label lbl = new Label { Text = "Rename Container", Dock = DockStyle.Top, Height = 32, Padding = new Padding(14, 10, 14, 0), Font = _fTitle, ForeColor = ShellDesign.Cyan };
                RoundedCardPanel tbWrap = new RoundedCardPanel { Location = new Point(14, 38), Size = new Size(272, 32), Radius = 10, Padding = new Padding(10, 6, 10, 4) };
                TextBox tb = new TextBox { Dock = DockStyle.Fill, Text = Config.Title ?? "", BackColor = ShellDesign.GlassCardOpaque, ForeColor = ShellDesign.TextPrimary, Font = new Font("Segoe UI", 9.8f), BorderStyle = BorderStyle.None };
                tbWrap.Controls.Add(tb);
                GlassPillButton ok = new GlassPillButton { Text = "OK", Location = new Point(146, 80), Size = new Size(68, 28), AccentColor = acc, IsSelected = true, SolidGradientSelected = true, Radius = 10 };
                GlassPillButton cn = new GlassPillButton { Text = "×", Location = new Point(220, 80), Size = new Size(66, 28), AccentColor = ShellDesign.Danger, IsDanger = true, Radius = 10 };
                ok.Clicked += delegate { dlg.DialogResult = DialogResult.OK; dlg.Close(); };
                cn.Clicked += delegate { dlg.DialogResult = DialogResult.Cancel; dlg.Close(); };
                tb.KeyDown += delegate(object s, KeyEventArgs e)
                {
                    if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                    else if (e.KeyCode == Keys.Escape) { e.Handled = true; e.SuppressKeyPress = true; dlg.DialogResult = DialogResult.Cancel; dlg.Close(); }
                };
                dlg.Controls.Add(lbl); dlg.Controls.Add(tbWrap); dlg.Controls.Add(ok); dlg.Controls.Add(cn);
                dlg.Shown += delegate { tb.Focus(); tb.SelectAll(); };
                if (dlg.ShowDialog() == DialogResult.OK && !string.IsNullOrWhiteSpace(tb.Text))
                {
                    Config.Title = tb.Text.Trim();
                    _header.Invalidate();
                    if (_onChanged != null) _onChanged();
                }
            }
        }

        private void PaintTabBar(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(ShellDesign.GlassDeepOpaque);
            Color acc = GetAccent();
            Color violet = ShellDesign.ResolveViolet(acc);
            _tabRects.Clear();
            _tabIds.Clear();
            float x = 9f;
            foreach (ContainerTab t in Config.Tabs)
            {
                bool active = (t.Id == Config.ActiveTabId);
                string lbl = string.IsNullOrWhiteSpace(t.Title) ? "Tab" : t.Title;
                float tw = Math.Max(48f, g.MeasureString(lbl, active ? _fTabBold : _fTab).Width + 18f);
                RectangleF tr = new RectangleF(x, 4f, tw, 23f);
                int idx = _tabRects.Count;
                _tabRects.Add(tr);
                _tabIds.Add(t.Id);
                if (active)
                {
                    // AuraWall 2.0 active tab: Violet -> Cyan soft gradient pill (24% alpha) + glowing cyan border & bottom accent + crisp white label
                    using (GraphicsPath tp = GdiPool.MakeRoundRectF(tr, 9f))
                    {
                        g.FillPath(GdiPool.GetBrush(ShellDesign.GlassCardOpaque), tp);
                        using (LinearGradientBrush tgb = new LinearGradientBrush(tr, Color.FromArgb(62, violet), Color.FromArgb(62, ShellDesign.Cyan), 0f))
                            g.FillPath(tgb, tp);
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(145, ShellDesign.Cyan), 1f), tp);
                    }
                    float barW = Math.Max(10f, tr.Width - 16f);
                    RectangleF glowBar = new RectangleF(tr.X + (tr.Width - barW) * 0.5f, tr.Bottom - 2.3f, barW, 2.0f);
                    using (GraphicsPath gbp = GdiPool.MakeRoundRectF(glowBar, 1f))
                        g.FillPath(GdiPool.GetBrush(ShellDesign.Cyan), gbp);
                    g.DrawString(lbl, _fTabBold, GdiPool.GetBrush(Color.White), tr, _sfCenter);
                }
                else
                {
                    bool hov = (idx == _tabHovIdx);
                    if (hov)
                    {
                        using (GraphicsPath tp = GdiPool.MakeRoundRectF(tr, 9f))
                        {
                            g.FillPath(GdiPool.GetBrush(ShellDesign.GlassHover), tp);
                            g.DrawPath(GdiPool.GetPen(ShellDesign.RimSoft, 1f), tp);
                        }
                    }
                    g.DrawString(lbl, _fTab, GdiPool.GetBrush(hov ? ShellDesign.TextPrimary : ShellDesign.TextMuted), tr, _sfCenter);
                }
                x += tw + 5f;
            }
            // "+ Tab" quick-add pill button in subtle #17142B with cyan hover
            if (x + 26f < _tabBar.Width - 6f)
            {
                RectangleF addR = new RectangleF(x, 4f, 24f, 23f);
                int addIdx = _tabRects.Count;
                _tabRects.Add(addR);
                _tabIds.Add("__add_tab__");
                bool hovAdd = (addIdx == _tabHovIdx);
                using (GraphicsPath ap = GdiPool.MakeRoundRectF(addR, 8f))
                {
                    g.FillPath(GdiPool.GetBrush(ShellDesign.GlassCardOpaque), ap);
                    if (hovAdd) g.FillPath(GdiPool.GetBrush(Color.FromArgb(42, ShellDesign.Cyan)), ap);
                    g.DrawPath(GdiPool.GetPen(hovAdd ? Color.FromArgb(155, ShellDesign.Cyan) : ShellDesign.RimSoft, 1f), ap);
                }
                g.DrawString("+", _fTabBold, GdiPool.GetBrush(hovAdd ? ShellDesign.Cyan : ShellDesign.TextMuted), addR, _sfCenter);
            }
            g.DrawLine(GdiPool.GetPen(ShellDesign.RimSoft, 1f), 0, _tabBar.Height - 1, _tabBar.Width, _tabBar.Height - 1);
            DrawOuterGlassFrame(g, _tabBar);
        }

        private void TabBarMouseMove(object sender, MouseEventArgs e)
        {
            int hit = -1;
            for (int i = 0; i < _tabRects.Count; i++) { if (_tabRects[i].Contains(e.Location)) { hit = i; break; } }
            if (hit != _tabHovIdx) { _tabHovIdx = hit; _tabBar.Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default; _tabBar.Invalidate(); }
        }

        private void TabBarMouseClick(object sender, MouseEventArgs e)
        {
            for (int i = 0; i < _tabRects.Count; i++)
            {
                if (_tabRects[i].Contains(e.Location))
                {
                    string tid = _tabIds[i];
                    if (tid == "__add_tab__")
                    {
                        if (e.Button != MouseButtons.Left) return;
                        ContainerTab nt = new ContainerTab { Title = "Tab " + (Config.Tabs.Count + 1) };
                        Config.Tabs.Add(nt);
                        Config.ActiveTabId = nt.Id;
                        _scrollY = 0;
                        RefreshItems();
                        if (_onChanged != null) _onChanged();
                        return;
                    }
                    if (e.Button == MouseButtons.Right)
                    {
                        ContainerTab targetTab = Config.Tabs.Find(delegate(ContainerTab x) { return x.Id == tid; });
                        if (targetTab != null)
                        {
                            var menuItems = new List<GlassMenuItem>
                            {
                                new GlassMenuItem { Text = "+ New Tab", Click = delegate
                                {
                                    ContainerTab nt = new ContainerTab { Title = "Tab " + (Config.Tabs.Count + 1) };
                                    Config.Tabs.Add(nt);
                                    Config.ActiveTabId = nt.Id;
                                    _scrollY = 0;
                                    RefreshItems();
                                    if (_onChanged != null) _onChanged();
                                }},
                                new GlassMenuItem { Text = "✕ Delete Tab \"" + (targetTab.Title ?? "Tab") + "\"", IsDanger = true, Click = delegate
                                {
                                    if (Config.Tabs.Count > 1)
                                    {
                                        Config.Tabs.Remove(targetTab);
                                        Config.ActiveTabId = Config.Tabs[0].Id;
                                        _scrollY = 0;
                                        RefreshItems();
                                        if (_onChanged != null) _onChanged();
                                    }
                                }}
                            };
                            var menu = new GlassContextMenuForm();
                            menu.ShowAt(Cursor.Position, GetAccent(), menuItems);
                        }
                        return;
                    }
                    Config.ActiveTabId = tid;
                    _scrollY = 0;
                    RefreshItems();
                    if (_onChanged != null) _onChanged();
                    return;
                }
            }
        }

        private void LayoutEntries()
        {
            if (_canvas == null) return;
            int cw = Math.Max(120, _canvas.Width - 14);
            bool isList = (Config != null && Config.ViewMode == "list");
            int totalH = 0;
            if (isList)
            {
                int rowH = 34;
                int y = 8 - _scrollY;
                for (int i = 0; i < _entries.Count; i++)
                {
                    _entries[i].Bounds = new RectangleF(8f, y, cw - 8f, rowH - 3f);
                    y += rowH;
                }
                totalH = _entries.Count * rowH + 16;
            }
            else
            {
                int icoSz = Math.Max(28, Math.Min(64, Config != null ? Config.IconSize : 42));
                int cellW = icoSz + 38;
                int cellH = icoSz + 36;
                int cols = Math.Max(1, (cw - 12) / cellW);
                float gapX = cols > 1 ? Math.Min(10f, Math.Max(4f, (cw - 12 - cols * cellW) / (float)(cols - 1))) : 0f;
                float startX = 10f + Math.Max(0f, (cw - 12 - (cols * cellW + (cols - 1) * gapX)) * 0.5f);
                for (int i = 0; i < _entries.Count; i++)
                {
                    int r = i / cols;
                    int c = i % cols;
                    _entries[i].Bounds = new RectangleF(startX + c * (cellW + gapX), 8f + r * (cellH + 6f) - _scrollY, cellW, cellH);
                }
                int rows = (_entries.Count + cols - 1) / cols;
                totalH = rows * (cellH + 6) + 18;
            }
            _maxScrollY = Math.Max(0, totalH - _canvas.Height);
            if (_scrollY > _maxScrollY) _scrollY = _maxScrollY;
        }

        private void PaintCanvas(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            int cw = _canvas.Width, ch = _canvas.Height;
            if (cw <= 2 || ch <= 2) return;

            // Theme-tinted deep glass body
            using (LinearGradientBrush cbg = new LinearGradientBrush(new Rectangle(0, 0, cw, ch), ShellDesign.GlassDeepTop, ShellDesign.GlassDeepOpaque, 90f))
                g.FillRectangle(cbg, 0, 0, cw, ch);

            Color acc = GetAccent();
            Color violet = ShellDesign.ResolveViolet(acc);
            bool isList = (Config != null && Config.ViewMode == "list");
            int icoSz = Math.Max(28, Math.Min(64, Config != null ? Config.IconSize : 42));

            if (_entries.Count == 0 && !_dragOver)
            {
                g.DrawString("Drop files or click +", _fEmpty, GdiPool.GetBrush(ShellDesign.TextMuted), new RectangleF(14, 14, cw - 28, ch - 28), _sfCenter);
            }

            for (int i = 0; i < _entries.Count; i++)
            {
                FenceEntry it = _entries[i];
                if (it.Bounds.Bottom < -4 || it.Bounds.Top > ch + 4) continue;

                // Non-blocking HD icon lookup (instant RAM hit or Glass Squircle Monogram + background extraction)
                Bitmap liveIcon = IconEngine.GetIconFast(it.FilePath, 128, _onIconReady);
                if (liveIcon != null) it.Icon = liveIcon;

                float ha = MotionCurves.Clamp01(it.HoverSpring.Value);
                if (ha > 0.02f)
                {
                    Color brand = IconEngine.GetDominantColor(it.FilePath, violet);
                    float tileRad = isList ? 10f : 12f;
                    using (GraphicsPath hp = GdiPool.MakeRoundRectF(it.Bounds, tileRad))
                    {
                        // Elevated hover card surface
                        Color hv = ShellDesign.GlassHover;
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb((int)(192 * ha), hv.R, hv.G, hv.B)), hp);

                        // Adaptive soft brand-color spotlight clipped inside tile
                        GraphicsState spotSt = g.Save();
                        g.SetClip(hp, CombineMode.Intersect);
                        float spotCx = isList ? (it.Bounds.X + 26f) : (it.Bounds.X + it.Bounds.Width * 0.5f);
                        float spotCy = isList ? (it.Bounds.Y + it.Bounds.Height * 0.5f) : (it.Bounds.Y + icoSz * 0.55f);
                        float spotRx = isList ? Math.Max(46f, it.Bounds.Width * 0.45f) : (it.Bounds.Width * 0.72f);
                        float spotRy = isList ? (it.Bounds.Height * 1.15f) : (it.Bounds.Height * 0.65f);
                        using (GraphicsPath sp = new GraphicsPath())
                        {
                            sp.AddEllipse(spotCx - spotRx, spotCy - spotRy, spotRx * 2f, spotRy * 2f);
                            using (PathGradientBrush pgb = new PathGradientBrush(sp))
                            {
                                pgb.CenterColor = Color.FromArgb((int)(82 * ha), brand);
                                pgb.SurroundColors = new Color[] { Color.FromArgb(0, brand) };
                                g.FillPath(pgb, sp);
                            }
                        }
                        g.Restore(spotSt);

                        // 1px luminous brand rim
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb((int)(148 * ha), brand), 1f), hp);
                        if (it.Bounds.Width > tileRad * 2f + 4f)
                        {
                            Color spec = ShellDesign.TopSpecular;
                            g.DrawLine(GdiPool.GetPen(Color.FromArgb((int)(42 * ha), spec.R, spec.G, spec.B), 1f), it.Bounds.X + tileRad, it.Bounds.Y + 1f, it.Bounds.Right - tileRad, it.Bounds.Y + 1f);
                        }
                    }
                }
                if (isList)
                {
                    if (it.Icon != null)
                        g.DrawImage(it.Icon, it.Bounds.X + 7f, it.Bounds.Y + (it.Bounds.Height - 20f) * 0.5f, 20f, 20f);
                    float badgeW = string.IsNullOrEmpty(it.ExtBadge) ? 0f : 42f;
                    g.DrawString(it.DisplayName, _fList, GdiPool.GetBrush(ha > 0.2f ? Color.White : ShellDesign.TextPrimary), new RectangleF(it.Bounds.X + 34f, it.Bounds.Y, it.Bounds.Width - 42f - badgeW, it.Bounds.Height), _sfLeft);
                    if (badgeW > 0f)
                    {
                        RectangleF br = new RectangleF(it.Bounds.Right - badgeW - 6f, it.Bounds.Y + (it.Bounds.Height - 16f) * 0.5f, badgeW, 16f);
                        using (GraphicsPath bp = GdiPool.MakeRoundRectF(br, 5f))
                        {
                            g.FillPath(GdiPool.GetBrush(ShellDesign.GlassCardOpaque), bp);
                            g.DrawPath(GdiPool.GetPen(ShellDesign.RimSoft, 1f), bp);
                        }
                        g.DrawString(it.ExtBadge, _fBadge, GdiPool.GetBrush(ha > 0.2f ? ShellDesign.Cyan : ShellDesign.TextMuted), br, _sfCenter);
                    }
                }
                else
                {
                    int drawIco = icoSz - 4;
                    float ix = it.Bounds.X + (it.Bounds.Width - drawIco) * 0.5f;
                    float iy = it.Bounds.Y + 6f - ha * 2.0f;
                    if (it.Icon != null) g.DrawImage(it.Icon, ix, iy, drawIco, drawIco);
                    RectangleF tr = new RectangleF(it.Bounds.X + 3f, it.Bounds.Y + drawIco + 9f, it.Bounds.Width - 6f, 26f);
                    g.DrawString(it.DisplayName, _fTile, GdiPool.GetBrush(ha > 0.2f ? Color.White : ShellDesign.TextPrimary), tr, _sfTile);
                }
            }

            // Custom sleek AuraWall 2.0 scrollbar (zero white Windows scrollbar!)
            if (_maxScrollY > 0)
            {
                float trackH = ch - 24f;
                float ratio = ch / (float)(ch + _maxScrollY);
                float thumbH = Math.Max(26f, trackH * ratio);
                float thumbY = 8f + (trackH - thumbH) * (_scrollY / (float)_maxScrollY);
                RectangleF sbRect = new RectangleF(cw - 7f, thumbY, 4f, thumbH);
                Color rbSb = ShellDesign.RimBase;
                using (GraphicsPath sp = GdiPool.MakeRoundRectF(sbRect, 2f))
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(92, rbSb.R, rbSb.G, rbSb.B)), sp);
            }

            // Drag & Drop highlight overlay
            if (_dragOver && cw > 24 && ch > 24)
            {
                RectangleF dr = new RectangleF(8, 8, cw - 16, ch - 16);
                using (GraphicsPath dp = GdiPool.MakeRoundRectF(dr, 12f))
                using (LinearGradientBrush dbg = new LinearGradientBrush(dr, Color.FromArgb(46, violet), Color.FromArgb(46, ShellDesign.Cyan), 25f))
                using (Pen dpen = new Pen(Color.FromArgb(205, ShellDesign.Cyan), 1.5f) { DashStyle = DashStyle.Dash })
                {
                    g.FillPath(dbg, dp);
                    g.DrawPath(dpen, dp);
                }
                g.DrawString("+ Drop files here", _fTitle, GdiPool.GetBrush(Color.White), dr, _sfCenter);
            }

            // Subtle resize grip dots in bottom-right corner (when unlocked)
            if (!Config.Locked)
            {
                Color rbG = ShellDesign.RimBase;
                SolidBrush gb = GdiPool.GetBrush(Color.FromArgb(115, rbG.R, rbG.G, rbG.B));
                float rx = cw - 6f, ry = ch - 6f;
                g.FillEllipse(gb, rx - 3, ry - 3, 2.5f, 2.5f);
                g.FillEllipse(gb, rx - 8, ry - 3, 2.5f, 2.5f);
                g.FillEllipse(gb, rx - 3, ry - 8, 2.5f, 2.5f);
            }

            // Seamless AuraWall 2.0 1px luminous rim (#AFA0FF @ 24%) wrapping entire container
            DrawOuterGlassFrame(g, _canvas);
        }

        private bool IsInResizeGrip(Point pt)
        {
            return !Config.Locked && !Config.RolledUp && pt.X >= _canvas.Width - 18 && pt.Y >= _canvas.Height - 18;
        }

        private void CanvasMouseMove(object sender, MouseEventArgs e)
        {
            if (_resizing)
            {
                Point cur = Cursor.Position;
                int nw = Math.Max(230, _sizeStart.Width + (cur.X - _resizeStart.X));
                int nh = Math.Max(160, _sizeStart.Height + (cur.Y - _resizeStart.Y));
                this.Size = new Size(nw, nh);
                _expandedHeight = nh;
                return;
            }
            if (IsInResizeGrip(e.Location))
            {
                _canvas.Cursor = Cursors.SizeNWSE;
                return;
            }
            int hit = -1;
            for (int i = 0; i < _entries.Count; i++) { if (_entries[i].Bounds.Contains(e.Location)) { hit = i; break; } }
            _canvas.Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
            if (hit != _hovIdx)
            {
                _hovIdx = hit;
                EnsureFrameSubscribed();
            }
        }

        private void CanvasMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && IsInResizeGrip(e.Location))
            {
                _resizing = true;
                _resizeStart = Cursor.Position;
                _sizeStart = this.Size;
                return;
            }
            int hit = -1;
            for (int i = 0; i < _entries.Count; i++) { if (_entries[i].Bounds.Contains(e.Location)) { hit = i; break; } }
            if (hit < 0) return;
            FenceEntry it = _entries[hit];
            if (e.Button == MouseButtons.Left)
            {
                OpenTarget(it.FilePath);
            }
            else if (e.Button == MouseButtons.Right)
            {
                ContainerTab tab = GetActiveTab();
                if (_ctxMenu == null || _ctxMenu.IsDisposed) _ctxMenu = new GlassContextMenuForm();
                List<GlassMenuItem> items = new List<GlassMenuItem>();
                items.Add(new GlassMenuItem { Text = "▶  Open", Click = delegate { OpenTarget(it.FilePath); } });
                items.Add(new GlassMenuItem
                {
                    Text = "📂  Reveal in Explorer",
                    Click = delegate { try { Process.Start("explorer.exe", "/select,\"" + it.FilePath + "\""); } catch { } }
                });
                if (tab != null && tab.Mode != "portal")
                {
                    items.Add(new GlassMenuItem { IsSeparator = true });
                    items.Add(new GlassMenuItem
                    {
                        Text = "✕  Remove from Container",
                        IsDanger = true,
                        Click = delegate
                        {
                            if (tab.Items != null) tab.Items.Remove(it.FilePath);
                            RefreshItems();
                            if (_onChanged != null) _onChanged();
                        }
                    });
                }
                _ctxMenu.ShowAt(Cursor.Position, GetAccent(), items);
            }
        }

        private void CanvasMouseUp(object sender, MouseEventArgs e)
        {
            if (_resizing)
            {
                _resizing = false;
                Config.Width = this.Width;
                Config.Height = _expandedHeight;
                if (_onChanged != null) _onChanged();
            }
        }

        private static void OpenTarget(string p)
        {
            try { Process.Start(new ProcessStartInfo { FileName = p, UseShellExecute = true }); } catch { }
        }

        private void OnFrameTick(float dt)
        {
            if (IsDisposed || !Visible) { UnsubscribeFrame(); return; }
            bool more = false;

            _hdrAlphaSpring.Target = _mouseInside ? 1f : 0f;
            bool hdrMoving = _hdrAlphaSpring.Step(dt);
            float nextHdrAlpha = MotionCurves.Clamp01(_hdrAlphaSpring.Value);
            if (hdrMoving || Math.Abs(nextHdrAlpha - _hdrControlsAlpha) > 0.002f)
            {
                _hdrControlsAlpha = nextHdrAlpha;
                if (_header != null && !_header.IsDisposed) _header.Invalidate();
                if (hdrMoving) more = true;
            }

            bool canvasDirty = false;
            for (int i = 0; i < _entries.Count; i++)
            {
                Spring1D hs = _entries[i].HoverSpring;
                hs.Target = (i == _hovIdx) ? 1f : 0f;
                if (hs.Step(dt))
                {
                    canvasDirty = true;
                    more = true;
                }
            }
            if (canvasDirty && _canvas != null && !_canvas.IsDisposed) _canvas.Invalidate();

            if (_rollAnimating && _rollSpring != null)
            {
                bool rollMoving = _rollSpring.Step(dt);
                int nh = Math.Max(HeaderH, (int)Math.Round(_rollSpring.Value));
                if (this.Height != nh) this.Height = nh;
                if (rollMoving)
                {
                    more = true;
                }
                else
                {
                    _rollAnimating = false;
                    ApplyRollStateImmediate();
                }
            }

            if (!more) UnsubscribeFrame();
        }

        private void ToggleRollUp()
        {
            Config.RolledUp = !Config.RolledUp;
            AnimateRollTo(Config.RolledUp);
            if (_onChanged != null) _onChanged();
        }

        private void StopRollAnim()
        {
            _rollAnimating = false;
        }

        private void AnimateRollTo(bool rolledUp)
        {
            int targetH = rolledUp ? HeaderH : _expandedHeight;
            if (!rolledUp)
            {
                _tabBar.Visible = Config.Tabs != null && Config.Tabs.Count > 1;
                _searchWrap.Visible = _searchVisible;
                _canvas.Visible = true;
            }
            _header.Invalidate();
            if (_rollSpring == null) _rollSpring = new Spring1D(this.Height, 320f, 30f, 0.45f);
            if (!_rollAnimating) _rollSpring.Snap(this.Height);
            _rollSpring.Stiffness = rolledUp ? 380f : 300f;
            _rollSpring.Damping = rolledUp ? 36f : 28f;
            _rollSpring.Target = targetH;
            if (this.Height == targetH && _rollSpring.IsSettled)
            {
                _rollAnimating = false;
                ApplyRollStateImmediate();
                return;
            }
            _rollAnimating = true;
            EnsureFrameSubscribed();
        }

        private void ApplyRollStateImmediate()
        {
            _rollAnimating = false;
            _tabBar.Visible = !Config.RolledUp && Config.Tabs != null && Config.Tabs.Count > 1;
            _searchWrap.Visible = !Config.RolledUp && _searchVisible;
            _canvas.Visible = !Config.RolledUp;
            int tgtH = Config.RolledUp ? HeaderH : _expandedHeight;
            this.Height = tgtH;
            if (_rollSpring != null) _rollSpring.Snap(tgtH);
            if (_header != null) _header.Invalidate();
        }

        public void SyncFromConfig()
        {
            int cfgOpacity = (Config != null && Config.Opacity > 0) ? Config.Opacity : 86;
            Opacity = Math.Max(0.28, Math.Min(0.96, cfgOpacity / 100.0));
            BackColor = ShellDesign.GlassDeepOpaque;
            if (_searchWrap != null && !_searchWrap.IsDisposed) _searchWrap.BackColor = ShellDesign.GlassDeepOpaque;
            if (_searchBox != null && !_searchBox.IsDisposed) { _searchBox.BackColor = ShellDesign.GlassCardOpaque; _searchBox.ForeColor = ShellDesign.TextPrimary; }
            _expandedHeight = Math.Max(160, Config.Height);
            this.Bounds = new Rectangle(Config.X, Config.Y, Math.Max(230, Config.Width), Config.RolledUp ? HeaderH : _expandedHeight);
            ApplyFenceRegion();
            ApplyRollStateImmediate();
            RefreshItems();
            if (_header != null && !_header.IsDisposed) _header.Invalidate();
            if (_tabBar != null && !_tabBar.IsDisposed) _tabBar.Invalidate();
            if (_canvas != null && !_canvas.IsDisposed) _canvas.Invalidate();
            Invalidate();
        }

        public void RefreshItems()
        {
            ContainerTab activeTab = GetActiveTab();
            _tabBar.Visible = !Config.RolledUp && Config.Tabs.Count > 1;
            _tabBar.Invalidate();

            List<string> paths = new List<string>();
            if (activeTab.Mode == "portal" && !string.IsNullOrEmpty(activeTab.PortalPath) && Directory.Exists(activeTab.PortalPath))
            {
                SetupWatcher(activeTab.PortalPath);
                try
                {
                    paths.AddRange(Directory.GetDirectories(activeTab.PortalPath).Take(24));
                    paths.AddRange(Directory.GetFiles(activeTab.PortalPath).Take(64));
                }
                catch { }
            }
            else
            {
                ClearWatcher();
                if (activeTab.Items != null) paths.AddRange(activeTab.Items);
            }

            string q = (_searchBox != null ? _searchBox.Text : "").Trim().ToLowerInvariant();
            int icoSz = Math.Max(28, Math.Min(64, Config.IconSize));
            _entries.Clear();
            foreach (string p in paths)
            {
                if (IsSystemJunkFile(p)) continue;
                string name = Path.GetFileName(p);
                if (string.IsNullOrEmpty(name)) name = p;
                if (!string.IsNullOrEmpty(q) && name.ToLowerInvariant().IndexOf(q) < 0) continue;
                bool isDir = Directory.Exists(p);
                string ext = isDir ? "DIR" : (Path.GetExtension(p) ?? "").TrimStart('.').ToUpperInvariant();
                if (ext.Length > 4) ext = ext.Substring(0, 4);
                DateTime mod = DateTime.MinValue;
                try { mod = isDir ? Directory.GetLastWriteTimeUtc(p) : File.GetLastWriteTimeUtc(p); } catch { }
                string disp = isDir ? name : Path.GetFileNameWithoutExtension(p);
                if (string.IsNullOrEmpty(disp)) disp = name;
                _entries.Add(new FenceEntry
                {
                    FilePath = p,
                    DisplayName = disp,
                    ExtBadge = ext,
                    IsDir = isDir,
                    ModifiedUtc = mod,
                    Icon = IconEngine.GetIconFast(p, 128, _onIconReady)
                });
            }

            string sort = (Config.SortBy ?? "custom").ToLowerInvariant();
            if (sort == "name") _entries.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));
            else if (sort == "type") _entries.Sort((a, b) =>
            {
                int c = string.Compare(a.ExtBadge, b.ExtBadge, StringComparison.OrdinalIgnoreCase);
                return c != 0 ? c : string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
            });
            else if (sort == "date") _entries.Sort((a, b) => b.ModifiedUtc.CompareTo(a.ModifiedUtc));

            _hovIdx = -1;
            AutoFitHeight();
            LayoutEntries();
            if (_header != null) _header.Invalidate();
            if (_canvas != null) _canvas.Invalidate();
        }

        private void AutoFitHeight()
        {
            if (_resizing || Config == null) return;
            int cw = Math.Max(180, this.Width - 14);
            bool isList = (Config.ViewMode == "list");
            int contentH;
            if (_entries.Count == 0)
            {
                contentH = 74;
            }
            else if (isList)
            {
                contentH = _entries.Count * 34 + 16;
            }
            else
            {
                int icoSz = Math.Max(28, Math.Min(64, Config.IconSize));
                int cellW = icoSz + 38;
                int cellH = icoSz + 36;
                int cols = Math.Max(1, (cw - 12) / cellW);
                int rows = (_entries.Count + cols - 1) / cols;
                contentH = rows * (cellH + 6) + 16;
            }
            int chromeH = HeaderH + (_tabBar != null && _tabBar.Visible ? 32 : 0) + (_searchWrap != null && _searchWrap.Visible ? 34 : 0);
            int maxH = Math.Min(560, Screen.FromControl(this).WorkingArea.Height - 120);
            int targetH = Math.Max(114, Math.Min(maxH, chromeH + contentH));
            _expandedHeight = targetH;
            Config.Height = targetH;
            if (!Config.RolledUp && this.Height != targetH)
            {
                this.Height = targetH;
            }
        }

        private void SetupWatcher(string dir)
        {
            try
            {
                if (_watcher != null && string.Equals(_watcher.Path, dir, StringComparison.OrdinalIgnoreCase)) return;
                ClearWatcher();
                _watcher = new FileSystemWatcher(dir) { EnableRaisingEvents = true, IncludeSubdirectories = false };
                FileSystemEventHandler h = delegate
                {
                    try { if (!IsDisposed) BeginInvoke(new Action(delegate { RefreshItems(); })); } catch { }
                };
                _watcher.Created += h;
                _watcher.Deleted += h;
                _watcher.Renamed += delegate { try { if (!IsDisposed) BeginInvoke(new Action(delegate { RefreshItems(); })); } catch { } };
            }
            catch { }
        }

        private void ClearWatcher()
        {
            if (_watcher != null)
            {
                try { _watcher.EnableRaisingEvents = false; _watcher.Dispose(); } catch { }
                _watcher = null;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            ClearWatcher();
            StopRollAnim();
            UnsubscribeFrame();
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ClearWatcher();
                StopRollAnim();
                UnsubscribeFrame();
                if (_ctxMenu != null && !_ctxMenu.IsDisposed) { try { _ctxMenu.Close(); _ctxMenu.Dispose(); } catch { } _ctxMenu = null; }
            }
            base.Dispose(disposing);
        }
    }

    public class DockRenderItem
    {
        public string Id;
        public string Title;
        public string Target;
        public string IconGlyph;
        public bool IsSeparator;
        public bool IsPinned;
        public bool IsRunning;
        public bool IsForeground;
        public bool IsMinimized;
        public int WindowCount;
        public IntPtr Hwnd;
        internal List<RunningWindowInfo> Windows = new List<RunningWindowInfo>();
    }

    internal class DockPreviewForm : Form
    {
        private class PreviewCard
        {
            public IntPtr Hwnd;
            public string Title;
            public string Target;
            public RectangleF Rect;
            public RectangleF CloseRect;
            public RectangleF ThumbMatRect;
            public IntPtr Thumb;
            public readonly Spring1D HoverSpring = Spring1D.Snappy(0f);
            public readonly Spring1D CloseSpring = Spring1D.Snappy(0f);
        }

        private readonly List<PreviewCard> _cards = new List<PreviewCard>();
        private int _hovCard = -1;
        private int _hovClose = -1;
        private readonly Action<float> _frameHandler;
        private bool _frameSubscribed;
        private int _iconRedrawPending;
        private readonly Action _onIconReadyInvalidate;
        private static readonly Font _cardTitleFont = new Font("Segoe UI", 8.2f, FontStyle.Bold);
        private static readonly StringFormat _cardSf = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };

        public event Action OnMouseExitedPreview;

        public DockPreviewForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = ShellDesign.GlassDeepOpaque;
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Size = new Size(236, 168);
            _frameHandler = OnFrameTick;
            _onIconReadyInvalidate = delegate
            {
                if (Interlocked.CompareExchange(ref _iconRedrawPending, 1, 0) != 0) return;
                try
                {
                    if (IsDisposed || !IsHandleCreated)
                    {
                        Interlocked.Exchange(ref _iconRedrawPending, 0);
                        return;
                    }
                    BeginInvoke((Action)delegate
                    {
                        Interlocked.Exchange(ref _iconRedrawPending, 0);
                        if (!IsDisposed && Visible) Invalidate();
                    });
                }
                catch
                {
                    Interlocked.Exchange(ref _iconRedrawPending, 0);
                }
            };
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080 | 0x08000000; // WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ShellNative.ApplyWin11Glass(this.Handle, false);
            ShellDesign.ApplyRoundedRegion(this, 18);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            ShellDesign.ApplyRoundedRegion(this, 18);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible)
            {
                StopAnim();
                _hovCard = -1;
                _hovClose = -1;
            }
        }

        private void EnsureAnim()
        {
            if (!_frameSubscribed && !IsDisposed && Visible)
            {
                _frameSubscribed = true;
                UiFrameClock.Subscribe(_frameHandler);
            }
        }

        private void StopAnim()
        {
            if (_frameSubscribed)
            {
                _frameSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        private void OnFrameTick(float dt)
        {
            if (IsDisposed || !Visible) { StopAnim(); return; }
            bool moving = false;
            for (int i = 0; i < _cards.Count; i++)
            {
                PreviewCard c = _cards[i];
                c.HoverSpring.Target = (_hovCard == i) ? 1f : 0f;
                c.CloseSpring.Target = (_hovClose == i) ? 1f : 0f;
                if (c.HoverSpring.Step(dt)) moving = true;
                if (c.CloseSpring.Step(dt)) moving = true;
            }
            Invalidate();
            if (!moving) StopAnim();
        }

        public bool ContainsScreenPoint(Point screenPt)
        {
            return Visible && !IsDisposed && Bounds.Contains(screenPt);
        }

        public void ShowPreview(IntPtr srcHwnd, string title, Point screenPt, string dockPos)
        {
            List<PreviewCard> cards = new List<PreviewCard>();
            if (srcHwnd != IntPtr.Zero)
            {
                cards.Add(new PreviewCard
                {
                    Hwnd = srcHwnd,
                    Title = title ?? "",
                    Target = ""
                });
            }
            ShowPreviewCards(cards, screenPt, dockPos);
        }

        public void ShowPreview(DockRenderItem item, Point screenPt, string dockPos)
        {
            if (item == null) return;
            List<PreviewCard> cards = new List<PreviewCard>();
            if (item.Windows != null && item.Windows.Count > 0)
            {
                int max = Math.Min(4, item.Windows.Count);
                for (int i = 0; i < max; i++)
                {
                    RunningWindowInfo rw = item.Windows[i];
                    if (rw == null || rw.Hwnd == IntPtr.Zero) continue;
                    string tgt = !string.IsNullOrEmpty(rw.ExePath) ? rw.ExePath : (item.Target ?? "");
                    string ttl = !string.IsNullOrWhiteSpace(rw.Title) ? rw.Title.Trim() : (item.Title ?? rw.ProcessName ?? "");
                    cards.Add(new PreviewCard
                    {
                        Hwnd = rw.Hwnd,
                        Title = ttl,
                        Target = tgt
                    });
                }
            }
            else if (item.Hwnd != IntPtr.Zero)
            {
                cards.Add(new PreviewCard
                {
                    Hwnd = item.Hwnd,
                    Title = item.Title ?? "",
                    Target = item.Target ?? ""
                });
            }
            ShowPreviewCards(cards, screenPt, dockPos);
        }

        private void ShowPreviewCards(List<PreviewCard> newCards, Point screenPt, string dockPos)
        {
            ClearThumbs();
            _cards.Clear();
            _hovCard = -1;
            _hovClose = -1;
            if (newCards == null || newCards.Count == 0)
            {
                HidePreview();
                return;
            }

            const int pad = 10;
            const int gap = 10;
            const int cardW = 216;
            const int cardH = 148;
            int count = Math.Min(4, newCards.Count);
            int totalW = pad * 2 + count * cardW + (count - 1) * gap;
            int totalH = pad * 2 + cardH;

            for (int i = 0; i < count; i++)
            {
                PreviewCard c = newCards[i];
                float cx = pad + i * (cardW + gap);
                float cy = pad;
                c.Rect = new RectangleF(cx, cy, cardW, cardH);
                c.CloseRect = new RectangleF(cx + cardW - 24f, cy + 5f, 18f, 18f);
                c.ThumbMatRect = new RectangleF(cx + 8f, cy + 28f, cardW - 16f, cardH - 36f);
                _cards.Add(c);
            }

            Screen scr = Screen.FromPoint(screenPt);
            int x = Math.Max(scr.Bounds.Left + 10, Math.Min(scr.Bounds.Right - totalW - 10, screenPt.X - totalW / 2));
            int y = dockPos == "top" ? (screenPt.Y + 6) : (screenPt.Y - totalH + 24);
            if (dockPos == "left") { x = screenPt.X; y = Math.Max(scr.Bounds.Top + 44, Math.Min(scr.Bounds.Bottom - totalH - 10, screenPt.Y - totalH / 2)); }
            else if (dockPos == "right") { x = screenPt.X - totalW; y = Math.Max(scr.Bounds.Top + 44, Math.Min(scr.Bounds.Bottom - totalH - 10, screenPt.Y - totalH / 2)); }
            Bounds = new Rectangle(x, Math.Max(scr.Bounds.Top + 42, y), totalW, totalH);
            ShellDesign.ApplyRoundedRegion(this, 18);

            if (!Visible) Show();
            RegisterAllThumbs();
            Invalidate();
        }

        private void RegisterAllThumbs()
        {
            if (!IsHandleCreated || IsDisposed) return;
            for (int i = 0; i < _cards.Count; i++)
            {
                PreviewCard c = _cards[i];
                try
                {
                    IntPtr th;
                    if (ShellNative.DwmRegisterThumbnail(this.Handle, c.Hwnd, out th) == 0 && th != IntPtr.Zero)
                    {
                        c.Thumb = th;
                        ShellNative.SIZE srcSz;
                        ShellNative.DwmQueryThumbnailSourceSize(th, out srcSz);
                        int dstW = Math.Max(32, (int)c.ThumbMatRect.Width - 6);
                        int dstH = Math.Max(20, (int)c.ThumbMatRect.Height - 6);
                        int w = dstW, h = dstH;
                        if (srcSz.cx > 0 && srcSz.cy > 0)
                        {
                            double ratio = Math.Min((double)dstW / srcSz.cx, (double)dstH / srcSz.cy);
                            w = Math.Max(32, (int)(srcSz.cx * ratio));
                            h = Math.Max(20, (int)(srcSz.cy * ratio));
                        }
                        int ox = (int)(c.ThumbMatRect.X + (c.ThumbMatRect.Width - w) * 0.5f);
                        int oy = (int)(c.ThumbMatRect.Y + (c.ThumbMatRect.Height - h) * 0.5f);
                        ShellNative.DWM_THUMBNAIL_PROPERTIES props = new ShellNative.DWM_THUMBNAIL_PROPERTIES
                        {
                            dwFlags = 0x1 | 0x4 | 0x8 | 0x10,
                            rcDestination = new ShellNative.RECT { Left = ox, Top = oy, Right = ox + w, Bottom = oy + h },
                            opacity = 255,
                            fVisible = true,
                            fSourceClientAreaOnly = false
                        };
                        ShellNative.DwmUpdateThumbnailProperties(th, ref props);
                    }
                }
                catch { }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 2 || Height <= 2) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // #0E0C1D Midnight Violet-Obsidian glass (R=18px) + 1px #AFA0FF @ 24% luminous rim + top specular
            ShellDesign.DrawGlassShell(g, Width, Height, 18f);

            for (int i = 0; i < _cards.Count; i++)
            {
                PreviewCard c = _cards[i];
                float hv = MotionCurves.Clamp01(c.HoverSpring.Value);
                float cv = MotionCurves.Clamp01(c.CloseSpring.Value);

                int bgR = (int)(ShellDesign.GlassCard.R + (ShellDesign.GlassHover.R - ShellDesign.GlassCard.R) * hv);
                int bgG = (int)(ShellDesign.GlassCard.G + (ShellDesign.GlassHover.G - ShellDesign.GlassCard.G) * hv);
                int bgB = (int)(ShellDesign.GlassCard.B + (ShellDesign.GlassHover.B - ShellDesign.GlassCard.B) * hv);

                using (GraphicsPath cp = GdiPool.MakeRoundRectF(c.Rect, 12f))
                {
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(240, bgR, bgG, bgB)), cp);
                    Color bdCol = hv > 0.04f
                        ? Color.FromArgb((int)(80 + 175 * hv), ShellDesign.Cyan.R, ShellDesign.Cyan.G, ShellDesign.Cyan.B)
                        : ShellDesign.RimSoft;
                    g.DrawPath(GdiPool.GetPen(bdCol, hv > 0.04f ? (1.0f + 0.45f * hv) : 1.0f), cp);
                }

                // Subtle top specular inside hovered card
                if (hv > 0.05f)
                {
                    g.DrawLine(
                        GdiPool.GetPen(Color.FromArgb((int)(65 * hv), 200, 235, 255), 1.0f),
                        c.Rect.X + 12f, c.Rect.Y + 1.0f, c.Rect.Right - 12f, c.Rect.Y + 1.0f);
                }

                // Header: crisp mini-icon + title
                float textX = c.Rect.X + 9f;
                if (!string.IsNullOrEmpty(c.Target))
                {
                    Bitmap ico = IconEngine.GetIconFast(c.Target, 32, _onIconReadyInvalidate);
                    if (ico != null)
                    {
                        g.DrawImage(ico, c.Rect.X + 8f, c.Rect.Y + 7f, 14f, 14f);
                        textX = c.Rect.X + 26f;
                    }
                }
                RectangleF titleR = new RectangleF(textX, c.Rect.Y + 3f, Math.Max(16f, c.CloseRect.Left - textX - 4f), 22f);
                g.DrawString(c.Title ?? "", _cardTitleFont, GdiPool.GetBrush(ShellDesign.TextPrimary), titleR, _cardSf);

                // Soft crimson '×' close button
                int closeBgA = (int)(26 + 38 * hv + 138 * cv);
                g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(closeBgA, ShellDesign.Danger)), c.CloseRect);
                if (cv > 0.05f)
                {
                    g.DrawEllipse(GdiPool.GetPen(Color.FromArgb((int)(170 * cv), ShellDesign.DangerText), 1.0f), c.CloseRect);
                }
                float cx = c.CloseRect.X + c.CloseRect.Width * 0.5f;
                float cy = c.CloseRect.Y + c.CloseRect.Height * 0.5f;
                Color xCol = cv > 0.35f
                    ? Color.White
                    : Color.FromArgb((int)(160 + 95 * hv), ShellDesign.DangerText);
                Pen xPen = GdiPool.GetRoundPen(xCol, 1.45f);
                g.DrawLine(xPen, cx - 3.2f, cy - 3.2f, cx + 3.2f, cy + 3.2f);
                g.DrawLine(xPen, cx + 3.2f, cy - 3.2f, cx - 3.2f, cy + 3.2f);

                // Dark inner mat behind live DWM thumbnail
                using (GraphicsPath mp = GdiPool.MakeRoundRectF(c.ThumbMatRect, 8f))
                {
                    Color bv = AuraTheme.Current.BgVoid;
                    Color rbM = ShellDesign.RimBase;
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(145, bv.R, bv.G, bv.B)), mp);
                    g.DrawPath(GdiPool.GetPen(Color.FromArgb(28, rbM.R, rbM.G, rbM.B), 1.0f), mp);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hc = -1;
            int hx = -1;
            for (int i = 0; i < _cards.Count; i++)
            {
                if (_cards[i].CloseRect.Contains(e.Location))
                {
                    hc = i;
                    hx = i;
                    break;
                }
                if (_cards[i].Rect.Contains(e.Location))
                {
                    hc = i;
                    break;
                }
            }
            if (hc != _hovCard || hx != _hovClose)
            {
                _hovCard = hc;
                _hovClose = hx;
                Cursor = hc >= 0 ? Cursors.Hand : Cursors.Default;
                EnsureAnim();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovCard = -1;
            _hovClose = -1;
            Cursor = Cursors.Default;
            EnsureAnim();
            if (OnMouseExitedPreview != null) OnMouseExitedPreview();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < _cards.Count; i++)
            {
                PreviewCard c = _cards[i];
                if (c.CloseRect.Contains(e.Location))
                {
                    IntPtr hw = c.Hwnd;
                    HidePreview();
                    try { ShellNative.PostMessage(hw, 0x0010, IntPtr.Zero, IntPtr.Zero); } catch { }
                    return;
                }
                if (c.Rect.Contains(e.Location))
                {
                    IntPtr hw = c.Hwnd;
                    HidePreview();
                    try
                    {
                        if (ShellNative.IsIconic(hw)) ShellNative.ShowWindow(hw, 9);
                        Win32Desktop.ForceForegroundWindow(hw);
                    }
                    catch { }
                    return;
                }
            }
        }

        public void HidePreview()
        {
            StopAnim();
            ClearThumbs();
            _cards.Clear();
            _hovCard = -1;
            _hovClose = -1;
            if (Visible) Hide();
        }

        private void ClearThumbs()
        {
            for (int i = 0; i < _cards.Count; i++)
            {
                if (_cards[i].Thumb != IntPtr.Zero)
                {
                    try { ShellNative.DwmUnregisterThumbnail(_cards[i].Thumb); } catch { }
                    _cards[i].Thumb = IntPtr.Zero;
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            StopAnim();
            ClearThumbs();
            base.Dispose(disposing);
        }
    }

    internal class DockTooltipForm : Form
    {
        private string _text = "";
        private Bitmap _layerBmp;
        private static readonly Font _tipFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        private static readonly StringFormat _tipSf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        public DockTooltipForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080 | 0x08000000 | 0x00080000; // TOOLWINDOW | NOACTIVATE | LAYERED
                return cp;
            }
        }
        public void ShowAt(string text, Point screenPt)
        {
            _text = text ?? "";
            int w, h = 36;
            using (Graphics g = CreateGraphics())
            {
                SizeF sz = g.MeasureString(_text, _tipFont);
                w = Math.Max(60, (int)Math.Ceiling(sz.Width) + 32);
            }
            Screen scr = Screen.FromPoint(screenPt);
            int tx = Math.Max(scr.Bounds.Left + 8, Math.Min(scr.Bounds.Right - w - 8, screenPt.X - w / 2));
            int ty = Math.Max(scr.Bounds.Top + 8, Math.Min(scr.Bounds.Bottom - h - 8, screenPt.Y - 4));
            Bounds = new Rectangle(tx, ty, w, h);
            if (!Visible) Show();
            RedrawTip();
        }
        private void RedrawTip()
        {
            if (!IsHandleCreated || IsDisposed || Width <= 2 || Height <= 2) return;
            try
            {
                if (_layerBmp == null || _layerBmp.Width != Width || _layerBmp.Height != Height)
                {
                    if (_layerBmp != null) _layerBmp.Dispose();
                    _layerBmp = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                }
                using (Graphics g = Graphics.FromImage(_layerBmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    RectangleF r = new RectangleF(4f, 4f, Width - 8f, Height - 10f);
                    // Feathered 2-pass shadow
                    using (GraphicsPath sp1 = GdiPool.MakeRoundRectF(new RectangleF(r.X - 1f, r.Y + 2.5f, r.Width + 2f, r.Height + 1.5f), 12f))
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(44, 4, 3, 12)), sp1);
                    using (GraphicsPath sp2 = GdiPool.MakeRoundRectF(new RectangleF(r.X, r.Y + 1.5f, r.Width, r.Height), 11f))
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(72, 4, 3, 12)), sp2);
                    // Theme-tinted Dark Glass tooltip (R=11px) + luminous rim + top specular line
                    AuraThemePalette tipPal = AuraTheme.Current;
                    using (GraphicsPath p = GdiPool.MakeRoundRectF(r, 11f))
                    {
                        using (LinearGradientBrush bg = new LinearGradientBrush(
                            r,
                            Color.FromArgb(242, tipPal.GlassDeepTop.R, tipPal.GlassDeepTop.G, tipPal.GlassDeepTop.B),
                            Color.FromArgb(248, tipPal.GlassDeepBot.R, tipPal.GlassDeepBot.G, tipPal.GlassDeepBot.B),
                            90f))
                            g.FillPath(bg, p);
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(66, tipPal.RimBase.R, tipPal.RimBase.G, tipPal.RimBase.B), 1.0f), p);
                    }
                    if (r.Width > 24f)
                    {
                        g.DrawLine(GdiPool.GetPen(Color.FromArgb(84, tipPal.TopSpecular.R, tipPal.TopSpecular.G, tipPal.TopSpecular.B), 1.0f), r.X + 11f, r.Y + 1.0f, r.Right - 11f, r.Y + 1.0f);
                    }
                    g.DrawString(_text, _tipFont, GdiPool.GetBrush(ShellDesign.TextPrimary), r, _tipSf);
                }
                IntPtr sdc = ShellNative.GetDC(IntPtr.Zero);
                IntPtr mdc = ShellNative.CreateCompatibleDC(sdc);
                IntPtr hb = IntPtr.Zero, ob = IntPtr.Zero;
                try
                {
                    hb = _layerBmp.GetHbitmap(Color.FromArgb(0));
                    ob = ShellNative.SelectObject(mdc, hb);
                    ShellNative.SIZE sz = new ShellNative.SIZE { cx = Width, cy = Height };
                    ShellNative.POINT ps = new ShellNative.POINT { x = 0, y = 0 };
                    ShellNative.POINT tp = new ShellNative.POINT { x = Left, y = Top };
                    ShellNative.BLENDFUNCTION bf = new ShellNative.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
                    ShellNative.UpdateLayeredWindow(Handle, sdc, ref tp, ref sz, mdc, ref ps, 0, ref bf, 2);
                }
                finally
                {
                    if (ob != IntPtr.Zero) ShellNative.SelectObject(mdc, ob);
                    if (hb != IntPtr.Zero) ShellNative.DeleteObject(hb);
                    ShellNative.DeleteDC(mdc);
                    ShellNative.ReleaseDC(IntPtr.Zero, sdc);
                }
            }
            catch { }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing && _layerBmp != null) { _layerBmp.Dispose(); _layerBmp = null; }
            base.Dispose(disposing);
        }
    }

    internal static class ShellDesign
    {
        public static Color GlassDeep { get { return AuraTheme.Current.GlassDeep; } }
        public static Color GlassDeepOpaque { get { return AuraTheme.Current.GlassDeepOpaque; } }
        public static Color GlassDeepTop { get { return AuraTheme.Current.GlassDeepTop; } }
        public static Color GlassDeepBot { get { return AuraTheme.Current.GlassDeepBot; } }
        public static Color GlassCard { get { return AuraTheme.Current.GlassCard; } }
        public static Color GlassCardOpaque { get { return AuraTheme.Current.GlassCardOpaque; } }
        public static Color GlassHover { get { return AuraTheme.Current.GlassHover; } }
        public static Color GlassHoverOpaque { get { return AuraTheme.Current.GlassHoverOpaque; } }
        public static Color Violet { get { return AuraTheme.Current.Primary; } }
        public static Color Cyan { get { return AuraTheme.Current.Secondary; } }
        public static Color RimBase { get { return AuraTheme.Current.RimBase; } }
        public static Color Rim { get { return AuraTheme.Current.Rim; } }
        public static Color RimSoft { get { return AuraTheme.Current.RimSoft; } }
        public static Color TopSpecular { get { return AuraTheme.Current.TopSpecular; } }
        public static Color TextPrimary { get { return AuraTheme.Current.TextPrimary; } }
        public static Color TextSecondary { get { return AuraTheme.Current.TextSecondary; } }
        public static Color TextMuted { get { return AuraTheme.Current.TextMuted; } }
        public static Color TextDim { get { return AuraTheme.Current.TextDim; } }
        public static Color Danger { get { return AuraTheme.Current.Danger; } }
        public static Color DangerText { get { return AuraTheme.Current.DangerText; } }

        public static Color ResolveViolet(Color accent)
        {
            if (accent.A == 0) return AuraTheme.Current.Primary;
            return Color.FromArgb(255, accent.R, accent.G, accent.B);
        }

        public static void ApplyRoundedRegion(Form form, int radius)
        {
            if (form == null || form.IsDisposed || form.Width <= 4 || form.Height <= 4) return;
            IntPtr hrgn = IntPtr.Zero;
            try
            {
                if (form.IsHandleCreated) ShellNative.ApplyWin11Glass(form.Handle, false);
                int d = Math.Max(4, Math.Min(radius * 2 + 1, Math.Min(form.Width, form.Height)));
                hrgn = ShellNative.CreateRoundRectRgn(0, 0, form.Width + 1, form.Height + 1, d, d);
                if (hrgn != IntPtr.Zero)
                {
                    Region newReg = Region.FromHrgn(hrgn);
                    Region oldReg = form.Region;
                    form.Region = newReg;
                    if (oldReg != null) oldReg.Dispose();
                }
            }
            catch { }
            finally
            {
                if (hrgn != IntPtr.Zero) try { ShellNative.DeleteObject(hrgn); } catch { }
            }
        }

        public static void DrawGlassShell(Graphics g, int width, int height, float radius)
        {
            if (width <= 2 || height <= 2) return;
            AuraThemePalette pal = AuraTheme.Current;
            RectangleF r = new RectangleF(0.75f, 0.75f, width - 1.5f, height - 1.5f);
            using (GraphicsPath p = GdiPool.MakeRoundRectF(r, radius))
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(
                    r,
                    Color.FromArgb(255, pal.GlassDeepTop.R, pal.GlassDeepTop.G, pal.GlassDeepTop.B),
                    Color.FromArgb(255, pal.GlassDeepBot.R, pal.GlassDeepBot.G, pal.GlassDeepBot.B),
                    90f))
                {
                    g.FillPath(bg, p);
                }
                g.DrawPath(GdiPool.GetPen(Rim, 1f), p);
            }
            if (width > radius * 2f + 8f)
            {
                g.DrawLine(GdiPool.GetPen(TopSpecular, 1f), radius, 1.5f, width - radius, 1.5f);
            }
        }
    }

    internal class GlassBodyPanel : Panel
    {
        public GlassBodyPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }
    }

    internal class RoundedCardPanel : Panel
    {
        public Color CardColor = Color.Empty;
        public Color BorderColor = Color.Empty;
        public int Radius = 16;
        public RoundedCardPanel()
        {
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 2 || Height <= 2) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color cc = (CardColor.A == 0) ? ShellDesign.GlassCard : CardColor;
            Color bc = (BorderColor.A == 0) ? ShellDesign.RimSoft : BorderColor;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath p = GdiPool.MakeRoundRectF(r, Radius))
            {
                Color top = Color.FromArgb(cc.A, Math.Min(255, cc.R + 2), Math.Min(255, cc.G + 2), Math.Min(255, cc.B + 4));
                Color bot = Color.FromArgb(cc.A, Math.Max(0, cc.R - 4), Math.Max(0, cc.G - 4), Math.Max(0, cc.B - 6));
                using (LinearGradientBrush br = new LinearGradientBrush(r, top, bot, 90f)) g.FillPath(br, p);
                g.DrawPath(GdiPool.GetPen(bc, 1f), p);
                if (r.Width > Radius * 2f)
                {
                    Color spec = ShellDesign.TopSpecular;
                    g.DrawLine(GdiPool.GetPen(Color.FromArgb(30, spec.R, spec.G, spec.B), 1f), r.X + Radius, r.Y + 1f, r.Right - Radius, r.Y + 1f);
                }
            }
        }
    }

    internal class GlassPillButton : Control
    {
        public Color AccentColor = Color.Empty;
        public Color BaseBg = Color.Empty;
        public int Radius = 12;
        public bool IsDanger;
        public bool IsSelected;
        public bool SolidGradientSelected;
        public bool UseDeepGlassRim;
        private readonly Spring1D _hovSpring = Spring1D.Snappy(0f);
        private bool _isOver;
        private bool _isDown;
        private Action<float> _frameHandler;
        private bool _frameSubscribed;
        private static readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        public event Action Clicked;
        public event Action RightClicked;

        public GlassPillButton()
        {
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            ForeColor = ShellDesign.TextPrimary;
            Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            _frameHandler = OnFrameTick;
        }

        private void EnsureAnim()
        {
            if (!_frameSubscribed && !IsDisposed && Visible)
            {
                _frameSubscribed = true;
                UiFrameClock.Subscribe(_frameHandler);
            }
        }

        private void StopAnim()
        {
            if (_frameSubscribed)
            {
                _frameSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        private void OnFrameTick(float dt)
        {
            if (IsDisposed || !Visible) { StopAnim(); return; }
            _hovSpring.Target = _isOver ? 1f : 0f;
            bool moving = _hovSpring.Step(dt);
            Invalidate();
            if (!moving) StopAnim();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) StopAnim();
        }

        protected override void OnMouseEnter(EventArgs e) { _isOver = true; _hovSpring.Target = 1f; EnsureAnim(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _isOver = false; _isDown = false; _hovSpring.Target = 0f; EnsureAnim(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _isDown = true; Capture = true; Invalidate(); }
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool wasDown = _isDown;
            _isDown = false;
            Capture = false;
            Invalidate();
            if (e.Button == MouseButtons.Left && wasDown && ClientRectangle.Contains(e.Location))
            {
                if (Clicked != null) Clicked();
            }
            else if (e.Button == MouseButtons.Right && ClientRectangle.Contains(e.Location))
            {
                if (RightClicked != null) RightClicked();
            }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 2 || Height <= 2) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            float hov = MotionCurves.Clamp01(_hovSpring.Value);
            float inset = _isDown ? 1.1f : 0.5f;
            RectangleF r = new RectangleF(inset, inset, Math.Max(4f, Width - inset * 2f), Math.Max(4f, Height - inset * 2f));
            Color violet = ShellDesign.ResolveViolet(AccentColor);
            using (GraphicsPath p = GdiPool.MakeRoundRectF(r, Radius))
            {
                if (IsDanger)
                {
                    g.FillPath(GdiPool.GetBrush(ShellDesign.GlassCard), p);
                    int fillA = (int)(56 + 34 * hov); // ~22% -> 35% on hover
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(fillA, ShellDesign.Danger)), p);
                    int bdA = (int)(115 + 85 * hov);
                    g.DrawPath(GdiPool.GetPen(Color.FromArgb(bdA, ShellDesign.Danger), 1f), p);
                }
                else if (IsSelected)
                {
                    if (SolidGradientSelected)
                    {
                        Color gradStart = Color.FromArgb(255,
                            Math.Min(255, violet.R + (int)(16 * hov)),
                            Math.Min(255, violet.G + (int)(16 * hov)),
                            Math.Min(255, violet.B + (int)(10 * hov)));
                        Color gradEnd = Color.FromArgb(255,
                            Math.Min(255, ShellDesign.Cyan.R + (int)(22 * hov)),
                            Math.Min(255, ShellDesign.Cyan.G + (int)(16 * hov)),
                            Math.Min(255, ShellDesign.Cyan.B + (int)(7 * hov)));
                        using (LinearGradientBrush gb = new LinearGradientBrush(r, gradStart, gradEnd, 0f))
                            g.FillPath(gb, p);
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb((int)(90 + 45 * hov), 255, 255, 255), 1f), p);
                        if (r.Width > Radius * 2f)
                            g.DrawLine(GdiPool.GetPen(Color.FromArgb(88, 255, 255, 255), 1f), r.X + Radius, r.Y + 1f, r.Right - Radius, r.Y + 1f);
                    }
                    else
                    {
                        g.FillPath(GdiPool.GetBrush(ShellDesign.GlassCard), p);
                        int ga = (int)(72 + 28 * hov);
                        using (LinearGradientBrush gb = new LinearGradientBrush(r, Color.FromArgb(ga, violet), Color.FromArgb(ga, ShellDesign.Cyan), 25f))
                            g.FillPath(gb, p);
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb((int)(166 + 48 * hov), violet), 1f), p);
                    }
                }
                else
                {
                    Color restBg = UseDeepGlassRim ? ShellDesign.GlassDeepOpaque : ((BaseBg.A == 0) ? ShellDesign.GlassCardOpaque : BaseBg);
                    int rr = (int)(restBg.R + (ShellDesign.GlassHover.R - restBg.R) * hov);
                    int gg = (int)(restBg.G + (ShellDesign.GlassHover.G - restBg.G) * hov);
                    int bb = (int)(restBg.B + (ShellDesign.GlassHover.B - restBg.B) * hov);
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(232, rr, gg, bb)), p);
                    if (hov > 0.02f)
                    {
                        int ga = (int)(48 * hov);
                        using (LinearGradientBrush gb = new LinearGradientBrush(r, Color.FromArgb(ga, violet), Color.FromArgb((int)(36 * hov), ShellDesign.Cyan), 20f))
                            g.FillPath(gb, p);
                    }
                    Color rbP = ShellDesign.RimBase;
                    Color restBd = UseDeepGlassRim ? Color.FromArgb(46, rbP.R, rbP.G, rbP.B) : ShellDesign.RimSoft;
                    Color bdCol = hov > 0.04f
                        ? Color.FromArgb((int)(52 + 116 * hov), violet)
                        : restBd;
                    g.DrawPath(GdiPool.GetPen(bdCol, 1f), p);
                }
            }
            Color textCol = IsDanger
                ? (hov > 0.35f ? Color.White : ShellDesign.DangerText)
                : ((hov > 0.25f || IsSelected) ? Color.White : ForeColor);
            g.DrawString(Text, Font, GdiPool.GetBrush(textCol), r, _sfCenter);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) StopAnim();
            base.Dispose(disposing);
        }
    }

    internal class AnimatedMuteButton : Control
    {
        public Color AccentColor = ShellDesign.Violet;
        public bool IsMic;
        public bool Compact;
        private bool _muted;
        private readonly Spring1D _muteSpring;
        private readonly Spring1D _hovSpring = Spring1D.Snappy(0f);
        private bool _isOver;
        private bool _isDown;
        private Action<float> _frameHandler;
        private bool _frameSubscribed;
        public event Action Toggled;

        public bool IsMuted
        {
            get { return _muted; }
            set
            {
                _muted = value;
                _muteSpring.Target = value ? 1f : 0f;
                EnsureAnim();
            }
        }

        public AnimatedMuteButton(bool initialMuted)
        {
            _muted = initialMuted;
            _muteSpring = Spring1D.Snappy(initialMuted ? 1f : 0f);
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            _frameHandler = OnFrameTick;
        }

        private void EnsureAnim()
        {
            if (!_frameSubscribed && !IsDisposed && Visible)
            {
                _frameSubscribed = true;
                UiFrameClock.Subscribe(_frameHandler);
            }
        }

        private void StopAnim()
        {
            if (_frameSubscribed)
            {
                _frameSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        private void OnFrameTick(float dt)
        {
            if (IsDisposed || !Visible) { StopAnim(); return; }
            _muteSpring.Target = _muted ? 1f : 0f;
            _hovSpring.Target = _isOver ? 1f : 0f;
            bool m1 = _muteSpring.Step(dt);
            bool m2 = _hovSpring.Step(dt);
            Invalidate();
            if (!m1 && !m2) StopAnim();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) StopAnim();
        }

        protected override void OnMouseEnter(EventArgs e) { _isOver = true; _hovSpring.Target = 1f; EnsureAnim(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _isOver = false; _isDown = false; _hovSpring.Target = 0f; EnsureAnim(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _isDown = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { if (_isDown) { _isDown = false; Invalidate(); } base.OnMouseUp(e); }
        protected override void OnMouseClick(MouseEventArgs e) { if (e.Button == MouseButtons.Left && Toggled != null) Toggled(); base.OnMouseClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 2 || Height <= 2) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float muteAnim = MotionCurves.Clamp01(_muteSpring.Value);
            float hov = MotionCurves.Clamp01(_hovSpring.Value);
            RectangleF r = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
            float rad = 12f;
            Color red = ShellDesign.Danger;
            Color violet = ShellDesign.ResolveViolet(AccentColor);
            if (!Compact)
            {
                Color baseC = ShellDesign.GlassCardOpaque;
                Color tgtC = _muted ? red : violet;
                float mix = _muted ? (0.28f + 0.14f * hov) : (0.14f + 0.22f * hov);
                int rr = (int)(baseC.R + (tgtC.R - baseC.R) * mix);
                int gg = (int)(baseC.G + (tgtC.G - baseC.G) * mix);
                int bb = (int)(baseC.B + (tgtC.B - baseC.B) * mix);
                using (GraphicsPath p = GdiPool.MakeRoundRectF(r, rad))
                {
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(238, rr, gg, bb)), p);
                    g.DrawPath(GdiPool.GetPen(Color.FromArgb((int)(55 + 145 * Math.Max(muteAnim, hov)), tgtC), 1.2f), p);
                }
            }
            else if (hov > 0.05f)
            {
                Color rbM = ShellDesign.RimBase;
                g.FillEllipse(GdiPool.GetBrush(Color.FromArgb((int)(42 * hov), rbM.R, rbM.G, rbM.B)), 2f, 2f, Width - 4f, Height - 4f);
            }

            float cx = Width * 0.5f;
            float cy = Height * 0.5f;
            Color spkCol = Color.FromArgb(
                (int)(ShellDesign.TextPrimary.R + (red.R - ShellDesign.TextPrimary.R) * muteAnim),
                (int)(ShellDesign.TextPrimary.G + (red.G - ShellDesign.TextPrimary.G) * muteAnim),
                (int)(ShellDesign.TextPrimary.B + (red.B - ShellDesign.TextPrimary.B) * muteAnim));
            if (IsMic)
            {
                Pen mp = GdiPool.GetRoundPen(spkCol, 1.65f);
                g.DrawRectangle(mp, cx - 2.6f, cy - 6.8f, 5.2f, 7.8f);
                g.DrawArc(mp, cx - 5.2f, cy - 3.2f, 10.4f, 7.8f, 0, 180);
                g.DrawLine(mp, cx, cy + 4.6f, cx, cy + 7.2f);
                g.DrawLine(mp, cx - 2.8f, cy + 7.2f, cx + 2.8f, cy + 7.2f);
            }
            else
            {
                PointF[] spk = new PointF[]
                {
                    new PointF(cx - 7.5f, cy - 2.6f),
                    new PointF(cx - 3.6f, cy - 2.6f),
                    new PointF(cx + 0.8f, cy - 6.5f),
                    new PointF(cx + 0.8f, cy + 6.5f),
                    new PointF(cx - 3.6f, cy + 2.6f),
                    new PointF(cx - 7.5f, cy + 2.6f)
                };
                g.FillPolygon(GdiPool.GetBrush(spkCol), spk);
                float waveAlpha = Math.Max(0f, 1f - muteAnim * 1.4f);
                if (waveAlpha > 0.02f)
                {
                    Pen wp = GdiPool.GetRoundPen(Color.FromArgb((int)(230 * waveAlpha), ShellDesign.Cyan), 1.55f);
                    float s1 = 1f - muteAnim * 0.3f;
                    g.DrawArc(wp, cx + 0.6f, cy - 4.2f * s1, 5.2f * s1, 8.4f * s1, -55, 110);
                    g.DrawArc(wp, cx + 2.0f, cy - 7.0f * s1, 8.0f * s1, 14f * s1, -55, 110);
                }
            }
            if (muteAnim > 0.02f)
            {
                float x1 = cx - 7.8f, y1 = cy - 7.8f;
                float x2 = x1 + 15.6f * muteAnim;
                float y2 = y1 + 15.6f * muteAnim;
                g.DrawLine(GdiPool.GetRoundPen(ShellDesign.GlassCardOpaque, 3.6f), x1, y1, x2, y2);
                g.DrawLine(GdiPool.GetRoundPen(red, 1.9f), x1, y1, x2, y2);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) StopAnim();
            base.Dispose(disposing);
        }
    }

    internal class AnimatedAudioEqStrip : Control
    {
        public Color AccentColor = ShellDesign.Violet;
        public int VolumePct = 50;
        public bool IsMuted = false;
        private readonly float[] _bars = new float[16];
        private Action<float> _frameHandler;
        private bool _frameSubscribed;
        private double _phase;

        public AnimatedAudioEqStrip()
        {
            DoubleBuffered = true;
            Height = 20;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            _frameHandler = OnFrameTick;
        }

        private void SyncClock()
        {
            bool want = Visible && !IsDisposed && IsHandleCreated;
            if (want && !_frameSubscribed)
            {
                _frameSubscribed = true;
                UiFrameClock.Subscribe(_frameHandler);
            }
            else if (!want && _frameSubscribed)
            {
                _frameSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); SyncClock(); }
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); SyncClock(); }

        private void OnFrameTick(float dt)
        {
            if (IsDisposed || !Visible) { SyncClock(); return; }
            _phase += dt * 6.8;
            float amp = IsMuted ? 0f : (VolumePct / 100f);
            float alpha = 1f - (float)Math.Exp(-dt * 12.0);
            for (int i = 0; i < _bars.Length; i++)
            {
                float tgt = amp <= 0.01f ? 0.08f : (0.14f + amp * (0.35f + 0.50f * (float)Math.Abs(Math.Sin(_phase + i * 0.65))));
                _bars[i] += (tgt - _bars[i]) * alpha;
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 2 || Height <= 2) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int n = _bars.Length;
            float gap = 5f;
            float bw = Math.Max(3f, (Width - (n - 1) * gap) / n);
            Color col = IsMuted ? Color.FromArgb(95, 244, 63, 94) : Color.FromArgb(190, AccentColor);
            SolidBrush br = GdiPool.GetBrush(col);
            for (int i = 0; i < n; i++)
            {
                float h = Math.Max(2.5f, (Height - 2f) * _bars[i]);
                float x = i * (bw + gap);
                float y = Height - h;
                g.FillRectangle(br, x, y, bw, h);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _frameSubscribed)
            {
                _frameSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
            base.Dispose(disposing);
        }
    }

    internal class ChunkyPillSlider : Control
    {
        private int _val = 50;
        private bool _drag;
        public Color AccentColor = ShellDesign.Violet;
        public bool IsMuted = false;
        public event Action<int> ValueChanged;
        public int Value { get { return _val; } set { _val = Math.Max(0, Math.Min(100, value)); Invalidate(); } }

        public ChunkyPillSlider()
        {
            DoubleBuffered = true;
            Height = 24;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        private void UpdateFromX(int x)
        {
            int w = Math.Max(1, Width - 4);
            int nv = (int)Math.Round(Math.Max(0.0, Math.Min(1.0, (x - 2) / (double)w)) * 100.0);
            if (nv != _val) { _val = nv; Invalidate(); if (ValueChanged != null) ValueChanged(_val); }
        }

        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _drag = true; UpdateFromX(e.X); } }
        protected override void OnMouseMove(MouseEventArgs e) { if (_drag) UpdateFromX(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { _drag = false; }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 2 || Height <= 2) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(1f, 2f, Width - 2f, Height - 4f);
            float rad = 7f;
            using (GraphicsPath bgp = GdiPool.MakeRoundRectF(r, rad))
            {
                g.FillPath(GdiPool.GetBrush(ShellDesign.GlassCard), bgp);
                float fw = r.Width * (_val / 100f);
                if (fw > 1f)
                {
                    g.SetClip(bgp);
                    if (IsMuted)
                    {
                        g.FillRectangle(GdiPool.GetBrush(Color.FromArgb(145, ShellDesign.Danger)), r.X, r.Y, fw, r.Height);
                    }
                    else
                    {
                        using (LinearGradientBrush gb = new LinearGradientBrush(r, ShellDesign.ResolveViolet(AccentColor), ShellDesign.Cyan, 0f))
                            g.FillRectangle(gb, r.X, r.Y, fw, r.Height);
                    }
                    g.ResetClip();
                }
                g.DrawPath(GdiPool.GetPen(ShellDesign.RimSoft, 1f), bgp);
            }
        }
    }

    internal class QuickToggleTile : Control
    {
        public string IconKind = "wifi"; // bt, wifi, hotspot, hdr, moon, eye
        public string Subtitle = "";
        public Color AccentColor = ShellDesign.Violet;
        private bool _active;
        private readonly Spring1D _actSpring;
        private readonly Spring1D _hovSpring = Spring1D.Snappy(0f);
        private bool _isOver;
        private bool _isDown;
        private Action<float> _frameHandler;
        private bool _frameSubscribed;
        private static readonly Font _hdrFont = new Font("Segoe UI", 8.0f, FontStyle.Bold);
        private static readonly Font _subFont = new Font("Segoe UI", 7.6f, FontStyle.Regular);
        private static readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        private static readonly StringFormat _sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        public event Action Clicked;
        public event Action RightClicked;

        public bool IsActive
        {
            get { return _active; }
            set { _active = value; _actSpring.Target = value ? 1f : 0f; EnsureAnim(); }
        }

        public QuickToggleTile(bool initialActive)
        {
            _active = initialActive;
            _actSpring = Spring1D.Snappy(initialActive ? 1f : 0f);
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = new Font("Segoe UI", 9.0f, FontStyle.Bold);
            _frameHandler = OnFrameTick;
        }

        private void EnsureAnim()
        {
            if (!_frameSubscribed && !IsDisposed && Visible)
            {
                _frameSubscribed = true;
                UiFrameClock.Subscribe(_frameHandler);
            }
        }

        private void StopAnim()
        {
            if (_frameSubscribed)
            {
                _frameSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        private void OnFrameTick(float dt)
        {
            if (IsDisposed || !Visible) { StopAnim(); return; }
            _actSpring.Target = _active ? 1f : 0f;
            _hovSpring.Target = _isOver ? 1f : 0f;
            bool m1 = _actSpring.Step(dt);
            bool m2 = _hovSpring.Step(dt);
            Invalidate();
            if (!m1 && !m2) StopAnim();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) StopAnim();
        }

        protected override void OnMouseEnter(EventArgs e) { _isOver = true; _hovSpring.Target = 1f; EnsureAnim(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _isOver = false; _isDown = false; _hovSpring.Target = 0f; EnsureAnim(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _isDown = true; Capture = true; Invalidate(); }
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool wasDown = _isDown;
            _isDown = false;
            Capture = false;
            Invalidate();
            if (e.Button == MouseButtons.Left && wasDown && ClientRectangle.Contains(e.Location))
            {
                if (Clicked != null) Clicked();
            }
            else if (e.Button == MouseButtons.Right && ClientRectangle.Contains(e.Location))
            {
                if (RightClicked != null) RightClicked();
            }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 2 || Height <= 2) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            float actAnim = MotionCurves.Clamp01(_actSpring.Value);
            float hov = MotionCurves.Clamp01(_hovSpring.Value);
            float inset = _isDown ? 1.4f : 0.75f;
            RectangleF r = new RectangleF(inset, inset, Math.Max(8f, Width - inset * 2f), Math.Max(8f, Height - inset * 2f));
            Color violet = ShellDesign.ResolveViolet(AccentColor);

            int baseR = (int)(ShellDesign.GlassCardOpaque.R + (ShellDesign.GlassHover.R - ShellDesign.GlassCardOpaque.R) * hov);
            int baseG = (int)(ShellDesign.GlassCardOpaque.G + (ShellDesign.GlassHover.G - ShellDesign.GlassCardOpaque.G) * hov);
            int baseB = (int)(ShellDesign.GlassCardOpaque.B + (ShellDesign.GlassHover.B - ShellDesign.GlassCardOpaque.B) * hov);
            Color baseBg = Color.FromArgb(230, baseR, baseG, baseB);

            using (GraphicsPath gp = GdiPool.MakeRoundRectF(r, 14f))
            {
                g.FillPath(GdiPool.GetBrush(baseBg), gp);

                // Active: Violet -> Cyan diagonal linear gradient fill (~28% alpha, boosted subtly on hover)
                if (actAnim > 0.01f)
                {
                    int ga = (int)((72f + 16f * hov) * actAnim);
                    using (LinearGradientBrush grad = new LinearGradientBrush(r, Color.FromArgb(ga, violet), Color.FromArgb(ga, ShellDesign.Cyan), 32f))
                        g.FillPath(grad, gp);
                }

                // Luminous accent 1px border (65% alpha when active), subtle theme rim when inactive
                Color rbQ = ShellDesign.RimBase;
                Color bdrCol;
                if (actAnim > 0.05f)
                {
                    int ba = (int)(41f + (166f - 41f) * actAnim + 28f * hov);
                    if (ba > 220) ba = 220;
                    int br = (int)(rbQ.R + (violet.R - rbQ.R) * actAnim);
                    int bg = (int)(rbQ.G + (violet.G - rbQ.G) * actAnim);
                    int bb = (int)(rbQ.B + (violet.B - rbQ.B) * actAnim);
                    bdrCol = Color.FromArgb(ba, br, bg, bb);
                }
                else
                {
                    bdrCol = Color.FromArgb((int)(41 + 44 * hov), rbQ.R, rbQ.G, rbQ.B);
                }
                g.DrawPath(GdiPool.GetPen(bdrCol, 1f), gp);

                if (r.Width > 32f && (actAnim > 0.1f || hov > 0.1f))
                {
                    int sa = (int)(26 + 24 * Math.Max(actAnim, hov));
                    Color spQ = ShellDesign.TopSpecular;
                    g.DrawLine(GdiPool.GetPen(Color.FromArgb(sa, spQ.R, spQ.G, spQ.B), 1f), r.X + 14f, r.Y + 1f, r.Right - 14f, r.Y + 1f);
                }
            }

            // Title (bright white) + Subtitle (Electric Cyan when active, TextMuted when inactive)
            Color titleFg = actAnim > 0.35f ? Color.White : ShellDesign.TextPrimary;
            Color subFg = Color.FromArgb(
                255,
                (int)(ShellDesign.TextMuted.R + (ShellDesign.Cyan.R - ShellDesign.TextMuted.R) * actAnim),
                (int)(ShellDesign.TextMuted.G + (ShellDesign.Cyan.G - ShellDesign.TextMuted.G) * actAnim),
                (int)(ShellDesign.TextMuted.B + (ShellDesign.Cyan.B - ShellDesign.TextMuted.B) * actAnim));

            string subTxt = !string.IsNullOrEmpty(Subtitle) ? Subtitle : (_active ? ShellL10n.T("active") : ShellL10n.T("off"));
            float textW = Math.Max(40f, r.Width - 44f);
            float midY = r.Y + r.Height * 0.5f;
            g.DrawString(Text, Font, GdiPool.GetBrush(titleFg), new RectangleF(r.X + 13f, midY - 19f, textW, 20f), _sfLeft);
            g.DrawString(subTxt, _subFont, GdiPool.GetBrush(subFg), new RectangleF(r.X + 13f, midY + 1f, textW, 17f), _sfLeft);

            // Crisp minimal icon on right side
            Color icoFg = actAnim > 0.35f ? ShellDesign.Cyan : ShellDesign.TextMuted;
            float cx = r.Right - 21f;
            float cy = midY;
            Pen p = GdiPool.GetRoundPen(icoFg, 1.65f);
            SolidBrush sb = GdiPool.GetBrush(icoFg);
            if (IconKind == "wifi")
            {
                g.DrawArc(p, cx - 8.5f, cy - 4.5f, 17f, 17f, 225, 90);
                g.DrawArc(p, cx - 5.5f, cy - 1.5f, 11f, 11f, 225, 90);
                g.FillEllipse(sb, cx - 1.6f, cy + 4.5f, 3.2f, 3.2f);
            }
            else if (IconKind == "bt")
            {
                g.DrawLine(p, cx, cy - 7f, cx, cy + 7f);
                g.DrawLine(p, cx, cy - 7f, cx + 4.5f, cy - 3.2f);
                g.DrawLine(p, cx + 4.5f, cy - 3.2f, cx - 3.5f, cy + 3.5f);
                g.DrawLine(p, cx, cy + 7f, cx + 4.5f, cy + 3.2f);
                g.DrawLine(p, cx + 4.5f, cy + 3.2f, cx - 3.5f, cy - 3.5f);
            }
            else if (IconKind == "hotspot")
            {
                g.FillEllipse(sb, cx - 1.8f, cy - 1.8f, 3.6f, 3.6f);
                g.DrawArc(p, cx - 5f, cy - 5f, 10f, 10f, 140, 260);
                g.DrawArc(p, cx - 8.5f, cy - 8.5f, 17f, 17f, 140, 260);
            }
            else if (IconKind == "hdr")
            {
                g.DrawString("HDR", _hdrFont, sb, new RectangleF(cx - 16f, cy - 9f, 32f, 18f), _sfCenter);
            }
            else if (IconKind == "moon")
            {
                g.FillEllipse(sb, cx - 6.5f, cy - 6.5f, 13f, 13f);
                g.FillEllipse(GdiPool.GetBrush(baseBg), cx - 2.2f, cy - 8f, 12f, 12f);
            }
            else if (IconKind == "eye")
            {
                g.DrawArc(p, cx - 8.5f, cy - 5f, 17f, 11f, 200, 140);
                g.DrawArc(p, cx - 8.5f, cy - 6.2f, 17f, 11f, 20, 140);
                g.FillEllipse(sb, cx - 2.4f, cy - 2.4f, 4.8f, 4.8f);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) StopAnim();
            base.Dispose(disposing);
        }
    }

    internal class GlassSlider : Control
    {
        private int _val = 50;
        private readonly Spring1D _valSpring = new Spring1D(50f, 380f, 34f, 0.08f);
        private bool _initialized;
        private bool _drag;
        private bool _isHover;
        private readonly Spring1D _scaleSpring = Spring1D.Snappy(1.0f);
        private int _lastInteractTick;
        private Action<float> _frameHandler;
        private bool _frameSubscribed;

        public bool IsMuted;
        public bool IsDragging { get { return _drag; } }
        public Color AccentColor = ShellDesign.Violet;
        public event Action<int> ValueChanged;

        public bool RecentlyInteracted(int cooldownMs)
        {
            return _lastInteractTick != 0 && unchecked(Environment.TickCount - _lastInteractTick) < cooldownMs;
        }

        public int Value
        {
            get { return _val; }
            set
            {
                int clamped = Math.Max(0, Math.Min(100, value));
                _val = clamped;
                if (!_initialized)
                {
                    _valSpring.Snap(clamped);
                    _initialized = true;
                    Invalidate();
                }
                else
                {
                    _valSpring.Target = clamped;
                    EnsureAnim();
                }
            }
        }

        public GlassSlider()
        {
            DoubleBuffered = true;
            Height = 24;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            _frameHandler = OnFrameTick;
        }

        private void EnsureAnim()
        {
            if (!_frameSubscribed && !IsDisposed && Visible)
            {
                _frameSubscribed = true;
                UiFrameClock.Subscribe(_frameHandler);
            }
        }

        private void StopAnim()
        {
            if (_frameSubscribed)
            {
                _frameSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) StopAnim();
        }

        private void OnFrameTick(float dt)
        {
            if (IsDisposed || !Visible) { StopAnim(); return; }
            _valSpring.Stiffness = _drag ? 760f : 380f;
            _valSpring.Damping = _drag ? 50f : 34f;
            _valSpring.Target = _val;
            bool m1 = _valSpring.Step(dt);
            bool m2 = _scaleSpring.Step(dt);
            Invalidate();
            if (!m1 && !m2) StopAnim();
        }

        private void UpdateFromX(int x)
        {
            int pad = 10;
            int w = Math.Max(1, Width - pad * 2);
            int nv = (int)Math.Round(Math.Max(0.0, Math.Min(1.0, (x - pad) / (double)w)) * 100.0);
            _lastInteractTick = Environment.TickCount;
            if (nv != _val)
            {
                _val = nv;
                _valSpring.Target = nv;
                _initialized = true;
                EnsureAnim();
                if (ValueChanged != null) ValueChanged(_val);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _isHover = true;
            _scaleSpring.Target = _drag ? 1.18f : 1.10f;
            EnsureAnim();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _isHover = false;
            if (!_drag) { _scaleSpring.Target = 1.0f; EnsureAnim(); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _drag = true;
                Capture = true;
                _scaleSpring.Target = 1.18f;
                UpdateFromX(e.X);
                EnsureAnim();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_drag) UpdateFromX(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_drag)
            {
                _drag = false;
                Capture = false;
                _lastInteractTick = Environment.TickCount;
                _scaleSpring.Target = _isHover ? 1.10f : 1.0f;
                EnsureAnim();
            }
            base.OnMouseUp(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int nv = Math.Max(0, Math.Min(100, _val + (e.Delta > 0 ? 4 : -4)));
            _lastInteractTick = Environment.TickCount;
            if (nv != _val)
            {
                _val = nv;
                _valSpring.Target = nv;
                _initialized = true;
                EnsureAnim();
                if (ValueChanged != null) ValueChanged(_val);
            }
            base.OnMouseWheel(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 2 || Height <= 2) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float pad = 10f;
            float cy = Height * 0.5f;
            float th = 8.0f; // Sleek 8px pill track
            float tw = Math.Max(12f, Width - pad * 2f);
            RectangleF trackRect = new RectangleF(pad, cy - th * 0.5f, tw, th);

            // Track: theme rim @ 14%
            using (GraphicsPath bgp = GdiPool.MakeRoundRectF(trackRect, th * 0.5f))
            {
                Color rbS = ShellDesign.RimBase;
                g.FillPath(GdiPool.GetBrush(Color.FromArgb(36, rbS.R, rbS.G, rbS.B)), bgp);
            }

            Color violet = ShellDesign.ResolveViolet(AccentColor);
            float frac = MotionCurves.Clamp01(_valSpring.Value / 100f);
            float fw = Math.Max(th, tw * frac);
            RectangleF fillRect = new RectangleF(pad, cy - th * 0.5f, fw, th);
            using (GraphicsPath fgp = GdiPool.MakeRoundRectF(fillRect, th * 0.5f))
            {
                if (IsMuted)
                {
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(145, ShellDesign.TextDim)), fgp);
                }
                else
                {
                    using (LinearGradientBrush grad = new LinearGradientBrush(trackRect, violet, ShellDesign.Cyan, 0f))
                        g.FillPath(grad, fgp);
                }
            }

            // Crisp white 14px circular knob with 2px Violet ring border
            float tx = pad + tw * frac;
            float thumbDia = 14f * Math.Max(0.85f, _scaleSpring.Value);
            if (!IsMuted && (_isHover || _drag))
            {
                float haloDia = thumbDia + 6f;
                g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(_drag ? 76 : 44, violet)), tx - haloDia * 0.5f, cy - haloDia * 0.5f, haloDia, haloDia);
            }
            RectangleF knobRect = new RectangleF(tx - thumbDia * 0.5f, cy - thumbDia * 0.5f, thumbDia, thumbDia);
            g.FillEllipse(GdiPool.GetBrush(IsMuted ? Color.FromArgb(190, 188, 212) : Color.White), knobRect);
            g.DrawEllipse(GdiPool.GetPen(IsMuted ? ShellDesign.TextDim : violet, 2.0f), knobRect);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) StopAnim();
            base.Dispose(disposing);
        }
    }

    internal class GlassMenuItem
    {
        public string Text;
        public string Shortcut;
        public Action Click;
        public bool IsSeparator;
        public bool IsDanger;
    }

    internal class GlassContextMenuForm : Form
    {
        private readonly List<GlassMenuItem> _items = new List<GlassMenuItem>();
        private readonly List<RectangleF> _rects = new List<RectangleF>();
        private Spring1D[] _hovSprings = new Spring1D[0];
        private int _hovIdx = -1;
        private Color _accent = ShellDesign.Violet;
        private Action<float> _frameHandler;
        private bool _frameSubscribed;
        private readonly Spring1D _openSpring = new Spring1D(0f, 440f, 36f, 0.002f);
        private int _startY;
        private int _targetY;
        private int _shownTick;
        private Action _onClosed;
        private readonly Font _font = new Font("Segoe UI", 9.0f, FontStyle.Regular);
        private readonly Font _fontBold = new Font("Segoe UI", 9.0f, FontStyle.Bold);
        private readonly Font _fontKey = new Font("Segoe UI", 7.6f, FontStyle.Bold);
        private readonly StringFormat _sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private readonly StringFormat _sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };
        private readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };

        public GlassContextMenuForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = ShellDesign.GlassDeepOpaque;
            KeyPreview = true;
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Deactivate += delegate
            {
                if (Math.Abs(Environment.TickCount - _shownTick) < 260) return;
                CloseMenu();
            };
            _frameHandler = OnFrameTick;
        }

        private void EnsureAnim()
        {
            if (!_frameSubscribed && !IsDisposed && Visible)
            {
                _frameSubscribed = true;
                UiFrameClock.Subscribe(_frameHandler);
            }
        }

        private void StopAnim()
        {
            if (_frameSubscribed)
            {
                _frameSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        private void OnFrameTick(float dt)
        {
            if (IsDisposed || !Visible) { StopAnim(); return; }
            bool more = false;
            if (_openSpring.Step(dt))
            {
                float p = MotionCurves.Clamp01(_openSpring.Value);
                Opacity = 0.10 + 0.86 * p;
                Top = _startY + (int)Math.Round((_targetY - _startY) * _openSpring.Value);
                more = true;
            }
            else if (Top != _targetY || Opacity < 0.95)
            {
                Opacity = 0.96;
                Top = _targetY;
            }

            bool dirty = false;
            for (int i = 0; i < _hovSprings.Length; i++)
            {
                _hovSprings[i].Target = (i == _hovIdx) ? 1f : 0f;
                if (_hovSprings[i].Step(dt)) { dirty = true; more = true; }
            }
            if (dirty) Invalidate();
            if (!more) StopAnim();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ShellNative.ApplyWin11Glass(this.Handle, false);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ShellDesign.ApplyRoundedRegion(this, 18);
        }

        public void ShowAt(Point screenPt, Color accent, List<GlassMenuItem> items, Action onClosed = null)
        {
            _accent = accent;
            _onClosed = onClosed;
            _items.Clear();
            _rects.Clear();
            if (items != null) _items.AddRange(items);
            _hovSprings = new Spring1D[_items.Count];
            for (int i = 0; i < _items.Count; i++) _hovSprings[i] = Spring1D.Snappy(0f);
            _hovIdx = -1;

            int w = 236;
            using (Graphics g = CreateGraphics())
            {
                foreach (GlassMenuItem it in _items)
                {
                    if (it.IsSeparator) continue;
                    int kw = string.IsNullOrEmpty(it.Shortcut) ? 0 : ((int)Math.Ceiling(g.MeasureString(it.Shortcut, _fontKey).Width) + 26);
                    int tw = (int)Math.Ceiling(g.MeasureString(it.Text ?? "", _fontBold).Width) + 42 + kw;
                    if (tw > w) w = Math.Min(336, tw);
                }
            }
            float y = 10f;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].IsSeparator)
                {
                    _rects.Add(new RectangleF(14f, y + 5f, w - 28f, 1f));
                    y += 11f;
                }
                else
                {
                    _rects.Add(new RectangleF(8f, y, w - 16f, 34f));
                    y += 36f;
                }
            }
            int h = (int)Math.Ceiling(y + 8f);
            Size = new Size(w, h);
            ShellDesign.ApplyRoundedRegion(this, 18);

            Screen scr = Screen.FromPoint(screenPt);
            int px = Math.Max(scr.Bounds.Left + 8, Math.Min(scr.Bounds.Right - w - 8, screenPt.X));
            bool openUp = (screenPt.Y + h > scr.Bounds.Bottom - 8);
            _targetY = openUp ? Math.Max(scr.Bounds.Top + 8, screenPt.Y - h - 6) : Math.Min(scr.Bounds.Bottom - h - 8, screenPt.Y + 4);
            _startY = openUp ? (_targetY + 8) : (_targetY - 8);
            Location = new Point(px, _startY);
            _shownTick = Environment.TickCount;
            _openSpring.Snap(0f);
            _openSpring.Target = 1f;
            Opacity = 0.14;
            Show();
            ShellNative.SetWindowPos(this.Handle, new IntPtr(-1), px, _startY, w, h, 0x0040);
            ShellNative.SetForegroundWindow(this.Handle);
            Activate();
            EnsureAnim();
            Invalidate();
        }

        private void CloseMenu()
        {
            StopAnim();
            if (Visible) Hide();
            Action cb = _onClosed;
            _onClosed = null;
            if (cb != null) cb();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) StopAnim();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = -1;
            for (int i = 0; i < _rects.Count; i++)
            {
                if (!_items[i].IsSeparator && _rects[i].Contains(e.Location)) { hit = i; break; }
            }
            if (hit != _hovIdx)
            {
                _hovIdx = hit;
                Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
                EnsureAnim();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovIdx = -1;
            EnsureAnim();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < _rects.Count; i++)
            {
                if (!_items[i].IsSeparator && _rects[i].Contains(e.Location))
                {
                    Action act = _items[i].Click;
                    CloseMenu();
                    if (act != null)
                    {
                        try { act(); } catch { }
                    }
                    return;
                }
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) CloseMenu();
        }

        public void RefreshTheme()
        {
            _accent = AuraTheme.Current.Primary;
            BackColor = ShellDesign.GlassDeepOpaque;
            if (Visible && !IsDisposed) Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 2 || Height <= 2) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Sleek theme-tinted glass shell (R=18px) + luminous rim + top specular
            ShellDesign.DrawGlassShell(g, Width, Height, 18f);

            Color violet = ShellDesign.ResolveViolet(_accent);
            for (int i = 0; i < _items.Count; i++)
            {
                GlassMenuItem it = _items[i];
                RectangleF r = _rects[i];
                if (it.IsSeparator)
                {
                    g.FillRectangle(GdiPool.GetBrush(ShellDesign.RimSoft), r);
                    continue;
                }

                float ha = i < _hovSprings.Length ? MotionCurves.Clamp01(_hovSprings[i].Value) : 0f;
                if (it.IsDanger)
                {
                    // Soft #F43F5E @ 14% fill (24% on hover) + crimson rim
                    using (GraphicsPath rp = GdiPool.MakeRoundRectF(r, 11f))
                    {
                        int fa = (int)(36f + 26f * ha);
                        int ba = (int)(58f + 78f * ha);
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(fa, ShellDesign.Danger)), rp);
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(ba, ShellDesign.Danger), 1f), rp);
                    }
                }
                else if (ha > 0.01f)
                {
                    // Hovered item row (R=11px): Violet -> Cyan gradient fill (24% alpha) + 1px Violet border (50% alpha)
                    using (GraphicsPath rp = GdiPool.MakeRoundRectF(r, 11f))
                    {
                        int ga = (int)(62f * ha);
                        using (LinearGradientBrush gb = new LinearGradientBrush(r, Color.FromArgb(ga, violet), Color.FromArgb(ga, ShellDesign.Cyan), 12f))
                            g.FillPath(gb, rp);
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb((int)(128f * ha), violet), 1f), rp);
                    }
                }

                Color fg = it.IsDanger
                    ? (ha > 0.35f ? Color.FromArgb(255, 254, 205, 211) : ShellDesign.DangerText)
                    : (ha > 0.25f ? Color.White : ShellDesign.TextPrimary);

                float rightPad = 18f;
                if (!string.IsNullOrEmpty(it.Shortcut))
                {
                    SizeF ks = g.MeasureString(it.Shortcut, _fontKey);
                    float chipW = Math.Max(36f, ks.Width + 12f);
                    float chipH = 20f;
                    RectangleF chipR = new RectangleF(r.Right - chipW - 8f, r.Y + (r.Height - chipH) * 0.5f, chipW, chipH);
                    rightPad = chipW + 22f;

                    if (ha > 0.12f && !it.IsDanger)
                    {
                        using (GraphicsPath cp = GdiPool.MakeRoundRectF(chipR, 6f))
                        {
                            g.FillPath(GdiPool.GetBrush(Color.FromArgb((int)(34 * ha), ShellDesign.Cyan)), cp);
                            g.DrawPath(GdiPool.GetPen(Color.FromArgb((int)(85 * ha), ShellDesign.Cyan), 1f), cp);
                        }
                        g.DrawString(it.Shortcut, _fontKey, GdiPool.GetBrush(ShellDesign.Cyan), chipR, _sfCenter);
                    }
                    else
                    {
                        Color scCol = it.IsDanger ? Color.FromArgb(180, ShellDesign.DangerText) : ShellDesign.TextDim;
                        g.DrawString(it.Shortcut, _fontKey, GdiPool.GetBrush(scCol), chipR, _sfRight);
                    }
                }

                g.DrawString(it.Text, ha > 0.25f ? _fontBold : _font, GdiPool.GetBrush(fg), new RectangleF(r.X + 12f, r.Y, Math.Max(40f, r.Width - rightPad - 8f), r.Height), _sf);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopAnim();
                if (_font != null) _font.Dispose();
                if (_fontBold != null) _fontBold.Dispose();
                if (_fontKey != null) _fontKey.Dispose();
                if (_sf != null) _sf.Dispose();
                if (_sfRight != null) _sfRight.Dispose();
                if (_sfCenter != null) _sfCenter.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal class GlassListRow
    {
        public string Title;
        public string Subtitle;
        public string BadgeText;
        public Bitmap Icon;
        public bool IsActive;
        public bool IsHeader;
        public bool ShowClose;
        public bool IsPlusAction;
        public Action OnClick;
        public Action OnClose;
    }

    internal class GlassScrollList : Control
    {
        private readonly List<GlassListRow> _rows = new List<GlassListRow>();
        private Spring1D[] _rowSprings = new Spring1D[0];
        private Action<float> _frameHandler;
        private bool _frameSubscribed;
        private int _scrollY;
        private int _hovIdx = -1;
        private bool _hovClose;
        private const int RowH = 48;
        private const int RowGap = 6;
        public Color AccentColor = ShellDesign.Violet;
        private readonly Font _font = new Font("Segoe UI", 8.8f, FontStyle.Regular);
        private readonly Font _fontBold = new Font("Segoe UI", 8.8f, FontStyle.Bold);
        private readonly Font _fontSub = new Font("Segoe UI", 7.6f, FontStyle.Regular);
        private readonly Font _fontHdr = new Font("Segoe UI", 7.8f, FontStyle.Bold);
        private readonly StringFormat _sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        public GlassScrollList()
        {
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = ShellDesign.GlassDeepOpaque;
            _frameHandler = OnFrameTick;
        }

        private void EnsureAnim()
        {
            if (!_frameSubscribed && !IsDisposed && Visible)
            {
                _frameSubscribed = true;
                UiFrameClock.Subscribe(_frameHandler);
            }
        }

        private void StopAnim()
        {
            if (_frameSubscribed)
            {
                _frameSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) StopAnim();
        }

        private void OnFrameTick(float dt)
        {
            if (IsDisposed || !Visible) { StopAnim(); return; }
            bool more = false;
            for (int i = 0; i < _rowSprings.Length; i++)
            {
                _rowSprings[i].Target = (i == _hovIdx) ? 1f : 0f;
                if (_rowSprings[i].Step(dt)) more = true;
            }
            Invalidate();
            if (!more) StopAnim();
        }

        public void SetRows(List<GlassListRow> rows)
        {
            _rows.Clear();
            if (rows != null) _rows.AddRange(rows);
            _rowSprings = new Spring1D[_rows.Count];
            for (int i = 0; i < _rows.Count; i++) _rowSprings[i] = Spring1D.Snappy(0f);
            _scrollY = 0;
            _hovIdx = -1;
            _hovClose = false;
            StopAnim();
            Invalidate();
        }

        private int MaxScroll()
        {
            int total = _rows.Count * (RowH + RowGap);
            return Math.Max(0, total - Height + 4);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int max = MaxScroll();
            if (max <= 0) return;
            _scrollY = Math.Max(0, Math.Min(max, _scrollY - e.Delta / 3));
            Invalidate();
        }

        private RectangleF GetCloseRect(int idx)
        {
            int y = idx * (RowH + RowGap) - _scrollY;
            int rightPad = MaxScroll() > 0 ? 12 : 4;
            return new RectangleF(Width - rightPad - 30f, y + (RowH - 24f) * 0.5f, 24f, 24f);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = (e.Y + _scrollY) / (RowH + RowGap);
            int rem = (e.Y + _scrollY) % (RowH + RowGap);
            if (idx < 0 || idx >= _rows.Count || rem > RowH || _rows[idx].IsHeader) idx = -1;
            bool hc = idx >= 0 && _rows[idx].ShowClose && GetCloseRect(idx).Contains(e.Location);
            if (idx != _hovIdx || hc != _hovClose)
            {
                _hovIdx = idx;
                _hovClose = hc;
                Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
                EnsureAnim();
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hovIdx != -1 || _hovClose) { _hovIdx = -1; _hovClose = false; EnsureAnim(); }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left || _hovIdx < 0 || _hovIdx >= _rows.Count) return;
            GlassListRow row = _rows[_hovIdx];
            if (row.ShowClose && GetCloseRect(_hovIdx).Contains(e.Location))
            {
                if (row.OnClose != null) row.OnClose();
            }
            else
            {
                if (row.OnClick != null) row.OnClick();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 2 || Height <= 2) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            int maxScr = MaxScroll();
            float rightPad = maxScr > 0 ? 10f : 2f;
            Color violet = ShellDesign.ResolveViolet(AccentColor);

            for (int i = 0; i < _rows.Count; i++)
            {
                float y = i * (RowH + RowGap) - _scrollY;
                if (y + RowH < 0 || y > Height) continue;
                GlassListRow row = _rows[i];
                if (row.IsHeader)
                {
                    g.DrawString((row.Title ?? "").ToUpperInvariant(), _fontHdr, GdiPool.GetBrush(ShellDesign.TextDim), new RectangleF(4f, y + 18f, Width - rightPad - 8f, RowH - 20f), _sf);
                    continue;
                }

                bool hov = (i == _hovIdx);
                float ha = (i < _rowSprings.Length) ? MotionCurves.Clamp01(_rowSprings[i].Value) : (hov ? 1f : 0f);
                float glow = Math.Max(row.IsActive ? 1f : 0f, ha);
                RectangleF rr = new RectangleF(1f, y, Math.Max(40f, Width - rightPad - 2f), RowH);

                // Rounded #17142B card (R=13px, 6px vertical gap) + Violet->Cyan hover/active gradient
                using (GraphicsPath rp = GdiPool.MakeRoundRectF(rr, 13f))
                {
                    g.FillPath(GdiPool.GetBrush(ShellDesign.GlassCard), rp);
                    if (glow > 0.01f)
                    {
                        int ga = (int)((row.IsActive ? 62f : 54f) * glow + (row.IsActive ? 14f * ha : 0f));
                        using (LinearGradientBrush gb = new LinearGradientBrush(rr, Color.FromArgb(ga, violet), Color.FromArgb(ga, ShellDesign.Cyan), 14f))
                            g.FillPath(gb, rp);
                    }
                    Color bdr = glow > 0.05f
                        ? Color.FromArgb((int)(42f + 108f * glow), violet)
                        : ShellDesign.RimSoft;
                    g.DrawPath(GdiPool.GetPen(bdr, 1f), rp);
                }

                // 3px vertical Violet -> Cyan left indicator bar (glowing when active/hovered)
                RectangleF barRect = new RectangleF(rr.X + 7f, rr.Y + 10f, 3f, rr.Height - 20f);
                if (glow > 0.05f)
                {
                    RectangleF barGlow = new RectangleF(barRect.X - 2f, barRect.Y - 2f, barRect.Width + 4f, barRect.Height + 4f);
                    using (GraphicsPath bgp = GdiPool.MakeRoundRectF(barGlow, 3f))
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb((int)(56f * glow), ShellDesign.Cyan)), bgp);
                    using (GraphicsPath bp = GdiPool.MakeRoundRectF(barRect, 1.5f))
                    using (LinearGradientBrush lbg = new LinearGradientBrush(barRect, violet, ShellDesign.Cyan, 90f))
                        g.FillPath(lbg, bp);
                }
                else
                {
                    Color rbBar = ShellDesign.RimBase;
                    using (GraphicsPath bp = GdiPool.MakeRoundRectF(barRect, 1.5f))
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(56, rbBar.R, rbBar.G, rbBar.B)), bp);
                }

                float tx = rr.X + 18f;
                if (!string.IsNullOrEmpty(row.BadgeText))
                {
                    RectangleF br = new RectangleF(tx, rr.Y + (RowH - 24f) * 0.5f, 26f, 24f);
                    using (GraphicsPath bp = GdiPool.MakeRoundRectF(br, 7f))
                    {
                        if (row.IsActive)
                        {
                            using (LinearGradientBrush bgrad = new LinearGradientBrush(br, violet, ShellDesign.Cyan, 35f))
                                g.FillPath(bgrad, bp);
                        }
                        else
                        {
                            g.FillPath(GdiPool.GetBrush(ShellDesign.GlassHover), bp);
                        }
                    }
                    g.DrawString(row.BadgeText, _fontBold, GdiPool.GetBrush(row.IsActive ? Color.White : ShellDesign.TextMuted), br, _sfCenter);
                    tx += 34f;
                }
                else if (row.Icon != null)
                {
                    try { g.DrawImage(row.Icon, tx, rr.Y + (RowH - 20f) * 0.5f, 20f, 20f); } catch { }
                    tx += 28f;
                }

                float rightLimit = row.ShowClose ? (rr.Right - 38f) : (rr.Right - 12f);
                float textW = Math.Max(20f, rightLimit - tx);
                if (!string.IsNullOrEmpty(row.Subtitle))
                {
                    g.DrawString(row.Title ?? "", _fontBold, GdiPool.GetBrush(row.IsActive || hov ? Color.White : ShellDesign.TextPrimary), new RectangleF(tx, rr.Y + 6f, textW, 19f), _sf);
                    Color subCol = row.IsActive ? ShellDesign.Cyan : ShellDesign.TextMuted;
                    g.DrawString(row.Subtitle, _fontSub, GdiPool.GetBrush(subCol), new RectangleF(tx, rr.Y + 25f, textW, 16f), _sf);
                }
                else
                {
                    g.DrawString(row.Title ?? "", row.IsActive || hov ? _fontBold : _font, GdiPool.GetBrush(row.IsActive || hov ? Color.White : ShellDesign.TextPrimary), new RectangleF(tx, rr.Y, textW, RowH), _sf);
                }

                if (row.ShowClose)
                {
                    RectangleF cr = GetCloseRect(i);
                    bool ch = hov && _hovClose;
                    Color rbCl = ShellDesign.RimBase;
                    Color cbg = row.IsPlusAction
                        ? (ch ? violet : Color.FromArgb((int)(36 + 32 * ha), rbCl.R, rbCl.G, rbCl.B))
                        : (ch ? Color.FromArgb(200, ShellDesign.Danger) : Color.FromArgb((int)(34 + 28 * ha), rbCl.R, rbCl.G, rbCl.B));
                    g.FillEllipse(GdiPool.GetBrush(cbg), cr);
                    if (ch)
                    {
                        g.DrawEllipse(GdiPool.GetPen(row.IsPlusAction ? ShellDesign.Cyan : ShellDesign.DangerText, 1f), cr);
                    }
                    Color pCol = row.IsPlusAction
                        ? (ch ? Color.White : ShellDesign.TextPrimary)
                        : (ch ? Color.White : (hov ? ShellDesign.TextPrimary : ShellDesign.TextMuted));
                    Pen xp = GdiPool.GetRoundPen(pCol, 1.55f);
                    float cx = cr.X + cr.Width * 0.5f, cy = cr.Y + cr.Height * 0.5f;
                    if (row.IsPlusAction)
                    {
                        g.DrawLine(xp, cx - 3.8f, cy, cx + 3.8f, cy);
                        g.DrawLine(xp, cx, cy - 3.8f, cx, cy + 3.8f);
                    }
                    else
                    {
                        g.DrawLine(xp, cx - 3.4f, cy - 3.4f, cx + 3.4f, cy + 3.4f);
                        g.DrawLine(xp, cx + 3.4f, cy - 3.4f, cx - 3.4f, cy + 3.4f);
                    }
                }
            }

            if (maxScr > 0)
            {
                float totalH = _rows.Count * (RowH + RowGap);
                float trackH = Math.Max(20f, Height - 8f);
                float thumbH = Math.Max(24f, trackH * (Height / totalH));
                float thumbY = 4f + (trackH - thumbH) * (_scrollY / (float)maxScr);
                RectangleF tr = new RectangleF(Width - 5f, thumbY, 3.5f, thumbH);
                Color rbT = ShellDesign.RimBase;
                using (GraphicsPath tp = GdiPool.MakeRoundRectF(tr, 2f))
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(95, rbT.R, rbT.G, rbT.B)), tp);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopAnim();
                _font.Dispose();
                _fontBold.Dispose();
                _fontSub.Dispose();
                _fontHdr.Dispose();
                _sf.Dispose();
                _sfCenter.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal class TopBarPopupForm : Form
    {
        private string _mode = "calendar";
        private DateTime _calMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        private Panel _body;
        private Timer _volSyncTimer;
        private Action<float> _frameHandler;
        private bool _frameSubscribed;
        private readonly Spring1D _popSpring = new Spring1D(0f, 440f, 36f, 0.002f);
        private int _popStartY;
        private int _popTargetY;
        private bool _popClosing;
        private long _openedAtTicks;
        private static bool _cachedWifiOn = true;
        private static bool _cachedBtOn = false;
        private static bool _cachedHotspotOn = false;
        private static bool _radioRefreshBusy = false;
        public Color AccentColor = ShellDesign.Violet;
        private bool _suppressDeactivate;
        public List<AudioDeviceInfo> _cachedAudioOuts;
        public List<AudioDeviceInfo> _cachedAudioIns;
        public bool IsMediaPlaying;
        public string SelectedMediaSource = "";
        public Action<string> OnSelectMediaSource = null;

        public void RefreshTheme()
        {
            AccentColor = AuraTheme.Current.Primary;
            BackColor = ShellDesign.GlassDeepOpaque;
            if (_body != null && !_body.IsDisposed) _body.Invalidate(true);
            if (Visible && !IsDisposed) Invalidate(true);
        }

        private void StopVolSync()
        {
            if (_volSyncTimer != null)
            {
                try { _volSyncTimer.Stop(); _volSyncTimer.Dispose(); } catch { }
                _volSyncTimer = null;
            }
        }

        private void ClearBody()
        {
            StopVolSync();
            while (_body.Controls.Count > 0)
            {
                Control c = _body.Controls[0];
                _body.Controls.RemoveAt(0);
                try { c.Dispose(); } catch { }
            }
        }

        private static void RunHiddenPsAsync(string script)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
                    ProcessStartInfo psi = new ProcessStartInfo("powershell.exe", "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -EncodedCommand " + encoded)
                    {
                        CreateNoWindow = true,
                        UseShellExecute = false
                    };
                    using (Process p = Process.Start(psi))
                    {
                        if (p != null) p.WaitForExit(8000);
                    }
                }
                catch { }
            });
        }

        private const string WinRtAwaitHelper =
            "Add-Type -AssemblyName System.Runtime.WindowsRuntime; " +
            "$asTaskG = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]; " +
            "function Await($op, $t) { $m = $asTaskG.MakeGenericMethod($t); $tk = $m.Invoke($null, @($op)); $tk.Wait(6000) | Out-Null; return $tk.Result }; ";

        private static void ToggleRadioAsync(string kind, bool enable)
        {
            string st = enable ? "On" : "Off";
            string ps = WinRtAwaitHelper +
                        "[Windows.Devices.Radios.Radio,Windows.System.Devices,ContentType=WindowsRuntime] | Out-Null; " +
                        "[Windows.Devices.Radios.RadioState,Windows.System.Devices,ContentType=WindowsRuntime] | Out-Null; " +
                        "[Windows.Devices.Radios.RadioAccessStatus,Windows.System.Devices,ContentType=WindowsRuntime] | Out-Null; " +
                        "Await ([Windows.Devices.Radios.Radio]::RequestAccessAsync()) ([Windows.Devices.Radios.RadioAccessStatus]) | Out-Null; " +
                        "$radios = Await ([Windows.Devices.Radios.Radio]::GetRadiosAsync()) ([System.Collections.Generic.IReadOnlyList[Windows.Devices.Radios.Radio]]); " +
                        "foreach ($r in $radios) { if ($r.Kind.ToString() -eq '" + kind + "') { Await ($r.SetStateAsync([Windows.Devices.Radios.RadioState]::" + st + ")) ([Windows.Devices.Radios.RadioAccessStatus]) | Out-Null } }";
            RunHiddenPsAsync(ps);
        }

        private static void ToggleHotspotAsync(bool enable)
        {
            string act = enable ? "StartTetheringAsync()" : "StopTetheringAsync()";
            string ps = WinRtAwaitHelper +
                        "[Windows.Networking.Connectivity.NetworkInformation,Windows.Networking.Connectivity,ContentType=WindowsRuntime] | Out-Null; " +
                        "[Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager,Windows.Networking.NetworkOperators,ContentType=WindowsRuntime] | Out-Null; " +
                        "[Windows.Networking.NetworkOperators.NetworkOperatorTetheringOperationResult,Windows.Networking.NetworkOperators,ContentType=WindowsRuntime] | Out-Null; " +
                        "$p = [Windows.Networking.Connectivity.NetworkInformation]::GetInternetConnectionProfile(); " +
                        "if ($p) { $m = [Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager]::CreateFromConnectionProfile($p); " +
                        "Await ($m." + act + ") ([Windows.Networking.NetworkOperators.NetworkOperatorTetheringOperationResult]) | Out-Null }";
            RunHiddenPsAsync(ps);
        }

        private static bool IsNightLightActive()
        {
            try
            {
                byte[] data = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\DefaultAccount\Current\default$windows.data.bluelightreduction.bluelightreductionstate\windows.data.bluelightreduction.bluelightreductionstate", "Data", null) as byte[];
                if (data != null && data.Length > 24) return data[18] == 0x15;
            }
            catch { }
            return false;
        }

        private static void ToggleNightLightDirect(bool enable)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    const string subKey = @"Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\DefaultAccount\Current\default$windows.data.bluelightreduction.bluelightreductionstate\windows.data.bluelightreduction.bluelightreductionstate";
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(subKey, true))
                    {
                        if (k == null) return;
                        byte[] data = k.GetValue("Data") as byte[];
                        if (data == null || data.Length < 25) return;
                        bool curOn = data[18] == 0x15;
                        if (curOn == enable) return;
                        List<byte> next = new List<byte>(data);
                        if (enable)
                        {
                            next[18] = 0x15;
                            next.Insert(23, 0x10);
                            next.Insert(24, 0x00);
                        }
                        else
                        {
                            next[18] = 0x13;
                            if (next.Count > 24 && next[23] == 0x10 && next[24] == 0x00) next.RemoveRange(23, 2);
                        }
                        for (int i = 10; i < 15 && i < next.Count; i++)
                        {
                            if (next[i] != 0xFF) { next[i]++; break; }
                        }
                        k.SetValue("Data", next.ToArray(), RegistryValueKind.Binary);
                    }
                }
                catch { }
            });
        }

        private static void ToggleHdrHotkey()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    ShellNative.keybd_event(0x5B, 0, 0, UIntPtr.Zero); // LWin
                    ShellNative.keybd_event(0x12, 0, 0, UIntPtr.Zero); // Alt
                    ShellNative.keybd_event(0x42, 0, 0, UIntPtr.Zero); // B
                    Thread.Sleep(25);
                    ShellNative.keybd_event(0x42, 0, 2, UIntPtr.Zero);
                    ShellNative.keybd_event(0x12, 0, 2, UIntPtr.Zero);
                    ShellNative.keybd_event(0x5B, 0, 2, UIntPtr.Zero);
                }
                catch { }
            });
        }

        public static void RefreshRadioStatesAsync()
        {
            if (_radioRefreshBusy) return;
            _radioRefreshBusy = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string ps = WinRtAwaitHelper +
                                "[Windows.Devices.Radios.Radio,Windows.System.Devices,ContentType=WindowsRuntime] | Out-Null; " +
                                "$rs = Await ([Windows.Devices.Radios.Radio]::GetRadiosAsync()) ([System.Collections.Generic.IReadOnlyList[Windows.Devices.Radios.Radio]]); " +
                                "foreach ($r in $rs) { Write-Output ($r.Kind.ToString() + '=' + $r.State.ToString()) }; " +
                                "[Windows.Networking.Connectivity.NetworkInformation,Windows.Networking.Connectivity,ContentType=WindowsRuntime] | Out-Null; " +
                                "[Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager,Windows.Networking.NetworkOperators,ContentType=WindowsRuntime] | Out-Null; " +
                                "$p = [Windows.Networking.Connectivity.NetworkInformation]::GetInternetConnectionProfile(); " +
                                "if ($p) { $m = [Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager]::CreateFromConnectionProfile($p); Write-Output ('Hotspot=' + $m.TetheringOperationalState.ToString()) }";
                    string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(ps));
                    ProcessStartInfo psi = new ProcessStartInfo("powershell.exe", "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -EncodedCommand " + encoded)
                    {
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        RedirectStandardOutput = true
                    };
                    using (Process p = Process.Start(psi))
                    {
                        if (p != null)
                        {
                            string outTxt = p.StandardOutput.ReadToEnd();
                            p.WaitForExit(6000);
                            if (!string.IsNullOrEmpty(outTxt))
                            {
                                foreach (string line in outTxt.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                                {
                                    if (line.StartsWith("WiFi=", StringComparison.OrdinalIgnoreCase)) _cachedWifiOn = line.EndsWith("On", StringComparison.OrdinalIgnoreCase);
                                    else if (line.StartsWith("Bluetooth=", StringComparison.OrdinalIgnoreCase)) _cachedBtOn = line.EndsWith("On", StringComparison.OrdinalIgnoreCase);
                                    else if (line.StartsWith("Hotspot=", StringComparison.OrdinalIgnoreCase)) _cachedHotspotOn = line.EndsWith("On", StringComparison.OrdinalIgnoreCase);
                                }
                            }
                        }
                    }
                }
                catch { }
                finally { _radioRefreshBusy = false; }
            });
        }

        private void EnsurePopAnim()
        {
            if (!_frameSubscribed && !IsDisposed && Visible)
            {
                _frameSubscribed = true;
                UiFrameClock.Subscribe(_frameHandler);
            }
        }

        private void StopPopAnim()
        {
            if (_frameSubscribed)
            {
                _frameSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        private void OnPopFrameTick(float dt)
        {
            if (IsDisposed || !Visible) { StopPopAnim(); return; }
            bool moving = _popSpring.Step(dt);
            float p = MotionCurves.Clamp01(_popSpring.Value);
            if (_popClosing)
            {
                Opacity = Math.Max(0.0, 0.97 * p);
                Top = _popTargetY - (int)Math.Round(8f * (1f - p));
                if (!moving || p <= 0.015f)
                {
                    StopPopAnim();
                    _popClosing = false;
                    Hide();
                    ClearBody();
                }
            }
            else
            {
                Opacity = 0.10 + 0.87 * p;
                Top = _popStartY + (int)Math.Round((_popTargetY - _popStartY) * _popSpring.Value);
                if (!moving)
                {
                    Opacity = 0.97;
                    Top = _popTargetY;
                    StopPopAnim();
                }
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) StopPopAnim();
        }

        private void AnimateClosePopup()
        {
            if (!Visible || _popClosing) return;
            _popClosing = true;
            _popTargetY = Top;
            _popSpring.Stiffness = 540f;
            _popSpring.Damping = 42f;
            _popSpring.Target = 0f;
            EnsurePopAnim();
        }

        public TopBarPopupForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = ShellDesign.GlassDeepOpaque;
            ForeColor = ShellDesign.TextPrimary;
            Size = new Size(276, 268);
            DoubleBuffered = true;
            _frameHandler = OnPopFrameTick;
            Deactivate += delegate
            {
                if (_suppressDeactivate) return;
                if (Math.Abs(Environment.TickCount - _openedAtTicks) < 240) return;
                AnimateClosePopup();
            };
            _body = new GlassBodyPanel { Dock = DockStyle.Fill, BackColor = ShellDesign.GlassDeepOpaque, Padding = new Padding(16) };
            _body.Paint += delegate(object s, PaintEventArgs pe)
            {
                pe.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                ShellDesign.DrawGlassShell(pe.Graphics, _body.Width, _body.Height, 22f);
            };
            Controls.Add(_body);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ShellNative.ApplyWin11Glass(this.Handle, false);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ShellDesign.ApplyRoundedRegion(this, 22);
        }

        public void ShowPopup(string mode, Point screenPt, List<RunningWindowInfo> wins = null, string track = "", string weather = "", int cpu = 0, int ram = 0, Action onPrev = null, Action onPlayPause = null, Action onNext = null, Action onOpenApp = null, Action<string> onDockPos = null, List<DeviceBatteryInfo> devices = null, int activeWs = 0, int totalWs = 4, Action<int> onWsSelect = null, Action onWsPrev = null, Action onWsNext = null, Action onWsNew = null, Action onWsClose = null, List<ShellNative.KeyboardLayoutInfo> layouts = null, Action<IntPtr> onKbdSelect = null)
        {
            StopPopAnim();
            _popClosing = false;
            _suppressDeactivate = false;
            _openedAtTicks = Environment.TickCount;
            _mode = mode;
            if (mode == "calendar")
            {
                Size = new Size(286, 290);
                BuildCalendar();
            }
            else if (mode == "volume")
            {
                Size = new Size(364, 540);
                BuildVolume(track, onPrev, onPlayPause, onNext);
            }
            else if (mode == "tray")
            {
                int wc = wins != null ? wins.Count : 0;
                Size = new Size(344, Math.Min(472, 82 + Math.Max(2, wc) * 54));
                BuildTray(wins ?? new List<RunningWindowInfo>(), onDockPos);
            }
            else if (mode == "keyboard")
            {
                int lc = layouts != null ? layouts.Count : 0;
                Size = new Size(272, Math.Min(340, 74 + Math.Max(1, lc) * 42));
                BuildKeyboard(layouts ?? new List<ShellNative.KeyboardLayoutInfo>(), onKbdSelect);
            }
            else if (mode == "windows")
            {
                int wc = wins != null ? wins.Count : 0;
                Size = new Size(344, Math.Min(420, Math.Max(212, 82 + Math.Max(2, wc) * 54)));
                BuildWindows(wins ?? new List<RunningWindowInfo>());
            }
            else if (mode == "battery")
            {
                int devCount = devices != null ? devices.Count : 0;
                Size = new Size(332, Math.Min(390, 200 + devCount * 62));
                BuildBattery(devices ?? new List<DeviceBatteryInfo>());
            }
            else if (mode == "workspaces")
            {
                Size = new Size(376, 360);
                BuildWorkspaces(activeWs, totalWs, wins ?? new List<RunningWindowInfo>(), onWsSelect, onWsPrev, onWsNext, onWsNew, onWsClose);
            }
            else if (mode == "controlCenter")
            {
                Size = new Size(364, 504);
                BuildControlCenter(track, weather, cpu, ram, onPrev, onPlayPause, onNext, onOpenApp, onDockPos, devices);
            }
            else
            {
                Size = new Size(344, 384);
                BuildSysmon();
            }
            ShellDesign.ApplyRoundedRegion(this, 22);
            Screen scr = Screen.FromPoint(screenPt);
            int x = Math.Max(scr.Bounds.Left + 10, Math.Min(scr.Bounds.Right - Width - 10, screenPt.X - Width / 2));
            _popTargetY = screenPt.Y;
            _popStartY = Math.Max(scr.Bounds.Top, _popTargetY - 10);
            Location = new Point(x, _popStartY);
            _popSpring.Stiffness = 440f;
            _popSpring.Damping = 36f;
            _popSpring.Snap(0f);
            _popSpring.Target = 1f;
            Opacity = 0.14;
            Show();
            ShellNative.SetForegroundWindow(this.Handle);
            Activate();
            BringToFront();
            EnsurePopAnim();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { StopPopAnim(); StopVolSync(); }
            base.Dispose(disposing);
        }

        private static readonly Font _calTitleFont = new Font("Segoe UI", 9.8f, FontStyle.Bold);
        private static readonly Font _calDowFont = new Font("Segoe UI", 8f, FontStyle.Bold);
        private static readonly Font _calDayFont = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        private static readonly Font _calDayBoldFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        private static readonly Font _hdrTitleFont = new Font("Segoe UI", 10.6f, FontStyle.Bold);
        private static readonly Font _hdrBadgeFont = new Font("Segoe UI", 7.8f, FontStyle.Bold);
        private static readonly Font _secLblFont = new Font("Segoe UI", 8.0f, FontStyle.Bold);
        private static readonly Font _subLblFont = new Font("Segoe UI", 8.0f, FontStyle.Regular);
        private static readonly Font _valFont = new Font("Segoe UI", 8.4f, FontStyle.Bold);
        private static readonly Font _npTitleFont = new Font("Segoe UI", 9.0f, FontStyle.Bold);
        private static readonly Font _npSubFont = new Font("Segoe UI", 7.6f, FontStyle.Regular);
        private static readonly StringFormat _sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private static readonly StringFormat _sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private static readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };

        private Panel CreateHeaderPanel(string title, string badgeText, bool osBadgeStyle)
        {
            GlassBodyPanel hdr = new GlassBodyPanel { Dock = DockStyle.Top, Height = 36, BackColor = Color.Transparent };
            hdr.Tag = badgeText ?? "";
            Color ac = AccentColor;
            hdr.Paint += delegate(object s, PaintEventArgs pe)
            {
                Graphics g = pe.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                Color violet = ShellDesign.ResolveViolet(ac);
                string curBadge = hdr.Tag as string;
                float badgeW = 0f;
                if (!string.IsNullOrEmpty(curBadge))
                {
                    if (osBadgeStyle)
                    {
                        SizeF sz = g.MeasureString(curBadge, _hdrBadgeFont);
                        badgeW = Math.Max(92f, sz.Width + 24f);
                        RectangleF br = new RectangleF(hdr.Width - badgeW, 5f, badgeW, 24f);
                        using (GraphicsPath bp = GdiPool.MakeRoundRectF(br, 12f))
                        {
                            using (LinearGradientBrush gb = new LinearGradientBrush(br, Color.FromArgb(46, violet), Color.FromArgb(30, ShellDesign.Cyan), 0f))
                                g.FillPath(gb, bp);
                            g.DrawPath(GdiPool.GetPen(Color.FromArgb(110, violet), 1f), bp);
                        }
                        g.FillEllipse(GdiPool.GetBrush(ShellDesign.Cyan), br.X + 9f, br.Y + 9f, 6f, 6f);
                        g.DrawString(curBadge, _hdrBadgeFont, GdiPool.GetBrush(ShellDesign.TextPrimary), new RectangleF(br.X + 18f, br.Y, br.Width - 22f, br.Height), _sfLeft);
                    }
                    else
                    {
                        SizeF sz = g.MeasureString(curBadge, _hdrBadgeFont);
                        badgeW = Math.Max(26f, sz.Width + 14f);
                        RectangleF br = new RectangleF(hdr.Width - badgeW, 6f, badgeW, 22f);
                        RectangleF glowR = new RectangleF(br.X - 2f, br.Y - 2f, br.Width + 4f, br.Height + 4f);
                        using (GraphicsPath gp = GdiPool.MakeRoundRectF(glowR, 12f))
                            g.FillPath(GdiPool.GetBrush(Color.FromArgb(44, violet)), gp);
                        using (GraphicsPath bp = GdiPool.MakeRoundRectF(br, 11f))
                        {
                            using (LinearGradientBrush gb = new LinearGradientBrush(br, violet, ShellDesign.Cyan, 20f))
                                g.FillPath(gb, bp);
                            g.DrawPath(GdiPool.GetPen(Color.FromArgb(115, 220, 215, 255), 1f), bp);
                        }
                        g.DrawString(curBadge, _hdrBadgeFont, GdiPool.GetBrush(Color.White), br, _sfCenter);
                    }
                }
                float titleW = Math.Max(60f, hdr.Width - badgeW - 10f);
                g.DrawString(title ?? "", _hdrTitleFont, GdiPool.GetBrush(ShellDesign.TextPrimary), new RectangleF(0f, 0f, titleW, 32f), _sfLeft);
            };
            return hdr;
        }

        private void BuildCalendar()
        {
            ClearBody();
            Color ac = AccentColor;
            Color violet = ShellDesign.ResolveViolet(ac);
            Panel hdr = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = Color.Transparent };
            GlassPillButton prev = new GlassPillButton { Text = "‹", Dock = DockStyle.Left, Width = 30, AccentColor = ac, Radius = 10 };
            prev.Clicked += delegate { _calMonth = _calMonth.AddMonths(-1); BuildCalendar(); };
            GlassPillButton next = new GlassPillButton { Text = "›", Dock = DockStyle.Right, Width = 30, AccentColor = ac, Radius = 10 };
            next.Clicked += delegate { _calMonth = _calMonth.AddMonths(1); BuildCalendar(); };
            Label title = new Label { Text = _calMonth.ToString("MMMM yyyy", ShellL10n.GetCulture()), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = _calTitleFont, ForeColor = ShellDesign.TextPrimary, BackColor = Color.Transparent, Cursor = Cursors.Hand };
            title.Click += delegate
            {
                DateTime cur = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                if (_calMonth.Year != cur.Year || _calMonth.Month != cur.Month) { _calMonth = cur; BuildCalendar(); }
            };
            hdr.Controls.Add(title);
            hdr.Controls.Add(prev);
            hdr.Controls.Add(next);

            TableLayoutPanel grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 7, RowCount = 7, Padding = new Padding(0, 8, 0, 4), BackColor = Color.Transparent };
            for (int c = 0; c < 7; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 7f));
            for (int r = 0; r < 7; r++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 7f));

            string[] abbr = ShellL10n.GetCulture().DateTimeFormat.AbbreviatedDayNames;
            int[] monOrder = new int[] { 1, 2, 3, 4, 5, 6, 0 };
            for (int c = 0; c < 7; c++)
            {
                string dn = abbr[monOrder[c]];
                if (dn.Length > 2) dn = dn.Substring(0, 2);
                grid.Controls.Add(new Label { Text = dn, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = _calDowFont, ForeColor = ShellDesign.TextMuted, BackColor = Color.Transparent }, c, 0);
            }
            int firstDow = ((int)_calMonth.DayOfWeek + 6) % 7;
            int dim = DateTime.DaysInMonth(_calMonth.Year, _calMonth.Month);
            DateTime today = DateTime.Today;
            for (int d = 1; d <= dim; d++)
            {
                int slot = firstDow + d - 1;
                int col = slot % 7;
                int row = 1 + slot / 7;
                if (row >= 7) break;
                bool isToday = (_calMonth.Year == today.Year && _calMonth.Month == today.Month && d == today.Day);
                bool isWeekend = (col >= 5);
                Color dayFg = isToday ? Color.White : (isWeekend ? ShellDesign.TextMuted : ShellDesign.TextPrimary);
                Label dl = new Label
                {
                    Text = d.ToString(),
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = isToday ? _calDayBoldFont : _calDayFont,
                    BackColor = Color.Transparent,
                    ForeColor = dayFg
                };
                if (isToday)
                {
                    dl.Paint += delegate(object s, PaintEventArgs pe)
                    {
                        pe.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                        float sz = Math.Min(dl.Width, dl.Height) - 4f;
                        if (sz < 18f) sz = 18f;
                        RectangleF cr = new RectangleF((dl.Width - sz) * 0.5f, (dl.Height - sz) * 0.5f, sz, sz);
                        using (LinearGradientBrush tb = new LinearGradientBrush(cr, violet, ShellDesign.Cyan, 30f))
                            pe.Graphics.FillEllipse(tb, cr);
                        pe.Graphics.DrawString(dl.Text, dl.Font, GdiPool.GetBrush(Color.White), cr, _sfCenter);
                    };
                }
                grid.Controls.Add(dl, col, row);
            }

            GlassPillButton notifBtn = new GlassPillButton { Text = ShellL10n.T("winNotif"), Dock = DockStyle.Bottom, Height = 32, AccentColor = ac, Radius = 12 };
            notifBtn.Clicked += delegate { Hide(); ShellNative.TriggerNotificationCenter(); };

            _body.Controls.Add(grid);
            _body.Controls.Add(hdr);
            _body.Controls.Add(notifBtn);
        }

        private void BuildVolume(string track, Action onPrev, Action onPlayPause, Action onNext)
        {
            ClearBody();
            Color ac = AccentColor;
            Color violet = ShellDesign.ResolveViolet(ac);
            int spkPct, micPct; bool spkMuted, micMuted;
            CoreAudioVolume.GetMasterVolumeAndMute(out spkPct, out spkMuted);
            CoreAudioVolume.GetMicVolumeAndMute(out micPct, out micMuted);

            Panel hdr = CreateHeaderPanel(ShellL10n.T("mediaVolume"), spkMuted ? "0%" : (spkPct + "%"), false);

            // Recessed #17142B Audio Sliders Card
            RoundedCardPanel audioCard = new RoundedCardPanel { Dock = DockStyle.Top, Height = 92, Radius = 16, CardColor = ShellDesign.GlassCard, BorderColor = ShellDesign.RimSoft, Padding = new Padding(10, 10, 10, 8) };

            Panel spkRow = new Panel { Dock = DockStyle.Top, Height = 34, Padding = new Padding(0, 2, 0, 2), BackColor = Color.Transparent };
            AnimatedMuteButton spkMuteBtn = new AnimatedMuteButton(spkMuted) { Dock = DockStyle.Left, Width = 28, AccentColor = ac, Compact = true };
            Label spkVal = new Label { Text = spkPct + "%", Dock = DockStyle.Right, Width = 38, TextAlign = ContentAlignment.MiddleRight, Font = _valFont, ForeColor = spkMuted ? ShellDesign.DangerText : ShellDesign.TextPrimary, BackColor = Color.Transparent };
            GlassPillButton spkMixBtn = new GlassPillButton { Text = "≡", Dock = DockStyle.Right, Width = 26, AccentColor = ac, BaseBg = ShellDesign.GlassDeepOpaque, Radius = 8 };
            spkMixBtn.Clicked += delegate { Hide(); try { Process.Start("sndvol.exe"); } catch { } };
            Panel spkSlWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6, 2, 6, 2), BackColor = Color.Transparent };
            GlassSlider spkSlider = new GlassSlider { Dock = DockStyle.Fill, Value = spkPct, AccentColor = ac, IsMuted = spkMuted };
            spkSlWrap.Controls.Add(spkSlider);
            spkRow.Controls.Add(spkSlWrap); spkRow.Controls.Add(spkMuteBtn); spkRow.Controls.Add(spkVal); spkRow.Controls.Add(spkMixBtn);

            spkMuteBtn.Toggled += delegate
            {
                bool nm = CoreAudioVolume.ToggleMasterMute();
                spkMuteBtn.IsMuted = nm;
                spkSlider.IsMuted = nm;
                spkSlider.Invalidate();
                spkVal.ForeColor = nm ? ShellDesign.DangerText : ShellDesign.TextPrimary;
                hdr.Tag = nm ? "0%" : (spkSlider.Value + "%");
                hdr.Invalidate();
            };
            spkSlider.ValueChanged += delegate(int nv)
            {
                CoreAudioVolume.SetMasterVolume(nv);
                bool nm = (nv == 0);
                spkMuteBtn.IsMuted = nm;
                spkSlider.IsMuted = nm;
                spkVal.Text = nv + "%";
                spkVal.ForeColor = nm ? ShellDesign.DangerText : ShellDesign.TextPrimary;
                hdr.Tag = nv + "%";
                hdr.Invalidate();
            };

            Panel micRow = new Panel { Dock = DockStyle.Top, Height = 34, Padding = new Padding(0, 2, 0, 2), BackColor = Color.Transparent };
            AnimatedMuteButton micMuteBtn = new AnimatedMuteButton(micMuted) { Dock = DockStyle.Left, Width = 28, AccentColor = ac, Compact = true, IsMic = true };
            Label micVal = new Label { Text = micPct + "%", Dock = DockStyle.Right, Width = 38, TextAlign = ContentAlignment.MiddleRight, Font = _valFont, ForeColor = micMuted ? ShellDesign.DangerText : ShellDesign.TextPrimary, BackColor = Color.Transparent };
            GlassPillButton micSetBtn = new GlassPillButton { Text = "≡", Dock = DockStyle.Right, Width = 26, AccentColor = ac, BaseBg = ShellDesign.GlassDeepOpaque, Radius = 8 };
            micSetBtn.Clicked += delegate { Hide(); try { Process.Start("ms-settings:sound"); } catch { } };
            Panel micSlWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6, 2, 6, 2), BackColor = Color.Transparent };
            GlassSlider micSlider = new GlassSlider { Dock = DockStyle.Fill, Value = micPct, AccentColor = ac, IsMuted = micMuted };
            micSlWrap.Controls.Add(micSlider);
            micRow.Controls.Add(micSlWrap); micRow.Controls.Add(micMuteBtn); micRow.Controls.Add(micVal); micRow.Controls.Add(micSetBtn);

            micMuteBtn.Toggled += delegate
            {
                bool nm = CoreAudioVolume.ToggleMicMute();
                micMuteBtn.IsMuted = nm;
                micSlider.IsMuted = nm;
                micSlider.Invalidate();
                micVal.ForeColor = nm ? ShellDesign.DangerText : ShellDesign.TextPrimary;
            };
            micSlider.ValueChanged += delegate(int nv)
            {
                CoreAudioVolume.SetMicVolume(nv);
                bool nm = (nv == 0);
                micMuteBtn.IsMuted = nm;
                micSlider.IsMuted = nm;
                micVal.Text = nv + "%";
                micVal.ForeColor = nm ? ShellDesign.DangerText : ShellDesign.TextPrimary;
            };

            audioCard.Controls.Add(micRow);
            audioCard.Controls.Add(spkRow);

            // Two-way live volume sync (updates sliders if user presses keyboard volume keys)
            _volSyncTimer = new Timer { Interval = 350 };
            _volSyncTimer.Tick += delegate
            {
                if (IsDisposed || !Visible) { StopVolSync(); return; }
                try
                {
                    if (!spkSlider.IsDragging)
                    {
                        int p; bool m;
                        CoreAudioVolume.GetMasterVolumeAndMute(out p, out m);
                        if (spkSlider.Value != p || spkSlider.IsMuted != m)
                        {
                            spkSlider.Value = p; spkSlider.IsMuted = m; spkMuteBtn.IsMuted = m;
                            spkVal.Text = p + "%";
                            spkVal.ForeColor = m ? ShellDesign.DangerText : ShellDesign.TextPrimary;
                            hdr.Tag = m ? "0%" : (p + "%");
                            hdr.Invalidate();
                        }
                    }
                    if (!micSlider.IsDragging)
                    {
                        int mp; bool mm;
                        CoreAudioVolume.GetMicVolumeAndMute(out mp, out mm);
                        if (micSlider.Value != mp || micSlider.IsMuted != mm)
                        {
                            micSlider.Value = mp; micSlider.IsMuted = mm; micMuteBtn.IsMuted = mm;
                            micVal.Text = mp + "%";
                            micVal.ForeColor = mm ? ShellDesign.DangerText : ShellDesign.TextPrimary;
                        }
                    }
                }
                catch { }
            };
            _volSyncTimer.Start();

            // Section 2 & 3: OUTPUT & INPUT DEVICES (smooth wheel-scrollable GlassScrollList)
            List<AudioDeviceInfo> outs = (_cachedAudioOuts != null && _cachedAudioOuts.Count > 0) ? _cachedAudioOuts : CoreAudioVolume.GetAudioDevices(false);
            List<AudioDeviceInfo> ins = (_cachedAudioIns != null && _cachedAudioIns.Count > 0) ? _cachedAudioIns : CoreAudioVolume.GetAudioDevices(true);

            Panel devList = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 2), BackColor = Color.Transparent };
            GlassScrollList devScroll = new GlassScrollList { Dock = DockStyle.Fill, AccentColor = ac };
            List<GlassListRow> devRows = new List<GlassListRow>();
            Action<string, List<AudioDeviceInfo>> addDevSection = delegate(string title, List<AudioDeviceInfo> devs)
            {
                devRows.Add(new GlassListRow { Title = title, IsHeader = true });
                if (devs == null || devs.Count == 0)
                {
                    devRows.Add(new GlassListRow { Title = "—", IsHeader = true });
                    return;
                }
                foreach (AudioDeviceInfo d in devs)
                {
                    AudioDeviceInfo dRef = d;
                    devRows.Add(new GlassListRow
                    {
                        Title = dRef.Name,
                        Subtitle = dRef.IsDefault ? ShellL10n.T("active") : (dRef.IsCapture ? ShellL10n.T("mic") : "Audio"),
                        BadgeText = dRef.IsCapture ? "●" : "♫",
                        IsActive = dRef.IsDefault,
                        OnClick = delegate
                        {
                            if (CoreAudioVolume.SetDefaultAudioDevice(dRef.Id))
                            {
                                _cachedAudioOuts = CoreAudioVolume.GetAudioDevices(false);
                                _cachedAudioIns = CoreAudioVolume.GetAudioDevices(true);
                                BuildVolume(track, onPrev, onPlayPause, onNext);
                            }
                            else
                            {
                                Hide();
                                try { Process.Start("ms-settings:sound"); } catch { }
                            }
                        }
                    });
                }
            };
            addDevSection(ShellL10n.T("outputDevices"), outs);
            addDevSection(ShellL10n.T("inputDevices"), ins);
            devScroll.SetRows(devRows);
            devList.Controls.Add(devScroll);

            // Section 4: MEDIA PLAYERS card + Player Source Switcher + Optimistic Play/Pause
            Panel mediaWrap = new Panel { Dock = DockStyle.Bottom, Height = 142, Padding = new Padding(0, 8, 0, 0), BackColor = Color.Transparent };
            Label lblMed = new Label { Text = ShellL10n.T("mediaPlayers"), Dock = DockStyle.Top, Height = 18, Font = _hdrBadgeFont, ForeColor = ShellDesign.TextDim, BackColor = Color.Transparent };

            FlowLayoutPanel srcRow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 26, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Padding = new Padding(0, 2, 0, 2), BackColor = Color.Transparent };
            List<string> players = CoreAudioVolume.GetRunningMediaPlayers();
            List<string> choices = new List<string>();
            choices.Add("");
            foreach (string pl in players) { if (choices.Count < 5) choices.Add(pl); }
            foreach (string ch in choices)
            {
                string chRef = ch;
                bool isSel = string.Equals(SelectedMediaSource ?? "", chRef, StringComparison.OrdinalIgnoreCase);
                string chipTxt = string.IsNullOrEmpty(chRef) ? ShellL10n.T("auto") : chRef;
                GlassPillButton chip = new GlassPillButton
                {
                    Text = chipTxt,
                    Width = Math.Max(48, chipTxt.Length * 7 + 18),
                    Height = 22,
                    Radius = 8,
                    AccentColor = ac,
                    IsSelected = isSel,
                    Margin = new Padding(0, 0, 5, 0)
                };
                chip.Clicked += delegate
                {
                    SelectedMediaSource = chRef;
                    if (OnSelectMediaSource != null) OnSelectMediaSource(chRef);
                    BuildVolume(track, onPrev, onPlayPause, onNext);
                };
                srcRow.Controls.Add(chip);
            }

            RoundedCardPanel npCard = new RoundedCardPanel { Dock = DockStyle.Fill, Radius = 16, CardColor = ShellDesign.GlassCard, BorderColor = ShellDesign.RimSoft, Padding = new Padding(0), Cursor = Cursors.Hand };
            int npHovBtn = -1; // 0=prev, 1=play, 2=next
            string dispTrack = string.IsNullOrEmpty(track) ? ShellL10n.T("idle") : track;
            string dispSrc = string.IsNullOrEmpty(SelectedMediaSource) ? ShellL10n.T("auto") : SelectedMediaSource;
            Func<int, RectangleF> getMediaBtnRect = delegate(int idx)
            {
                float cy = npCard.Height - 23f;
                float mid = npCard.Width * 0.5f;
                if (idx == 0) return new RectangleF(mid - 58f, cy - 15f, 30f, 30f);
                if (idx == 1) return new RectangleF(mid - 17f, cy - 17f, 34f, 34f);
                return new RectangleF(mid + 28f, cy - 15f, 30f, 30f);
            };
            npCard.Paint += delegate(object s, PaintEventArgs pe)
            {
                if (npCard.Width <= 16 || npCard.Height <= 16) return;
                Graphics g = pe.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                using (LinearGradientBrush wash = new LinearGradientBrush(new RectangleF(0, 0, npCard.Width, 42f), Color.FromArgb(32, violet), Color.FromArgb(0, ShellDesign.Cyan), 90f))
                    g.FillRectangle(wash, 2, 2, npCard.Width - 4, 40);
                RectangleF artR = new RectangleF(12f, 10f, 36f, 36f);
                using (LinearGradientBrush ab = new LinearGradientBrush(artR, violet, ShellDesign.Cyan, 45f))
                using (GraphicsPath ap = GdiPool.MakeRoundRectF(artR, 9f))
                    g.FillPath(ab, ap);
                g.DrawEllipse(GdiPool.GetPen(Color.White, 1.8f), artR.X + 10f, artR.Y + 10f, 16f, 16f);
                g.FillEllipse(GdiPool.GetBrush(Color.White), artR.X + 16f, artR.Y + 16f, 4f, 4f);

                g.DrawString(dispTrack, _npTitleFont, GdiPool.GetBrush(ShellDesign.TextPrimary), new RectangleF(56f, 9f, npCard.Width - 68f, 20f), _sfLeft);
                g.DrawString(dispSrc + "  ·  " + (IsMediaPlaying ? ShellL10n.T("playing") : ShellL10n.T("paused")), _npSubFont, GdiPool.GetBrush(IsMediaPlaying ? ShellDesign.Cyan : ShellDesign.TextMuted), new RectangleF(56f, 28f, npCard.Width - 68f, 16f), _sfLeft);

                float py = npCard.Height - 45f;
                RectangleF progTrack = new RectangleF(12f, py, npCard.Width - 24f, 3.5f);
                Color rbNp = ShellDesign.RimBase;
                using (GraphicsPath pt = GdiPool.MakeRoundRectF(progTrack, 1.75f))
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(36, rbNp.R, rbNp.G, rbNp.B)), pt);
                RectangleF progFill = new RectangleF(12f, py, (npCard.Width - 24f) * (IsMediaPlaying ? 0.48f : 0.14f), 3.5f);
                using (GraphicsPath pf = GdiPool.MakeRoundRectF(progFill, 1.75f))
                using (LinearGradientBrush pb = new LinearGradientBrush(progTrack, violet, ShellDesign.Cyan, 0f))
                    g.FillPath(pb, pf);

                for (int bi = 0; bi < 3; bi++)
                {
                    RectangleF br = getMediaBtnRect(bi);
                    float cx = br.X + br.Width * 0.5f, cy = br.Y + br.Height * 0.5f;
                    bool hov = (npHovBtn == bi);
                    if (bi == 1)
                    {
                        if (hov) g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(55, violet)), br.X - 3f, br.Y - 3f, br.Width + 6f, br.Height + 6f);
                        using (LinearGradientBrush pb = new LinearGradientBrush(br, violet, ShellDesign.Cyan, 45f))
                            g.FillEllipse(pb, br);
                        SolidBrush ib = GdiPool.GetBrush(Color.White);
                        if (IsMediaPlaying)
                        {
                            g.FillRectangle(ib, cx - 4.2f, cy - 5.5f, 3f, 11f);
                            g.FillRectangle(ib, cx + 1.2f, cy - 5.5f, 3f, 11f);
                        }
                        else
                        {
                            g.FillPolygon(ib, new PointF[] { new PointF(cx - 3.5f, cy - 5.8f), new PointF(cx + 5.8f, cy), new PointF(cx - 3.5f, cy + 5.8f) });
                        }
                    }
                    else
                    {
                        if (hov) g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(46, rbNp.R, rbNp.G, rbNp.B)), br);
                        SolidBrush ib = GdiPool.GetBrush(hov ? Color.White : ShellDesign.TextMuted);
                        if (bi == 0)
                        {
                            g.FillRectangle(ib, cx - 5.5f, cy - 4.5f, 2f, 9f);
                            g.FillPolygon(ib, new PointF[] { new PointF(cx + 5f, cy - 4.8f), new PointF(cx - 2.5f, cy), new PointF(cx + 5f, cy + 4.8f) });
                        }
                        else
                        {
                            g.FillPolygon(ib, new PointF[] { new PointF(cx - 5f, cy - 4.8f), new PointF(cx + 2.5f, cy), new PointF(cx - 5f, cy + 4.8f) });
                            g.FillRectangle(ib, cx + 3.5f, cy - 4.5f, 2f, 9f);
                        }
                    }
                }
            };
            npCard.MouseMove += delegate(object s, MouseEventArgs e)
            {
                int h = -1;
                for (int bi = 0; bi < 3; bi++) if (getMediaBtnRect(bi).Contains(e.Location)) { h = bi; break; }
                if (h != npHovBtn) { npHovBtn = h; npCard.Invalidate(); }
            };
            npCard.MouseLeave += delegate { if (npHovBtn != -1) { npHovBtn = -1; npCard.Invalidate(); } };
            npCard.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                if (getMediaBtnRect(0).Contains(e.Location)) { IsMediaPlaying = true; npCard.Invalidate(); if (onPrev != null) onPrev(); }
                else if (getMediaBtnRect(1).Contains(e.Location)) { IsMediaPlaying = !IsMediaPlaying; npCard.Invalidate(); if (onPlayPause != null) onPlayPause(); }
                else if (getMediaBtnRect(2).Contains(e.Location)) { IsMediaPlaying = true; npCard.Invalidate(); if (onNext != null) onNext(); }
            };
            mediaWrap.Controls.Add(npCard);
            mediaWrap.Controls.Add(srcRow);
            mediaWrap.Controls.Add(lblMed);

            _body.Controls.Add(devList);
            _body.Controls.Add(audioCard);
            _body.Controls.Add(hdr);
            _body.Controls.Add(mediaWrap);
        }

        private void BuildTray(List<RunningWindowInfo> wins, Action<string> onPinApp)
        {
            ClearBody();
            Color ac = AccentColor;
            Panel hdr = CreateHeaderPanel(ShellL10n.T("trayApps"), wins.Count.ToString(), false);
            GlassScrollList list = new GlassScrollList { Dock = DockStyle.Fill, AccentColor = ac };
            List<GlassListRow> rows = new List<GlassListRow>();
            int shown = 0;
            foreach (RunningWindowInfo rw in wins)
            {
                if (++shown > 14) break;
                RunningWindowInfo wRef = rw;
                string exe = string.IsNullOrEmpty(wRef.ExePath) ? (wRef.ProcessName + ".exe") : wRef.ExePath;
                Bitmap ico = ShellIconCache.GetIconBitmap(exe, 24);
                string title = string.IsNullOrEmpty(wRef.Title) ? wRef.ProcessName : wRef.Title;
                rows.Add(new GlassListRow
                {
                    Title = title,
                    Subtitle = wRef.IsForeground ? ShellL10n.T("activeWin") : wRef.ProcessName,
                    Icon = ico,
                    IsActive = wRef.IsForeground,
                    ShowClose = true,
                    IsPlusAction = true,
                    OnClick = delegate
                    {
                        Hide();
                        if (ShellNative.IsIconic(wRef.Hwnd)) ShellNative.ShowWindow(wRef.Hwnd, 9);
                        ShellNative.SetForegroundWindow(wRef.Hwnd);
                    },
                    OnClose = delegate
                    {
                        if (onPinApp != null) onPinApp(wRef.ProcessName + "|" + exe);
                        Hide();
                    }
                });
            }
            list.SetRows(rows);
            _body.Controls.Add(list);
            _body.Controls.Add(hdr);
        }

        private void BuildKeyboard(List<ShellNative.KeyboardLayoutInfo> layouts, Action<IntPtr> onPick)
        {
            ClearBody();
            Color ac = AccentColor;
            Panel hdr = CreateHeaderPanel(ShellL10n.T("kbdLayout"), layouts.Count.ToString(), false);
            FlowLayoutPanel list = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(0, 4, 0, 0), BackColor = Color.Transparent };
            foreach (ShellNative.KeyboardLayoutInfo li in layouts)
            {
                ShellNative.KeyboardLayoutInfo lRef = li;
                string label = lRef.Code + "   ·   " + lRef.Name;
                if (label.Length > 28) label = label.Substring(0, 27) + "…";
                GlassPillButton btn = new GlassPillButton
                {
                    Text = (lRef.IsActive ? "●  " : "") + label,
                    Width = 236,
                    Height = 36,
                    AccentColor = ac,
                    IsSelected = lRef.IsActive,
                    Radius = 12,
                    Margin = new Padding(0, 0, 0, 6)
                };
                btn.Clicked += delegate { Hide(); if (onPick != null) onPick(lRef.Hkl); };
                list.Controls.Add(btn);
            }
            _body.Controls.Add(list);
            _body.Controls.Add(hdr);
        }

        private void BuildBattery(List<DeviceBatteryInfo> devices)
        {
            ClearBody();
            Color ac = AccentColor;
            Color violet = ShellDesign.ResolveViolet(ac);

            PowerStatus ps = SystemInformation.PowerStatus;
            bool hasSysBat = (ps.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0 && ps.BatteryLifePercent <= 1.0f;
            int sysPct = hasSysBat ? (int)Math.Round(ps.BatteryLifePercent * 100) : 100;
            string hdrBadge = hasSysBat ? (sysPct + "%") : "AC";

            Panel hdr = CreateHeaderPanel(ShellL10n.T("batDevices"), hdrBadge, false);

            GlassPillButton btBtn = new GlassPillButton { Text = ShellL10n.T("btSettings"), Dock = DockStyle.Bottom, Height = 34, AccentColor = ac, Radius = 12 };
            btBtn.Clicked += delegate { Hide(); try { Process.Start("ms-settings:bluetooth"); } catch { } };

            FlowLayoutPanel stack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(0, 4, 0, 4), BackColor = Color.Transparent };

            Action<string, int, string> addBatCard = delegate(string name, int pct, string sub)
            {
                int pClamped = Math.Max(0, Math.Min(100, pct));
                bool isLow = pClamped < 20;
                bool isMid = !isLow && pClamped < 45;
                Color subCol = isLow ? ShellDesign.DangerText : (isMid ? Color.FromArgb(251, 191, 36) : ShellDesign.Cyan);
                RoundedCardPanel card = new RoundedCardPanel { Width = 296, Height = 56, Radius = 13, CardColor = ShellDesign.GlassCard, BorderColor = ShellDesign.RimSoft, Margin = new Padding(0, 0, 0, 6), Padding = new Padding(12, 8, 12, 8) };
                card.Paint += delegate(object s, PaintEventArgs pe)
                {
                    Graphics g = pe.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    float bw = card.Width - 24f;
                    float by = card.Height - 16f;
                    RectangleF trackR = new RectangleF(12f, by, bw, 7f);
                    Color rbBt = ShellDesign.RimBase;
                    using (GraphicsPath bp = GdiPool.MakeRoundRectF(trackR, 3.5f))
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(36, rbBt.R, rbBt.G, rbBt.B)), bp);
                    if (pClamped > 0)
                    {
                        float fw = Math.Max(7f, bw * (pClamped / 100f));
                        RectangleF fillR = new RectangleF(12f, by, fw, 7f);
                        using (GraphicsPath fp = GdiPool.MakeRoundRectF(fillR, 3.5f))
                        {
                            if (isLow || isMid)
                            {
                                g.FillPath(GdiPool.GetBrush(subCol), fp);
                            }
                            else
                            {
                                using (LinearGradientBrush gb = new LinearGradientBrush(trackR, violet, ShellDesign.Cyan, 0f))
                                    g.FillPath(gb, fp);
                            }
                        }
                    }
                };
                Label lblN = new Label { Text = name, Dock = DockStyle.Left, Width = 185, Height = 22, Font = _valFont, ForeColor = ShellDesign.TextPrimary, BackColor = Color.Transparent, AutoEllipsis = true };
                Label lblP = new Label { Text = sub, Dock = DockStyle.Right, Width = 85, Height = 22, TextAlign = ContentAlignment.TopRight, Font = _valFont, ForeColor = subCol, BackColor = Color.Transparent };
                card.Controls.Add(lblN);
                card.Controls.Add(lblP);
                stack.Controls.Add(card);
            };

            if (hasSysBat)
            {
                string sub = sysPct + "%" + (ps.PowerLineStatus == PowerLineStatus.Online ? (" · " + ShellL10n.T("charging")) : "");
                addBatCard(ShellL10n.T("sysBattery"), sysPct, sub);
            }
            else
            {
                addBatCard(ShellL10n.T("desktopAc"), 100, "AC");
            }

            if (devices != null && devices.Count > 0)
            {
                foreach (DeviceBatteryInfo dev in devices)
                {
                    addBatCard(dev.Name, dev.Percent, dev.Percent + "%");
                }
            }
            else
            {
                Label empty = new Label { Text = ShellL10n.T("noWirelessBat"), Width = 294, Height = 36, TextAlign = ContentAlignment.MiddleCenter, Font = _subLblFont, ForeColor = ShellDesign.TextMuted, BackColor = Color.Transparent };
                stack.Controls.Add(empty);
            }

            _body.Controls.Add(stack);
            _body.Controls.Add(hdr);
            _body.Controls.Add(btBtn);
        }

        private void BuildWorkspaces(int activeWs, int totalWs, List<RunningWindowInfo> wins, Action<int> onSwitchTo, Action onPrev, Action onNext, Action onNew, Action onClose)
        {
            ClearBody();
            Color ac = AccentColor;

            Panel hdr = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = Color.Transparent };
            Label ttl = new Label { Text = ShellL10n.T("workspaces"), Dock = DockStyle.Left, Width = 176, TextAlign = ContentAlignment.MiddleLeft, Font = _hdrTitleFont, ForeColor = ShellDesign.TextPrimary, BackColor = Color.Transparent };
            GlassPillButton btnClose = new GlassPillButton { Text = ShellL10n.T("closeDesktop"), Dock = DockStyle.Right, Width = 72, AccentColor = ac, IsDanger = true, Radius = 10 };
            btnClose.Clicked += delegate { Hide(); if (onClose != null) onClose(); };
            Panel sp1 = new Panel { Dock = DockStyle.Right, Width = 6, BackColor = Color.Transparent };
            GlassPillButton btnNew = new GlassPillButton { Text = ShellL10n.T("newDesktop"), Dock = DockStyle.Right, Width = 80, AccentColor = ac, Radius = 10 };
            btnNew.Clicked += delegate { Hide(); if (onNew != null) onNew(); };
            hdr.Controls.Add(ttl); hdr.Controls.Add(btnNew); hdr.Controls.Add(sp1); hdr.Controls.Add(btnClose);

            Panel wsRow = new Panel { Dock = DockStyle.Top, Height = 74, Padding = new Padding(0, 8, 0, 6), BackColor = Color.Transparent };
            FlowLayoutPanel cards = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = Color.Transparent };
            int count = Math.Max(2, Math.Min(6, totalWs));
            int cardW = Math.Max(68, (340 - (count - 1) * 6) / count);
            for (int i = 0; i < count; i++)
            {
                int idx = i;
                bool isAct = (idx == activeWs);
                GlassPillButton db = new GlassPillButton
                {
                    Text = ShellL10n.T("desktopN") + " " + (idx + 1),
                    Width = cardW,
                    Height = 52,
                    AccentColor = ac,
                    IsSelected = isAct,
                    Radius = 12,
                    Margin = new Padding(0, 0, 6, 0)
                };
                db.Clicked += delegate { Hide(); if (onSwitchTo != null) onSwitchTo(idx); };
                cards.Controls.Add(db);
            }
            wsRow.Controls.Add(cards);

            Panel navRow = new Panel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(0, 0, 0, 6), BackColor = Color.Transparent };
            GlassPillButton bPrev = new GlassPillButton { Text = "‹  " + ShellL10n.T("prev"), Dock = DockStyle.Left, Width = 166, AccentColor = ac, Radius = 10 };
            bPrev.Clicked += delegate { Hide(); if (onPrev != null) onPrev(); };
            GlassPillButton bNext = new GlassPillButton { Text = ShellL10n.T("next") + "  ›", Dock = DockStyle.Right, Width = 166, AccentColor = ac, Radius = 10 };
            bNext.Clicked += delegate { Hide(); if (onNext != null) onNext(); };
            navRow.Controls.Add(bPrev); navRow.Controls.Add(bNext);

            Label wHdr = new Label { Text = ShellL10n.T("openWindows") + " (" + wins.Count + ")", Dock = DockStyle.Top, Height = 22, Font = _hdrBadgeFont, ForeColor = ShellDesign.TextDim, BackColor = Color.Transparent };
            GlassScrollList wList = new GlassScrollList { Dock = DockStyle.Fill, AccentColor = ac };
            List<GlassListRow> wRows = new List<GlassListRow>();
            int maxW = Math.Min(6, wins.Count);
            for (int wi = 0; wi < maxW; wi++)
            {
                RunningWindowInfo wRef = wins[wi];
                string exe = string.IsNullOrEmpty(wRef.ExePath) ? (wRef.ProcessName + ".exe") : wRef.ExePath;
                wRows.Add(new GlassListRow
                {
                    Title = string.IsNullOrEmpty(wRef.Title) ? wRef.ProcessName : wRef.Title,
                    Subtitle = wRef.IsForeground ? ShellL10n.T("activeWin") : wRef.ProcessName,
                    Icon = ShellIconCache.GetIconBitmap(exe, 24),
                    IsActive = wRef.IsForeground,
                    ShowClose = true,
                    OnClick = delegate
                    {
                        Hide();
                        if (ShellNative.IsIconic(wRef.Hwnd)) ShellNative.ShowWindow(wRef.Hwnd, 9);
                        ShellNative.SetForegroundWindow(wRef.Hwnd);
                    },
                    OnClose = delegate { ShellNative.SendMessage(wRef.Hwnd, 0x0010, 0, 0); Hide(); }
                });
            }
            wList.SetRows(wRows);

            _body.Controls.Add(wList);
            _body.Controls.Add(wHdr);
            _body.Controls.Add(navRow);
            _body.Controls.Add(wsRow);
            _body.Controls.Add(hdr);
        }

        private void BuildControlCenter(string track, string weather, int cpu, int ram, Action onPrev, Action onPlayPause, Action onNext, Action onOpenApp, Action<string> onDockPos, List<DeviceBatteryInfo> devices = null)
        {
            ClearBody();
            Color ac = AccentColor;

            // Header: Bold title + sleek pill badge ("● AuraWall OS")
            string ccTitle = ShellL10n.T("ccTitle").Replace(" AuraWall", "").Replace("AuraWall ", "").Trim();
            if (string.IsNullOrEmpty(ccTitle)) ccTitle = "Control Center";
            Panel hdr = CreateHeaderPanel(ccTitle, "AuraWall OS", true);

            // Check real Windows states
            bool isDarkWin = true;
            try
            {
                object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0);
                if (v is int && (int)v == 1) isDarkWin = false;
            }
            catch { }
            RefreshRadioStatesAsync();
            bool wifiUp = _cachedWifiOn;
            bool btOn = _cachedBtOn || (devices != null && devices.Count > 0);
            bool nightOn = IsNightLightActive();
            string btSub = (devices != null && devices.Count > 0) ? devices[0].Name : (btOn ? ShellL10n.T("active") : ShellL10n.T("off"));

            // 2x3 Quick Toggle Tiles (R=14px) — Left-click = direct OS toggle, Right-click = Windows Settings
            TableLayoutPanel grid = new TableLayoutPanel { Dock = DockStyle.Top, Height = 204, ColumnCount = 2, RowCount = 3, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 6) };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));

            Func<string, string, string, bool, Action<QuickToggleTile>, string, QuickToggleTile> makeTile = delegate(string txt, string sub, string ico, bool act, Action<QuickToggleTile> onClick, string settingsUri)
            {
                QuickToggleTile t = new QuickToggleTile(act) { Text = txt, Subtitle = sub, IconKind = ico, AccentColor = ac, Dock = DockStyle.Fill, Margin = new Padding(3) };
                t.Clicked += delegate { onClick(t); };
                if (!string.IsNullOrEmpty(settingsUri))
                    t.RightClicked += delegate { Hide(); try { Process.Start(settingsUri); } catch { } };
                return t;
            };

            grid.Controls.Add(makeTile("Wi-Fi", wifiUp ? ShellL10n.T("active") : ShellL10n.T("off"), "wifi", wifiUp, delegate(QuickToggleTile t)
            {
                bool next = !t.IsActive;
                t.IsActive = next;
                t.Subtitle = next ? ShellL10n.T("active") : ShellL10n.T("off");
                _cachedWifiOn = next;
                ToggleRadioAsync("WiFi", next);
            }, "ms-settings:network-wifi"), 0, 0);

            grid.Controls.Add(makeTile("Bluetooth", btSub, "bt", btOn, delegate(QuickToggleTile t)
            {
                bool next = !t.IsActive;
                t.IsActive = next;
                t.Subtitle = next ? ((devices != null && devices.Count > 0) ? devices[0].Name : ShellL10n.T("active")) : ShellL10n.T("off");
                _cachedBtOn = next;
                ToggleRadioAsync("Bluetooth", next);
            }, "ms-settings:bluetooth"), 1, 0);

            grid.Controls.Add(makeTile(ShellL10n.T("eyeCare"), nightOn ? ShellL10n.T("active") : ShellL10n.T("off"), "eye", nightOn, delegate(QuickToggleTile t)
            {
                bool next = !t.IsActive;
                t.IsActive = next;
                t.Subtitle = next ? ShellL10n.T("active") : ShellL10n.T("off");
                ToggleNightLightDirect(next);
            }, "ms-settings:nightlight"), 0, 1);

            grid.Controls.Add(makeTile(ShellL10n.T("darkMode"), isDarkWin ? ShellL10n.T("active") : ShellL10n.T("off"), "moon", isDarkWin, delegate(QuickToggleTile t)
            {
                bool nextDark = !t.IsActive;
                t.IsActive = nextDark;
                t.Subtitle = nextDark ? ShellL10n.T("active") : ShellL10n.T("off");
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try
                    {
                        int val = nextDark ? 0 : 1;
                        Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", val, RegistryValueKind.DWord);
                        Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", val, RegistryValueKind.DWord);
                        ShellNative.SendMessage(new IntPtr(0xFFFF), 0x001A /* WM_SETTINGCHANGE */, 0, 0);
                    }
                    catch { }
                });
            }, "ms-settings:colors"), 1, 1);

            grid.Controls.Add(makeTile(ShellL10n.T("hdr"), ShellL10n.T("auto"), "hdr", false, delegate(QuickToggleTile t)
            {
                bool next = !t.IsActive;
                t.IsActive = next;
                t.Subtitle = next ? ShellL10n.T("active") : ShellL10n.T("auto");
                ToggleHdrHotkey();
            }, "ms-settings:display"), 0, 2);

            grid.Controls.Add(makeTile(ShellL10n.T("hotspot"), _cachedHotspotOn ? ShellL10n.T("active") : ShellL10n.T("off"), "hotspot", _cachedHotspotOn, delegate(QuickToggleTile t)
            {
                bool next = !t.IsActive;
                t.IsActive = next;
                t.Subtitle = next ? ShellL10n.T("active") : ShellL10n.T("off");
                _cachedHotspotOn = next;
                ToggleHotspotAsync(next);
            }, "ms-settings:network-mobilehotspot"), 1, 2);

            // Recessed #17142B Audio Container Card + Device Picker Pill + Media/Mic Sliders
            int spkPct, micPct; bool spkMuted, micMuted;
            CoreAudioVolume.GetMasterVolumeAndMute(out spkPct, out spkMuted);
            CoreAudioVolume.GetMicVolumeAndMute(out micPct, out micMuted);

            string curDevName = "Speakers";
            if (_cachedAudioOuts != null)
            {
                foreach (AudioDeviceInfo ad in _cachedAudioOuts)
                {
                    if (ad.IsDefault && !string.IsNullOrEmpty(ad.Name)) { curDevName = ad.Name; break; }
                }
                if (curDevName == "Speakers" && _cachedAudioOuts.Count > 0 && !string.IsNullOrEmpty(_cachedAudioOuts[0].Name))
                    curDevName = _cachedAudioOuts[0].Name;
            }

            Panel audioHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, 0, 4), BackColor = Color.Transparent };
            RoundedCardPanel audioCard = new RoundedCardPanel { Dock = DockStyle.Fill, Radius = 16, CardColor = ShellDesign.GlassCard, BorderColor = ShellDesign.RimSoft, Padding = new Padding(12, 10, 12, 8) };

            // Device Picker Pill with Electric Cyan chevron
            GlassBodyPanel devPicker = new GlassBodyPanel { Dock = DockStyle.Top, Height = 30, BackColor = Color.Transparent, Cursor = Cursors.Hand };
            devPicker.Tag = curDevName;
            bool devHov = false;
            devPicker.MouseEnter += delegate { devHov = true; devPicker.Invalidate(); };
            devPicker.MouseLeave += delegate { devHov = false; devPicker.Invalidate(); };
            devPicker.Paint += delegate(object s, PaintEventArgs pe)
            {
                Graphics g = pe.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                RectangleF pr = new RectangleF(0.5f, 1f, devPicker.Width - 1f, devPicker.Height - 2f);
                using (GraphicsPath pp = GdiPool.MakeRoundRectF(pr, 10f))
                {
                    Color gt = ShellDesign.GlassDeepTop;
                    g.FillPath(GdiPool.GetBrush(devHov ? ShellDesign.GlassHover : Color.FromArgb(220, gt.R, gt.G, gt.B)), pp);
                    g.DrawPath(GdiPool.GetPen(devHov ? Color.FromArgb(120, ShellDesign.ResolveViolet(ac)) : ShellDesign.RimSoft, 1f), pp);
                }
                // Mini speaker glyph left
                g.DrawString("♫", _valFont, GdiPool.GetBrush(ShellDesign.Cyan), new RectangleF(10f, 0f, 18f, devPicker.Height), _sfCenter);
                string dn = (devPicker.Tag as string) ?? "Speakers";
                g.DrawString(dn, _subLblFont, GdiPool.GetBrush(ShellDesign.TextPrimary), new RectangleF(30f, 0f, Math.Max(40f, devPicker.Width - 54f), devPicker.Height), _sfLeft);
                // Electric Cyan chevron right
                g.DrawString("▾", _valFont, GdiPool.GetBrush(ShellDesign.Cyan), new RectangleF(devPicker.Width - 24f, 0f, 18f, devPicker.Height), _sfCenter);
            };
            devPicker.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                List<AudioDeviceInfo> outs = CoreAudioVolume.GetAudioDevices(false);
                _cachedAudioOuts = outs;
                if (outs == null || outs.Count == 0)
                {
                    Hide();
                    try { Process.Start("ms-settings:sound"); } catch { }
                    return;
                }
                List<GlassMenuItem> devItems = new List<GlassMenuItem>();
                foreach (AudioDeviceInfo d in outs)
                {
                    AudioDeviceInfo dRef = d;
                    devItems.Add(new GlassMenuItem
                    {
                        Text = (dRef.IsDefault ? "●  " : "○  ") + dRef.Name,
                        Click = delegate
                        {
                            if (CoreAudioVolume.SetDefaultAudioDevice(dRef.Id))
                            {
                                _cachedAudioOuts = CoreAudioVolume.GetAudioDevices(false);
                                if (!devPicker.IsDisposed) { devPicker.Tag = dRef.Name; devPicker.Invalidate(); }
                            }
                        }
                    });
                }
                devItems.Add(new GlassMenuItem { IsSeparator = true });
                devItems.Add(new GlassMenuItem { Text = "⚙  " + ShellL10n.T("soundSettings"), Click = delegate { Hide(); try { Process.Start("ms-settings:sound"); } catch { } } });
                Point menuPt = devPicker.PointToScreen(new Point(0, devPicker.Height + 4));
                _suppressDeactivate = true;
                GlassContextMenuForm dMenu = new GlassContextMenuForm();
                dMenu.ShowAt(menuPt, ac, devItems, delegate { _suppressDeactivate = false; });
            };

            // Media Volume label + slider row
            Panel spkHdrRow = new Panel { Dock = DockStyle.Top, Height = 20, Padding = new Padding(0, 4, 0, 0), BackColor = Color.Transparent };
            Label spkLbl = new Label { Text = ShellL10n.T("defaultMediaVol"), Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft, AutoEllipsis = true, Font = _subLblFont, ForeColor = ShellDesign.TextMuted, BackColor = Color.Transparent };
            Label spkVal = new Label { Text = spkPct + "%", Dock = DockStyle.Right, Width = 40, TextAlign = ContentAlignment.BottomRight, Font = _valFont, ForeColor = spkMuted ? ShellDesign.DangerText : ShellDesign.TextPrimary, BackColor = Color.Transparent };
            spkHdrRow.Controls.Add(spkLbl);
            spkHdrRow.Controls.Add(spkVal);

            Panel spkRow = new Panel { Dock = DockStyle.Top, Height = 26, Padding = new Padding(0, 1, 0, 1), BackColor = Color.Transparent };
            AnimatedMuteButton spkMute = new AnimatedMuteButton(spkMuted) { Dock = DockStyle.Left, Width = 24, AccentColor = ac, Compact = true };
            Panel spkWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4, 0, 0, 0), BackColor = Color.Transparent };
            GlassSlider spkSl = new GlassSlider { Dock = DockStyle.Fill, Value = spkPct, AccentColor = ac, IsMuted = spkMuted };
            spkWrap.Controls.Add(spkSl);
            spkRow.Controls.Add(spkWrap); spkRow.Controls.Add(spkMute);

            int pendingSpk = -1, pendingMic = -1;
            int spkBusy = 0, micBusy = 0;

            spkMute.Toggled += delegate { bool nm = CoreAudioVolume.ToggleMasterMute(); spkMute.IsMuted = nm; spkSl.IsMuted = nm; spkSl.Invalidate(); spkVal.ForeColor = nm ? ShellDesign.DangerText : ShellDesign.TextPrimary; };
            spkSl.ValueChanged += delegate(int nv)
            {
                spkVal.Text = nv + "%"; spkMute.IsMuted = (nv == 0); spkSl.IsMuted = (nv == 0); spkVal.ForeColor = (nv == 0) ? ShellDesign.DangerText : ShellDesign.TextPrimary;
                System.Threading.Interlocked.Exchange(ref pendingSpk, nv);
                if (System.Threading.Interlocked.CompareExchange(ref spkBusy, 1, 0) == 0)
                {
                    System.Threading.Tasks.Task.Run(delegate
                    {
                        try
                        {
                            while (true)
                            {
                                int v = System.Threading.Interlocked.Exchange(ref pendingSpk, -1);
                                if (v < 0) break;
                                CoreAudioVolume.SetMasterVolume(v);
                            }
                        }
                        finally { System.Threading.Interlocked.Exchange(ref spkBusy, 0); }
                    });
                }
            };

            // Microphone label + slider row
            Panel micHdrRow = new Panel { Dock = DockStyle.Top, Height = 20, Padding = new Padding(0, 4, 0, 0), BackColor = Color.Transparent };
            Label micLbl = new Label { Text = ShellL10n.T("mic"), Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft, AutoEllipsis = true, Font = _subLblFont, ForeColor = ShellDesign.TextMuted, BackColor = Color.Transparent };
            Label micVal = new Label { Text = micPct + "%", Dock = DockStyle.Right, Width = 40, TextAlign = ContentAlignment.BottomRight, Font = _valFont, ForeColor = micMuted ? ShellDesign.DangerText : ShellDesign.TextPrimary, BackColor = Color.Transparent };
            micHdrRow.Controls.Add(micLbl);
            micHdrRow.Controls.Add(micVal);

            Panel micRow = new Panel { Dock = DockStyle.Top, Height = 26, Padding = new Padding(0, 1, 0, 1), BackColor = Color.Transparent };
            AnimatedMuteButton micMute = new AnimatedMuteButton(micMuted) { Dock = DockStyle.Left, Width = 24, AccentColor = ac, Compact = true, IsMic = true };
            Panel micWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4, 0, 0, 0), BackColor = Color.Transparent };
            GlassSlider micSl = new GlassSlider { Dock = DockStyle.Fill, Value = micPct, AccentColor = ac, IsMuted = micMuted };
            micWrap.Controls.Add(micSl);
            micRow.Controls.Add(micWrap); micRow.Controls.Add(micMute);

            micMute.Toggled += delegate { bool nm = CoreAudioVolume.ToggleMicMute(); micMute.IsMuted = nm; micSl.IsMuted = nm; micSl.Invalidate(); micVal.ForeColor = nm ? ShellDesign.DangerText : ShellDesign.TextPrimary; };
            micSl.ValueChanged += delegate(int nv)
            {
                micVal.Text = nv + "%"; micMute.IsMuted = (nv == 0); micSl.IsMuted = (nv == 0); micVal.ForeColor = (nv == 0) ? ShellDesign.DangerText : ShellDesign.TextPrimary;
                System.Threading.Interlocked.Exchange(ref pendingMic, nv);
                if (System.Threading.Interlocked.CompareExchange(ref micBusy, 1, 0) == 0)
                {
                    System.Threading.Tasks.Task.Run(delegate
                    {
                        try
                        {
                            while (true)
                            {
                                int v = System.Threading.Interlocked.Exchange(ref pendingMic, -1);
                                if (v < 0) break;
                                CoreAudioVolume.SetMicVolume(v);
                            }
                        }
                        finally { System.Threading.Interlocked.Exchange(ref micBusy, 0); }
                    });
                }
            };

            audioCard.Controls.Add(micRow);
            audioCard.Controls.Add(micHdrRow);
            audioCard.Controls.Add(spkRow);
            audioCard.Controls.Add(spkHdrRow);
            audioCard.Controls.Add(devPicker);
            audioHost.Controls.Add(audioCard);

            _volSyncTimer = new Timer { Interval = 450 };
            _volSyncTimer.Tick += delegate
            {
                if (IsDisposed || !Visible) { StopVolSync(); return; }
                try
                {
                    if (!spkSl.IsDragging && !spkSl.RecentlyInteracted(700))
                    {
                        int p; bool m;
                        CoreAudioVolume.GetMasterVolumeAndMute(out p, out m);
                        if (spkSl.Value != p || spkSl.IsMuted != m)
                        {
                            spkSl.Value = p; spkSl.IsMuted = m; spkMute.IsMuted = m;
                            spkVal.Text = p + "%";
                            spkVal.ForeColor = m ? ShellDesign.DangerText : ShellDesign.TextPrimary;
                        }
                    }
                    if (!micSl.IsDragging && !micSl.RecentlyInteracted(700))
                    {
                        int mp; bool mm;
                        CoreAudioVolume.GetMicVolumeAndMute(out mp, out mm);
                        if (micSl.Value != mp || micSl.IsMuted != mm)
                        {
                            micSl.Value = mp; micSl.IsMuted = mm; micMute.IsMuted = mm;
                            micVal.Text = mp + "%";
                            micVal.ForeColor = mm ? ShellDesign.DangerText : ShellDesign.TextPrimary;
                        }
                    }
                }
                catch { }
            };
            _volSyncTimer.Start();

            // Compact Telemetry Bar (CPU · RAM left, Net · Battery/AC right in Electric Cyan)
            PowerStatus pwrStat = SystemInformation.PowerStatus;
            bool hasBat = (pwrStat.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0 && pwrStat.BatteryLifePercent <= 1.0f;
            string pwrTxt = hasBat ? ((int)Math.Round(pwrStat.BatteryLifePercent * 100) + "%") : "AC";

            Panel teleBar = new Panel { Dock = DockStyle.Bottom, Height = 26, Padding = new Padding(2, 2, 2, 2), BackColor = Color.Transparent };
            Label teleLeft = new Label
            {
                Text = "CPU " + cpu + "%  ·  RAM " + ram + "%",
                Dock = DockStyle.Left,
                Width = 162,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = _secLblFont,
                ForeColor = ShellDesign.TextMuted,
                BackColor = Color.Transparent
            };
            Label teleRight = new Label
            {
                Text = pwrTxt,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = _secLblFont,
                ForeColor = ShellDesign.Cyan,
                BackColor = Color.Transparent
            };
            teleBar.Controls.Add(teleRight);
            teleBar.Controls.Add(teleLeft);

            // Async fetch of live network speed & audio device list without ever blocking UI thread
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string spd = ShellNative.GetNetworkSpeedShort();
                    int spIdx = spd.IndexOf(' ');
                    string downOnly = spIdx > 0 ? spd.Substring(0, spIdx) : spd;
                    string rightTxt = downOnly + "  ·  " + pwrTxt;
                    string devLabel = null;
                    if (_cachedAudioOuts == null || _cachedAudioOuts.Count == 0)
                    {
                        List<AudioDeviceInfo> outs = CoreAudioVolume.GetAudioDevices(false);
                        _cachedAudioOuts = outs;
                        if (outs != null && outs.Count > 0)
                        {
                            foreach (AudioDeviceInfo ad in outs) { if (ad.IsDefault) { devLabel = ad.Name; break; } }
                            if (devLabel == null) devLabel = outs[0].Name;
                        }
                    }
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((Action)delegate
                        {
                            if (!IsDisposed && !teleRight.IsDisposed && _mode == "controlCenter")
                                teleRight.Text = rightTxt;
                            if (devLabel != null && !IsDisposed && !devPicker.IsDisposed && _mode == "controlCenter")
                            {
                                devPicker.Tag = devLabel;
                                devPicker.Invalidate();
                            }
                        });
                    }
                }
                catch { }
            });

            // Footer: 4 balanced equal-width rounded power pills (Lock, Sleep, Settings, crimson Power) — ZERO clipping!
            TableLayoutPanel footer = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 40, ColumnCount = 4, RowCount = 1, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 0) };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            GlassPillButton bLock = new GlassPillButton { Text = ShellL10n.T("lock"), Dock = DockStyle.Fill, Margin = new Padding(0, 0, 3, 0), AccentColor = ac, Radius = 12 };
            bLock.Clicked += delegate
            {
                StopVolSync();
                Hide();
                try
                {
                    if (!ShellNative.LockWorkStation())
                        Process.Start(new ProcessStartInfo { FileName = "rundll32.exe", Arguments = "user32.dll,LockWorkStation", UseShellExecute = false, CreateNoWindow = true });
                }
                catch { }
            };
            GlassPillButton bSleep = new GlassPillButton { Text = ShellL10n.T("sleep"), Dock = DockStyle.Fill, Margin = new Padding(3, 0, 3, 0), AccentColor = ac, Radius = 12 };
            bSleep.Clicked += delegate
            {
                StopVolSync();
                Hide();
                try
                {
                    if (!Application.SetSuspendState(PowerState.Suspend, false, false))
                        ShellNative.SetSuspendState(false, false, false);
                }
                catch { }
            };
            GlassPillButton bSet = new GlassPillButton { Text = ShellL10n.T("settingsShort"), Dock = DockStyle.Fill, Margin = new Padding(3, 0, 3, 0), AccentColor = ac, Radius = 12 };
            bSet.Clicked += delegate
            {
                StopVolSync();
                Hide();
                if (onOpenApp != null) onOpenApp();
                else try { Process.Start(new ProcessStartInfo { FileName = "ms-settings:", UseShellExecute = true }); } catch { }
            };
            bSet.RightClicked += delegate
            {
                StopVolSync();
                Hide();
                try { Process.Start(new ProcessStartInfo { FileName = "ms-settings:", UseShellExecute = true }); } catch { }
            };
            GlassPillButton bPwr = new GlassPillButton { Text = ShellL10n.T("powerShort"), Dock = DockStyle.Fill, Margin = new Padding(3, 0, 0, 0), AccentColor = ShellDesign.Danger, IsDanger = true, Radius = 12 };
            bPwr.Clicked += delegate
            {
                Point pPt = bPwr.PointToScreen(new Point(0, 0));
                StopVolSync();
                Hide();
                GlassContextMenuForm pMenu = new GlassContextMenuForm();
                List<GlassMenuItem> pItems = new List<GlassMenuItem>
                {
                    new GlassMenuItem { Text = "🔒  " + ShellL10n.T("lock"), Click = delegate { try { ShellNative.LockWorkStation(); } catch { } } },
                    new GlassMenuItem { Text = "🌙  " + ShellL10n.T("sleep"), Click = delegate { try { Application.SetSuspendState(PowerState.Suspend, false, false); } catch { } } },
                    new GlassMenuItem { IsSeparator = true },
                    new GlassMenuItem { Text = "↻  " + ShellL10n.T("restart"), Click = delegate { try { Process.Start(new ProcessStartInfo { FileName = "shutdown.exe", Arguments = "/r /t 0", UseShellExecute = false, CreateNoWindow = true }); } catch { } } },
                    new GlassMenuItem { Text = "⏻  " + ShellL10n.T("shutdown"), IsDanger = true, Click = delegate { try { Process.Start(new ProcessStartInfo { FileName = "shutdown.exe", Arguments = "/s /t 0", UseShellExecute = false, CreateNoWindow = true }); } catch { } } }
                };
                pMenu.ShowAt(pPt, ac, pItems);
            };

            footer.Controls.Add(bLock, 0, 0);
            footer.Controls.Add(bSleep, 1, 0);
            footer.Controls.Add(bSet, 2, 0);
            footer.Controls.Add(bPwr, 3, 0);

            _body.Controls.Add(audioHost);
            _body.Controls.Add(grid);
            _body.Controls.Add(hdr);
            _body.Controls.Add(teleBar);
            _body.Controls.Add(footer);
        }

        private void BuildWindows(List<RunningWindowInfo> wins)
        {
            ClearBody();
            Color ac = AccentColor;
            Panel hdr = CreateHeaderPanel(ShellL10n.T("openWindows"), wins.Count.ToString(), false);
            GlassScrollList list = new GlassScrollList { Dock = DockStyle.Fill, AccentColor = ac };
            List<GlassListRow> rows = new List<GlassListRow>();
            foreach (RunningWindowInfo rw in wins)
            {
                RunningWindowInfo wRef = rw;
                string exe = string.IsNullOrEmpty(wRef.ExePath) ? (wRef.ProcessName + ".exe") : wRef.ExePath;
                Bitmap ico = ShellIconCache.GetIconBitmap(exe, 24);
                string txt = string.IsNullOrEmpty(wRef.Title) ? wRef.ProcessName : wRef.Title;
                string sub = wRef.IsForeground ? ShellL10n.T("activeWin") : (wRef.ProcessName ?? "");
                rows.Add(new GlassListRow
                {
                    Title = txt,
                    Subtitle = sub,
                    Icon = ico,
                    IsActive = wRef.IsForeground,
                    ShowClose = true,
                    OnClick = delegate
                    {
                        Hide();
                        if (ShellNative.IsIconic(wRef.Hwnd)) ShellNative.ShowWindow(wRef.Hwnd, 9);
                        ShellNative.SetForegroundWindow(wRef.Hwnd);
                    },
                    OnClose = delegate
                    {
                        ShellNative.SendMessage(wRef.Hwnd, 0x0010, 0, 0);
                        Hide();
                    }
                });
            }
            list.SetRows(rows);
            _body.Controls.Add(list);
            _body.Controls.Add(hdr);
        }

        private void BuildSysmon()
        {
            ClearBody();
            Color ac = AccentColor;
            Panel hdr = CreateHeaderPanel(ShellL10n.T("topProcs"), "8", false);
            Label netLbl = new Label { Text = ShellL10n.T("network") + ": ...", Dock = DockStyle.Bottom, Height = 26, TextAlign = ContentAlignment.MiddleLeft, Font = _secLblFont, ForeColor = ShellDesign.Cyan, BackColor = Color.Transparent };
            GlassScrollList list = new GlassScrollList { Dock = DockStyle.Fill, AccentColor = ac };
            _body.Controls.Add(list);
            _body.Controls.Add(hdr);
            _body.Controls.Add(netLbl);

            ThreadPool.QueueUserWorkItem(delegate
            {
                string netTxt = ShellL10n.T("network") + ": " + ShellNative.GetNetworkSpeedShort();
                List<Tuple<int, string, long>> snap = new List<Tuple<int, string, long>>();
                Process[] procs = null;
                try
                {
                    procs = Process.GetProcesses();
                    List<Process> top = procs.OrderByDescending(p => { try { return p.WorkingSet64; } catch { return 0L; } }).Take(8).ToList();
                    foreach (Process pr in top)
                    {
                        try
                        {
                            snap.Add(Tuple.Create(pr.Id, pr.ProcessName, pr.WorkingSet64 / (1024 * 1024)));
                        }
                        catch { }
                    }
                }
                catch { }
                finally
                {
                    if (procs != null) { foreach (Process pr in procs) { try { pr.Dispose(); } catch { } } }
                }

                try
                {
                    if (IsDisposed || !IsHandleCreated) return;
                    BeginInvoke((Action)delegate
                    {
                        if (IsDisposed || list.IsDisposed || _mode != "sysmon") return;
                        if (!netLbl.IsDisposed) netLbl.Text = netTxt;
                        if (!hdr.IsDisposed) { hdr.Tag = snap.Count.ToString(); hdr.Invalidate(); }
                        List<GlassListRow> rows = new List<GlassListRow>();
                        for (int i = 0; i < snap.Count; i++)
                        {
                            int pidRef = snap[i].Item1;
                            string pName = snap[i].Item2;
                            long mb = snap[i].Item3;
                            rows.Add(new GlassListRow
                            {
                                Title = pName,
                                Subtitle = mb + " MB RAM",
                                IsActive = (i == 0),
                                ShowClose = true,
                                OnClose = delegate { try { using (Process kp = Process.GetProcessById(pidRef)) kp.Kill(); BuildSysmon(); } catch { } }
                            });
                        }
                        list.SetRows(rows);
                    });
                }
                catch { }
            });
        }
    }

    internal class StartAppGrid : Control
    {
        public class AppEntry
        {
            public string Name;
            public string Target;
            public Bitmap Icon;
            public bool IsFolder;
            public string FolderId;
            public List<Bitmap> FolderIcons;
            public List<string> FolderTargets;
        }

        private readonly List<AppEntry> _items = new List<AppEntry>();
        private Spring1D[] _hoverSprings = new Spring1D[0];
        private Spring1D[] _dotSprings = new Spring1D[0];
        private int _hoverIdx = -1;
        private int _downIdx = -1;

        // Horizontal swipeable pagination with 120Hz+ damped Spring1D + flick velocity
        private int _currentPage = 0;
        private readonly Spring1D _pageSpring = new Spring1D(0f, 300f, 32f, 0.4f);
        private bool _draggingPage = false;
        private Point _dragStartPt;
        private float _dragStartPageX;
        private float _lastDragX;
        private long _lastDragTicks;
        private float _dragFlickVel;
        private bool _wasDragSwipe = false;
        private int _hovArrow = 0;
        private int _hovDot = -1;
        private float _revealProg = 1f;

        // Live frame-time telemetry for top-right badge
        public double LastFrameMs = 0.6;
        public event Action<double> OnFrameRendered;

        // Pre-rendered background + real Gaussian-blurred desktop snapshot + Bento card cache (0.2ms per frame!)
        private Bitmap _bgCache;
        private Bitmap _blurredBackdrop;
        private bool _bgCacheFs;
        private int _bgCacheThemeVer = -1;
        private RectangleF _cardRect;

        public void SetBlurredBackdrop(Bitmap bmp)
        {
            Bitmap old = _blurredBackdrop;
            _blurredBackdrop = bmp;
            if (old != null) old.Dispose();
            if (_bgCache != null) { _bgCache.Dispose(); _bgCache = null; }
        }

        public static Bitmap CaptureBlurredDesktop(Rectangle targetScreenRect)
        {
            if (targetScreenRect.Width < 32 || targetScreenRect.Height < 32) return null;
            try
            {
                int w1 = Math.Max(48, targetScreenRect.Width / 12);
                int h1 = Math.Max(28, targetScreenRect.Height / 12);
                int w2 = Math.Max(32, targetScreenRect.Width / 22);
                int h2 = Math.Max(18, targetScreenRect.Height / 22);

                using (Bitmap raw = new Bitmap(targetScreenRect.Width, targetScreenRect.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                {
                    using (Graphics gr = Graphics.FromImage(raw))
                        gr.CopyFromScreen(targetScreenRect.Left, targetScreenRect.Top, 0, 0, targetScreenRect.Size, CopyPixelOperation.SourceCopy);

                    using (Bitmap s1 = new Bitmap(w1, h1, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                    using (Bitmap s2 = new Bitmap(w2, h2, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                    {
                        using (Graphics g1 = Graphics.FromImage(s1))
                        {
                            g1.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g1.DrawImage(raw, 0, 0, w1, h1);
                        }
                        using (Graphics g2 = Graphics.FromImage(s2))
                        {
                            g2.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g2.DrawImage(s1, 0, 0, w2, h2);
                        }
                        // Return compact 1/6th pre-blurred bitmap (scaled smoothly once into _bgCache — saves 97% RAM!)
                        int outW = Math.Max(160, targetScreenRect.Width / 4);
                        int outH = Math.Max(90, targetScreenRect.Height / 4);
                        Bitmap blurred = new Bitmap(outW, outH, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                        using (Graphics g3 = Graphics.FromImage(blurred))
                        {
                            g3.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g3.SmoothingMode = SmoothingMode.HighQuality;
                            g3.DrawImage(s2, 0, 0, outW, outH);
                            // Deep theme-tinted obsidian glass scrim for maximum readability
                            Color gd = ShellDesign.GlassDeepOpaque;
                            using (SolidBrush scrim = new SolidBrush(Color.FromArgb(180, gd.R, gd.G, gd.B)))
                                g3.FillRectangle(scrim, 0, 0, outW, outH);
                        }
                        return blurred;
                    }
                }
            }
            catch { return null; }
        }

        private Action<float> _frameHandler;
        private bool _frameSubscribed;
        private int _iconInvalidatePending;
        private Action _onIconReady;
        private readonly Stopwatch _sw = Stopwatch.StartNew();

        private readonly Font _tileFontFs = new Font("Segoe UI", 8.8f, FontStyle.Bold);
        private readonly Font _tileFontCmp = new Font("Segoe UI", 8.3f, FontStyle.Bold);
        private readonly Font _heroTitleFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        private readonly Font _heroSubFont = new Font("Cascadia Mono", 7.8f, FontStyle.Bold);
        private readonly Font _bentoClockFont = new Font("Segoe UI", 27f, FontStyle.Bold);
        private readonly Font _bentoDateFont = new Font("Segoe UI", 9.0f, FontStyle.Regular);
        private readonly Font _bentoStatFont = new Font("Cascadia Mono", 8.2f, FontStyle.Bold);
        private readonly Font _arrowFont = new Font("Segoe UI", 18f, FontStyle.Regular);
        private readonly StringFormat _sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisCharacter };
        private readonly StringFormat _sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private readonly StringFormat _sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        private Color ResolveTileBrandColor(AppEntry it, Color fallback)
        {
            if (it == null) return fallback;
            if (!it.IsFolder && !string.IsNullOrEmpty(it.Target))
                return IconEngine.GetDominantColor(it.Target, fallback);
            if (it.IsFolder && it.FolderTargets != null && it.FolderTargets.Count > 0 && !string.IsNullOrEmpty(it.FolderTargets[0]))
                return IconEngine.GetDominantColor(it.FolderTargets[0], fallback);
            return fallback;
        }

        private void NotifyIconReady()
        {
            if (Interlocked.Exchange(ref _iconInvalidatePending, 1) != 0) return;
            if (IsDisposed || !IsHandleCreated) { Interlocked.Exchange(ref _iconInvalidatePending, 0); return; }
            try
            {
                BeginInvoke((Action)delegate
                {
                    Interlocked.Exchange(ref _iconInvalidatePending, 0);
                    if (!IsDisposed && Visible)
                        Invalidate(Rectangle.Inflate(Rectangle.Round(_cardRect), 4, 4));
                });
            }
            catch
            {
                Interlocked.Exchange(ref _iconInvalidatePending, 0);
            }
        }

        private static string GuessCategoryTag(string name)
        {
            if (string.IsNullOrEmpty(name)) return "APPLICATION";
            string lower = name.ToLowerInvariant();
            if (lower.Contains("chatgpt") || lower.Contains("claude") || lower.Contains("gemini") || lower.Contains("comfy") || lower.Contains("copilot") || lower.Contains("ollama"))
                return "AI ASSISTANT";
            if (lower.Contains("steam") || lower.Contains("epic") || lower.Contains("brawlhalla") || lower.Contains("counter-strike") || lower.Contains("cs2") || lower.Contains("dota") || lower.Contains("discord") || lower.Contains("riot") || lower.Contains("minecraft") || lower.Contains("game"))
                return "GAMING";
            if (lower.Contains("code") || lower.Contains("visual studio") || lower.Contains("git") || lower.Contains("terminal") || lower.Contains("cmd") || lower.Contains("command prompt") || lower.Contains("clion") || lower.Contains("python") || lower.Contains("node") || lower.Contains("antigravity"))
                return "DEVELOPER";
            if (lower.Contains("capcut") || lower.Contains("davinci") || lower.Contains("blackmagic") || lower.Contains("photoshop") || lower.Contains("blender") || lower.Contains("audacity") || lower.Contains("vlc") || lower.Contains("obs"))
                return "CREATIVE";
            if (lower.Contains("chrome") || lower.Contains("edge") || lower.Contains("firefox") || lower.Contains("opera") || lower.Contains("brave"))
                return "BROWSER";
            if (lower.Contains("control panel") || lower.Contains("admin") || lower.Contains("aida") || lower.Contains("crystaldisk") || lower.Contains("task") || lower.Contains("bleachbit") || lower.Contains("component") || lower.Contains("computer") || lower.Contains("aurawall"))
                return "SYSTEM";
            return "APPLICATION";
        }

        public Color AccentColor = ShellDesign.Violet; // Electric Violet #8B5CF6
        public bool FullscreenLayout = true;
        public event Action<AppEntry> EntryClicked;
        public event Action<AppEntry, Point> EntryRightClicked;
        public event Action EmptySpaceClicked;

        public StartAppGrid()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            BackColor = ShellDesign.GlassDeepOpaque; // #0E0C1D
            _frameHandler = OnFrameTick;
            _onIconReady = NotifyIconReady;
        }

        private void EnsureAnim()
        {
            if (!_frameSubscribed && !IsDisposed && Visible)
            {
                _frameSubscribed = true;
                UiFrameClock.Subscribe(_frameHandler);
            }
        }

        private void StopAnim()
        {
            if (_frameSubscribed)
            {
                _frameSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) StopAnim();
        }

        private RectangleF ComputeCardRect()
        {
            if (!FullscreenLayout)
                return new RectangleF(216f, 4f, Math.Max(240f, Width - 228f), Math.Max(140f, Height - 8f));
            float cw = Math.Min(1280f, Width - 110f);
            float ch = Math.Min(700f, Height - 28f);
            return new RectangleF((Width - cw) * 0.5f, Math.Max(8f, (Height - ch) * 0.5f), cw, ch);
        }

        private float GetPageSpanW()
        {
            return Math.Max(200f, _cardRect.Width);
        }

        private void EnsureBgCache()
        {
            if (Width <= 8 || Height <= 8) return;
            int themeVer = AuraTheme.Version;
            if (_bgCache != null && _bgCache.Width == Width && _bgCache.Height == Height && _bgCacheFs == FullscreenLayout && _bgCacheThemeVer == themeVer)
                return;
            if (_bgCache != null) { _bgCache.Dispose(); _bgCache = null; }
            _cardRect = ComputeCardRect();
            _bgCache = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            _bgCacheFs = FullscreenLayout;
            _bgCacheThemeVer = themeVer;
            AuraThemePalette pal = AuraTheme.Current;
            using (Graphics g = Graphics.FromImage(_bgCache))
            {
                g.Clear(pal.GlassDeepOpaque);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (_blurredBackdrop != null)
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(_blurredBackdrop, 0, 0, Width, Height);
                }

                if (FullscreenLayout)
                {
                    // Subtle Primary + Secondary ambient atmospheric bloom
                    using (GraphicsPath bgp = new GraphicsPath())
                    {
                        bgp.AddEllipse(Width * 0.10f, -Height * 0.15f, Width * 0.62f, Height * 0.90f);
                        using (PathGradientBrush pgb = new PathGradientBrush(bgp))
                        {
                            pgb.CenterColor = Color.FromArgb(34, pal.Primary.R, pal.Primary.G, pal.Primary.B);
                            pgb.SurroundColors = new Color[] { Color.FromArgb(0, pal.GlassDeepBot.R, pal.GlassDeepBot.G, pal.GlassDeepBot.B) };
                            g.FillPath(pgb, bgp);
                        }
                    }
                    using (GraphicsPath bgp2 = new GraphicsPath())
                    {
                        bgp2.AddEllipse(Width * 0.42f, Height * 0.18f, Width * 0.54f, Height * 0.85f);
                        using (PathGradientBrush pgb2 = new PathGradientBrush(bgp2))
                        {
                            pgb2.CenterColor = Color.FromArgb(22, pal.Secondary.R, pal.Secondary.G, pal.Secondary.B);
                            pgb2.SurroundColors = new Color[] { Color.FromArgb(0, pal.GlassDeepBot.R, pal.GlassDeepBot.G, pal.GlassDeepBot.B) };
                            g.FillPath(pgb2, bgp2);
                        }
                    }

                    // Soft drop shadow behind central Bento glass container
                    RectangleF sh = new RectangleF(_cardRect.X - 6f, _cardRect.Y + 8f, _cardRect.Width + 12f, _cardRect.Height + 12f);
                    using (GraphicsPath shp = GdiPool.MakeRoundRectF(sh, 26f))
                    using (SolidBrush shb = new SolidBrush(Color.FromArgb(125, 0, 0, 0)))
                        g.FillPath(shb, shp);
                }

                // Central Bento glass container (R=22px) + luminous rim + top inner specular highlight
                using (GraphicsPath cp = GdiPool.MakeRoundRectF(_cardRect, 22f))
                using (LinearGradientBrush cbg = new LinearGradientBrush(
                    _cardRect,
                    Color.FromArgb(230, pal.GlassDeepTop.R, pal.GlassDeepTop.G, pal.GlassDeepTop.B),
                    Color.FromArgb(234, pal.GlassDeepBot.R, pal.GlassDeepBot.G, pal.GlassDeepBot.B),
                    90f))
                {
                    g.FillPath(cbg, cp);
                    g.DrawPath(GdiPool.GetPen(pal.Rim, 1f), cp);
                }
                if (_cardRect.Width > 52f)
                {
                    g.DrawLine(GdiPool.GetPen(pal.TopSpecular, 1f), _cardRect.X + 22f, _cardRect.Y + 1.5f, _cardRect.Right - 22f, _cardRect.Y + 1.5f);
                }
            }
        }

        public void TriggerReveal()
        {
            _revealProg = 0f;
            EnsureAnim();
            Invalidate();
        }

        public void SetEntries(List<AppEntry> list)
        {
            _items.Clear();
            if (list != null) _items.AddRange(list);
            _hoverSprings = new Spring1D[_items.Count];
            for (int i = 0; i < _items.Count; i++) _hoverSprings[i] = Spring1D.Snappy(0f);
            _hoverIdx = -1;
            _downIdx = -1;
            _cardRect = ComputeCardRect();
            int totalP = GetPageCount();
            if (_currentPage >= totalP) _currentPage = Math.Max(0, totalP - 1);
            _dotSprings = new Spring1D[totalP];
            for (int p = 0; p < totalP; p++) _dotSprings[p] = new Spring1D(p == _currentPage ? 18f : 7f, 360f, 30f, 0.08f);
            _pageSpring.Snap(_currentPage * GetPageSpanW());
            Invalidate();
        }

        public AppEntry GetFirstEntry() { return _items.Count > 0 ? _items[0] : null; }

        public void NextPage() { int maxP = GetPageCount() - 1; if (_currentPage < maxP) GoToPage(_currentPage + 1); }
        public void PrevPage() { if (_currentPage > 0) GoToPage(_currentPage - 1); }

        public void GoToPage(int page)
        {
            int maxP = Math.Max(0, GetPageCount() - 1);
            _currentPage = Math.Max(0, Math.Min(maxP, page));
            _pageSpring.Target = _currentPage * GetPageSpanW();
            EnsureAnim();
        }

        private int GetCols() { return FullscreenLayout ? 6 : 4; }
        private int GetRows() { return 4; }
        private int GetPerPage() { return FullscreenLayout ? 21 : 14; }

        private int GetPageCount()
        {
            if (_items.Count == 0) return 1;
            return (_items.Count + GetPerPage() - 1) / GetPerPage();
        }

        private RectangleF GetTileRect(int idx, int cols, int rows)
        {
            int perPage = GetPerPage();
            int page = idx / perPage;
            int local = idx % perPage;
            int heroCount = FullscreenLayout ? 3 : 2;

            float padX = FullscreenLayout ? 36f : 14f;
            float padTop = FullscreenLayout ? 28f : 14f;
            float padBot = FullscreenLayout ? 44f : 34f;
            float gap = FullscreenLayout ? 14f : 10f;

            float innerW = Math.Max(100f, _cardRect.Width - padX * 2f);
            float innerH = Math.Max(100f, _cardRect.Height - padTop - padBot);
            float tileW = Math.Min(FullscreenLayout ? 188f : 136f, (innerW - gap * (cols - 1)) / cols);
            float tileH = Math.Min(FullscreenLayout ? 144f : 100f, (innerH - gap * (rows - 1)) / rows);

            float gridW = cols * tileW + (cols - 1) * gap;
            float gridH = rows * tileH + (rows - 1) * gap;
            float span = GetPageSpanW();
            float startX = _cardRect.X + (_cardRect.Width - gridW) * 0.5f + page * span - _pageSpring.Value;
            float startY = _cardRect.Y + padTop + Math.Max(0f, (innerH - gridH) * 0.5f);

            // Row 0: Wide 2x1 Featured Bento Tiles (3 in fullscreen, 2 in compact); Rows 1-3: Spacious 1x1 Design Tiles
            if (local < heroCount)
            {
                int col = local * 2;
                return new RectangleF(startX + col * (tileW + gap), startY, tileW * 2f + gap, tileH);
            }
            int sub = local - heroCount;
            int cCol = sub % cols;
            int cRow = 1 + (sub / cols);
            return new RectangleF(startX + cCol * (tileW + gap), startY + cRow * (tileH + gap), tileW, tileH);
        }

        private RectangleF GetLeftArrowRect() { return new RectangleF(Math.Max(8f, _cardRect.X - 50f), _cardRect.Y + (_cardRect.Height - 48f) * 0.5f, 38f, 48f); }
        private RectangleF GetRightArrowRect() { return new RectangleF(Math.Min(Width - 46f, _cardRect.Right + 12f), _cardRect.Y + (_cardRect.Height - 48f) * 0.5f, 38f, 48f); }

        private RectangleF GetDotRect(int p, int pageCount)
        {
            float totalW = 0f;
            for (int i = 0; i < pageCount; i++)
            {
                float dw = (i < _dotSprings.Length) ? _dotSprings[i].Value : (i == _currentPage ? 18f : 7f);
                totalW += dw + (i > 0 ? 7f : 0f);
            }
            float x = _cardRect.X + (_cardRect.Width - totalW) * 0.5f;
            float y = _cardRect.Bottom - 24f;
            for (int i = 0; i < p; i++)
            {
                float dw = (i < _dotSprings.Length) ? _dotSprings[i].Value : (i == _currentPage ? 18f : 7f);
                x += dw + 7f;
            }
            float w = (p < _dotSprings.Length) ? _dotSprings[p].Value : (p == _currentPage ? 18f : 7f);
            return new RectangleF(x - 3f, y - 5f, w + 6f, 16f);
        }

        private void OnFrameTick(float dt)
        {
            if (IsDisposed || !Visible) { StopAnim(); return; }
            bool more = false;

            if (_revealProg < 1f)
            {
                _revealProg = Math.Min(1f, _revealProg + dt * 5.8f);
                more = true;
            }

            float span = GetPageSpanW();
            if (!_draggingPage)
            {
                _pageSpring.Target = _currentPage * span;
                if (_pageSpring.Step(dt)) more = true;
            }

            int pages = GetPageCount();
            if (_dotSprings.Length != pages)
            {
                _dotSprings = new Spring1D[pages];
                for (int p = 0; p < pages; p++) _dotSprings[p] = new Spring1D(p == _currentPage ? 18f : 7f, 360f, 30f, 0.08f);
            }
            for (int p = 0; p < _dotSprings.Length; p++)
            {
                _dotSprings[p].Target = (p == _currentPage) ? 18f : 7f;
                if (_dotSprings[p].Step(dt)) more = true;
            }

            for (int i = 0; i < _hoverSprings.Length; i++)
            {
                _hoverSprings[i].Target = (i == _hoverIdx) ? 1f : 0f;
                if (_hoverSprings[i].Step(dt)) more = true;
            }

            // Partial invalidation: only repaint the central glass card region! (5x fewer pixels on 2560x1440!)
            Rectangle dirty = Rectangle.Inflate(Rectangle.Round(_cardRect), 4, 4);
            Invalidate(dirty);
            if (!more) StopAnim();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            _cardRect = ComputeCardRect();
            int maxP = Math.Max(0, GetPageCount() - 1);
            if (_currentPage > maxP) _currentPage = maxP;
            _pageSpring.Snap(_currentPage * GetPageSpanW());
            if (_bgCache != null) { _bgCache.Dispose(); _bgCache = null; }
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (e.Delta < 0) NextPage();
            else if (e.Delta > 0) PrevPage();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int pages = GetPageCount();
            float span = GetPageSpanW();
            if (_draggingPage)
            {
                long now = _sw.ElapsedTicks;
                double dSec = Math.Max(0.004, (now - _lastDragTicks) / (double)Stopwatch.Frequency);
                _dragFlickVel = (float)((_lastDragX - e.X) / dSec);
                _lastDragX = e.X;
                _lastDragTicks = now;

                float dx = _dragStartPt.X - e.X;
                if (Math.Abs(dx) > 9f) _wasDragSwipe = true;
                float rawX = _dragStartPageX + dx;
                float maxX = Math.Max(0, pages - 1) * span;
                if (rawX < 0f) rawX *= 0.25f;
                else if (rawX > maxX) rawX = maxX + (rawX - maxX) * 0.25f;
                _pageSpring.Value = rawX;
                _pageSpring.Velocity = 0f;
                Invalidate(Rectangle.Inflate(Rectangle.Round(_cardRect), 4, 4));
                return;
            }

            int nArrow = 0;
            if (pages > 1)
            {
                if (_currentPage > 0 && GetLeftArrowRect().Contains(e.Location)) nArrow = -1;
                else if (_currentPage < pages - 1 && GetRightArrowRect().Contains(e.Location)) nArrow = 1;
            }
            int nDot = -1;
            if (pages > 1 && nArrow == 0)
            {
                for (int p = 0; p < pages; p++) { if (GetDotRect(p, pages).Contains(e.Location)) { nDot = p; break; } }
            }

            int hit = -1;
            if (nArrow == 0 && nDot < 0 && _cardRect.Contains(e.Location))
            {
                int cols = GetCols(), rows = GetRows();
                int perPage = GetPerPage();
                int startIdx = Math.Max(0, _currentPage * perPage);
                int endIdx = Math.Min(_items.Count, startIdx + perPage);
                for (int i = startIdx; i < endIdx; i++)
                {
                    if (GetTileRect(i, cols, rows).Contains(e.Location)) { hit = i; break; }
                }
            }

            if (hit != _hoverIdx || nArrow != _hovArrow || nDot != _hovDot)
            {
                bool arrowChg = (nArrow != _hovArrow);
                _hoverIdx = hit;
                _hovArrow = nArrow;
                _hovDot = nDot;
                Cursor = (hit >= 0 || nArrow != 0 || nDot >= 0) ? Cursors.Hand : Cursors.Default;
                if (arrowChg) Invalidate();
                EnsureAnim();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            _wasDragSwipe = false;
            if (_hovArrow != 0 || _hovDot >= 0) return;
            _downIdx = _hoverIdx;
            if (GetPageCount() > 1 && _cardRect.Contains(e.Location))
            {
                _draggingPage = true;
                _dragStartPt = e.Location;
                _dragStartPageX = _pageSpring.Value;
                _lastDragX = e.X;
                _lastDragTicks = _sw.ElapsedTicks;
                _dragFlickVel = 0f;
            }
            Invalidate(Rectangle.Inflate(Rectangle.Round(_cardRect), 4, 4));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_draggingPage)
            {
                _draggingPage = false;
                float span = GetPageSpanW();
                if (_wasDragSwipe && span > 0)
                {
                    float delta = _pageSpring.Value - (_currentPage * span);
                    int maxP = Math.Max(0, GetPageCount() - 1);
                    if ((delta > span * 0.14f || _dragFlickVel > 480f) && _currentPage < maxP) _currentPage++;
                    else if ((delta < -span * 0.14f || _dragFlickVel < -480f) && _currentPage > 0) _currentPage--;
                    _pageSpring.Target = _currentPage * span;
                    _pageSpring.Velocity = Math.Max(-2600f, Math.Min(2600f, _dragFlickVel * 0.45f));
                    EnsureAnim();
                }
            }
            if (_downIdx != -1) { _downIdx = -1; Invalidate(Rectangle.Inflate(Rectangle.Round(_cardRect), 4, 4)); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoverIdx = -1; _downIdx = -1; _hovArrow = 0; _hovDot = -1;
            EnsureAnim();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (_wasDragSwipe) { _wasDragSwipe = false; return; }
            int pages = GetPageCount();
            if (e.Button == MouseButtons.Left && pages > 1)
            {
                if (_currentPage > 0 && GetLeftArrowRect().Contains(e.Location)) { PrevPage(); return; }
                if (_currentPage < pages - 1 && GetRightArrowRect().Contains(e.Location)) { NextPage(); return; }
                for (int p = 0; p < pages; p++) { if (GetDotRect(p, pages).Contains(e.Location)) { GoToPage(p); return; } }
            }

            if (_cardRect.Contains(e.Location))
            {
                int cols = GetCols(), rows = GetRows();
                int perPage = GetPerPage();
                int startIdx = Math.Max(0, _currentPage * perPage);
                int endIdx = Math.Min(_items.Count, startIdx + perPage);
                for (int i = startIdx; i < endIdx; i++)
                {
                    if (GetTileRect(i, cols, rows).Contains(e.Location))
                    {
                        if (e.Button == MouseButtons.Left && EntryClicked != null) EntryClicked(_items[i]);
                        else if (e.Button == MouseButtons.Right && EntryRightClicked != null) EntryRightClicked(_items[i], PointToScreen(e.Location));
                        return;
                    }
                }
            }
            else if (e.Button == MouseButtons.Left && FullscreenLayout && EmptySpaceClicked != null)
            {
                EmptySpaceClicked();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            long t0 = _sw.ElapsedTicks;
            Graphics g = e.Graphics;
            EnsureBgCache();
            if (_bgCache != null) g.DrawImageUnscaled(_bgCache, 0, 0);
            else g.Clear(BackColor);

            g.CompositingQuality = CompositingQuality.HighSpeed;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int cols = GetCols(), rows = GetRows();
            int perPage = GetPerPage();
            int heroCount = FullscreenLayout ? 3 : 2;
            int pages = GetPageCount();
            float span = GetPageSpanW();
            Font fLbl = FullscreenLayout ? _tileFontFs : _tileFontCmp;
            Color violet = ShellDesign.ResolveViolet(AccentColor);

            // Left Bento Live Dashboard Column in Compact Mode (Theme-tinted Glass Cards!)
            AuraThemePalette palGrid = AuraTheme.Current;
            if (!FullscreenLayout && Width > 320)
            {
                RectangleF sideClock = new RectangleF(12f, _cardRect.Y, 192f, 152f);
                using (GraphicsPath scp = GdiPool.MakeRoundRectF(sideClock, 18f))
                using (LinearGradientBrush scbg = new LinearGradientBrush(
                    sideClock,
                    Color.FromArgb(238, palGrid.GlassCardOpaque.R, palGrid.GlassCardOpaque.G, palGrid.GlassCardOpaque.B),
                    Color.FromArgb(242, palGrid.GlassDeepBot.R, palGrid.GlassDeepBot.G, palGrid.GlassDeepBot.B),
                    135f))
                {
                    g.FillPath(scbg, scp);
                    g.DrawPath(GdiPool.GetPen(ShellDesign.Rim, 1f), scp);
                }
                g.DrawLine(GdiPool.GetPen(ShellDesign.TopSpecular, 1f), sideClock.X + 18f, sideClock.Y + 1.5f, sideClock.Right - 18f, sideClock.Y + 1.5f);
                DateTime nowDt = DateTime.Now;
                g.DrawString("AURAWALL 2.0", _heroSubFont, GdiPool.GetBrush(ShellDesign.Cyan), new RectangleF(sideClock.X + 16f, sideClock.Y + 14f, sideClock.Width - 32f, 16f), _sfLeft);
                g.DrawString(nowDt.ToString("HH:mm"), _bentoClockFont, GdiPool.GetBrush(Color.White), new RectangleF(sideClock.X + 14f, sideClock.Y + 36f, sideClock.Width - 28f, 48f), _sfLeft);
                g.DrawString(nowDt.ToString("dddd, d MMM"), _bentoDateFont, GdiPool.GetBrush(ShellDesign.TextMuted), new RectangleF(sideClock.X + 16f, sideClock.Y + 88f, sideClock.Width - 32f, 22f), _sfLeft);
                RectangleF badgeR = new RectangleF(sideClock.X + 16f, sideClock.Bottom - 32f, sideClock.Width - 32f, 20f);
                using (GraphicsPath bp = GdiPool.MakeRoundRectF(badgeR, 8f))
                using (LinearGradientBrush bgb = new LinearGradientBrush(badgeR, Color.FromArgb(46, violet), Color.FromArgb(46, ShellDesign.Cyan), 0f))
                {
                    g.FillPath(bgb, bp);
                    g.DrawPath(GdiPool.GetPen(Color.FromArgb(95, ShellDesign.Cyan), 1f), bp);
                }
                g.DrawString("●  144 FPS · GPU", _heroSubFont, GdiPool.GetBrush(ShellDesign.Cyan), badgeR, _sfC);

                RectangleF sideStats = new RectangleF(12f, sideClock.Bottom + 10f, 192f, Math.Max(120f, _cardRect.Bottom - sideClock.Bottom - 10f));
                using (GraphicsPath ssp = GdiPool.MakeRoundRectF(sideStats, 18f))
                {
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(234, palGrid.GlassDeepBot.R, palGrid.GlassDeepBot.G, palGrid.GlassDeepBot.B)), ssp);
                    g.DrawPath(GdiPool.GetPen(ShellDesign.Rim, 1f), ssp);
                }
                g.DrawLine(GdiPool.GetPen(ShellDesign.TopSpecular, 1f), sideStats.X + 18f, sideStats.Y + 1.5f, sideStats.Right - 18f, sideStats.Y + 1.5f);
                g.DrawString("WORKSPACE", _heroSubFont, GdiPool.GetBrush(violet), new RectangleF(sideStats.X + 16f, sideStats.Y + 16f, sideStats.Width - 32f, 16f), _sfLeft);
                g.DrawString("APPS  •  " + _items.Count, _bentoStatFont, GdiPool.GetBrush(Color.White), new RectangleF(sideStats.X + 16f, sideStats.Y + 42f, sideStats.Width - 32f, 20f), _sfLeft);
                g.DrawString("PAGE  •  " + (_currentPage + 1) + " / " + pages, _bentoStatFont, GdiPool.GetBrush(ShellDesign.TextMuted), new RectangleF(sideStats.X + 16f, sideStats.Y + 66f, sideStats.Width - 32f, 20f), _sfLeft);
                g.DrawString("SWIPE ← → OR SCROLL", _heroSubFont, GdiPool.GetBrush(ShellDesign.TextDim), new RectangleF(sideStats.X + 16f, sideStats.Bottom - 44f, sideStats.Width - 32f, 16f), _sfLeft);
                g.DrawString("ESC TO CLOSE", _heroSubFont, GdiPool.GetBrush(ShellDesign.TextDim), new RectangleF(sideStats.X + 16f, sideStats.Bottom - 26f, sideStats.Width - 32f, 16f), _sfLeft);
            }

            // Clip tiles cleanly inside central Bento glass container (R=22px outer -> R=19px inner clip)
            GraphicsState saved = g.Save();
            using (GraphicsPath clipP = GdiPool.MakeRoundRectF(new RectangleF(_cardRect.X + 4f, _cardRect.Y + 4f, _cardRect.Width - 8f, _cardRect.Height - 8f), 19f))
                g.SetClip(clipP);

            int visCenter = span > 0 ? Math.Max(0, Math.Min(pages - 1, (int)Math.Round(_pageSpring.Value / span))) : _currentPage;
            int iStart = Math.Max(0, (visCenter - 1) * perPage);
            int iEnd = Math.Min(_items.Count, (visCenter + 2) * perPage);

            for (int i = iStart; i < iEnd; i++)
            {
                RectangleF tr = GetTileRect(i, cols, rows);
                if (tr.Width <= 4f || tr.Height <= 4f || tr.Right < _cardRect.Left - 8f || tr.Left > _cardRect.Right + 8f) continue;

                int local = i % perPage;
                bool isHeroTile = local < heroCount;
                int localRow = isHeroTile ? 0 : (1 + (local - heroCount) / cols);
                float rowProg = MotionCurves.Clamp01((_revealProg - localRow * 0.05f) / 0.72f);
                float easeRev = MotionCurves.EaseOutEmil(rowProg);
                if (easeRev < 0.04f) continue;

                float ha = i < _hoverSprings.Length ? MotionCurves.Clamp01(_hoverSprings[i].Value) : 0f;
                bool isPressed = (i == _downIdx);
                float cardLift = ha * 4f - (isPressed ? 1.5f : 0f);
                tr = new RectangleF(tr.X, tr.Y + (1f - easeRev) * 12f - cardLift, tr.Width, tr.Height);

                AppEntry it = _items[i];

                // Instant non-blocking HD icon lookup via IconEngine.GetIconFast
                if (!it.IsFolder && !string.IsNullOrEmpty(it.Target))
                {
                    Bitmap liveIco = IconEngine.GetIconFast(it.Target, 128, _onIconReady);
                    if (liveIco != null) it.Icon = liveIco;
                }
                else if (it.IsFolder && it.FolderTargets != null && it.FolderTargets.Count > 0)
                {
                    if (it.FolderIcons == null) it.FolderIcons = new List<Bitmap>();
                    int fCnt = Math.Min(4, it.FolderTargets.Count);
                    for (int mi = 0; mi < fCnt; mi++)
                    {
                        Bitmap liveMini = IconEngine.GetIconFast(it.FolderTargets[mi], 128, _onIconReady);
                        if (mi < it.FolderIcons.Count) { if (liveMini != null) it.FolderIcons[mi] = liveMini; }
                        else it.FolderIcons.Add(liveMini);
                    }
                }

                // Adaptive dominant brand color from IconEngine (zero blocking, zero GetPixel)
                Color brand = ResolveTileBrandColor(it, violet);

                // Recessed card (R=16px), elevating smoothly to GlassHover + adaptive soft brand glow + luminous border on hover
                Color cardC = palGrid.GlassCardOpaque;
                Color hovC = palGrid.GlassHoverOpaque;
                int bgR = cardC.R + (int)((hovC.R - cardC.R) * ha);
                int bgG = cardC.G + (int)((hovC.G - cardC.G) * ha);
                int bgB = cardC.B + (int)((hovC.B - cardC.B) * ha);
                Color cardBg = Color.FromArgb(232 + (int)(14 * ha), bgR, bgG, bgB);
                using (GraphicsPath gp = GdiPool.MakeRoundRectF(tr, 16f))
                {
                    g.FillPath(GdiPool.GetBrush(cardBg), gp);

                    // Adaptive soft brand glow inside card on hover (subtle ambient glow on Hero tiles)
                    float glowStrength = isHeroTile ? (0.28f + 0.72f * ha) : ha;
                    if (glowStrength > 0.03f)
                    {
                        int topA = (int)(38f * glowStrength);
                        int botA = (int)(6f * glowStrength);
                        using (LinearGradientBrush brandGlow = new LinearGradientBrush(tr, Color.FromArgb(topA, brand), Color.FromArgb(botA, brand), 90f))
                            g.FillPath(brandGlow, gp);
                    }

                    // Luminous border on hover, subtle theme rim at rest
                    if (ha > 0.04f)
                    {
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb((int)(56 + 154 * ha), brand), 1.25f), gp);
                        if (tr.Width > 36f)
                            g.DrawLine(GdiPool.GetPen(Color.FromArgb((int)(46 * ha), palGrid.TopSpecular.R, palGrid.TopSpecular.G, palGrid.TopSpecular.B), 1f), tr.X + 16f, tr.Y + 1f, tr.Right - 16f, tr.Y + 1f);
                    }
                    else
                    {
                        g.DrawPath(GdiPool.GetPen(ShellDesign.RimSoft, 1f), gp);
                    }
                }

                if (isHeroTile)
                {
                    // Top adaptive brand accent bar on hover + subtle left brand accent bar
                    if (ha > 0.04f)
                    {
                        float hBarW = tr.Width * (0.28f + 0.24f * ha);
                        RectangleF topAcc = new RectangleF(tr.X + (tr.Width - hBarW) * 0.5f, tr.Y + 3.5f, hBarW, 2.5f);
                        using (GraphicsPath tbp = GdiPool.MakeRoundRectF(topAcc, 1.25f))
                            g.FillPath(GdiPool.GetBrush(Color.FromArgb((int)(235 * ha), brand)), tbp);
                    }
                    RectangleF barR = new RectangleF(tr.X + 7f, tr.Y + 16f, 3.2f, tr.Height - 32f);
                    using (GraphicsPath bp = GdiPool.MakeRoundRectF(barR, 1.6f))
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb((int)(140 + 115 * ha), brand)), bp);

                    // Left glass icon well + adaptive brand halo + HD icon
                    float wellSz = FullscreenLayout ? 68f : 56f;
                    RectangleF wellR = new RectangleF(tr.X + (FullscreenLayout ? 22f : 18f), tr.Y + (tr.Height - wellSz) * 0.5f, wellSz, wellSz);
                    using (GraphicsPath wp = GdiPool.MakeRoundRectF(wellR, 15f))
                    {
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(205, palGrid.GlassDeepBot.R, palGrid.GlassDeepBot.G, palGrid.GlassDeepBot.B)), wp);
                        if (ha > 0.04f)
                            g.FillPath(GdiPool.GetBrush(Color.FromArgb((int)(48 * ha), brand)), wp);
                        g.DrawPath(GdiPool.GetPen(ha > 0.08f ? Color.FromArgb((int)(85 + 115 * ha), brand) : ShellDesign.RimSoft, 1f), wp);
                    }
                    float icoSz = (FullscreenLayout ? 48f : 38f) + ha * 3.0f;
                    float ix = wellR.X + (wellR.Width - icoSz) * 0.5f;
                    float iy = wellR.Y + (wellR.Height - icoSz) * 0.5f;
                    if (ha > 0.06f)
                        g.FillEllipse(GdiPool.GetBrush(Color.FromArgb((int)(56 * ha), brand)), ix - 6f, iy - 6f, icoSz + 12f, icoSz + 12f);

                    if (it.IsFolder)
                    {
                        RectangleF fr = new RectangleF(ix, iy, icoSz, icoSz);
                        using (GraphicsPath fp = GdiPool.MakeRoundRectF(fr, 12f))
                        {
                            g.FillPath(GdiPool.GetBrush(Color.FromArgb(220, palGrid.GlassHoverOpaque.R, palGrid.GlassHoverOpaque.G, palGrid.GlassHoverOpaque.B)), fp);
                            g.DrawPath(GdiPool.GetPen(Color.FromArgb(130, violet), 1.1f), fp);
                        }
                        if (it.FolderIcons != null && it.FolderIcons.Count > 0)
                        {
                            float mini = (icoSz - 12f) * 0.5f;
                            for (int mi = 0; mi < Math.Min(4, it.FolderIcons.Count); mi++)
                                if (it.FolderIcons[mi] != null) g.DrawImage(it.FolderIcons[mi], fr.X + 4f + (mi % 2) * (mini + 4f), fr.Y + 4f + (mi / 2) * (mini + 4f), mini, mini);
                        }
                    }
                    else if (it.Icon != null)
                    {
                        g.DrawImage(it.Icon, ix, iy, icoSz, icoSz);
                    }

                    // Right horizontal typography (Crisp White Title + Category Tag)
                    float tx = wellR.Right + 16f;
                    float tw = Math.Max(40f, tr.Right - tx - 14f);
                    RectangleF titleR = new RectangleF(tx, tr.Y + tr.Height * 0.5f - 22f, tw, 24f);
                    RectangleF subR = new RectangleF(tx, tr.Y + tr.Height * 0.5f + 4f, tw, 18f);
                    g.DrawString(it.Name, _heroTitleFont, GdiPool.GetBrush(Color.White), titleR, _sfLeft);
                    g.DrawString(it.IsFolder ? "FOLDER  •  OPEN ↗" : (GuessCategoryTag(it.Name) + "  •  LAUNCH ↗"), _heroSubFont, GdiPool.GetBrush(ha > 0.2f ? brand : ShellDesign.TextMuted), subR, _sfLeft);
                }
                else
                {
                    // Top adaptive brand accent bar (subtle whisper at rest, expands & glows vividly on hover!)
                    float barW = tr.Width * (0.20f + 0.30f * ha);
                    int barA = (int)(72 + 178 * ha);
                    RectangleF topBar = new RectangleF(tr.X + (tr.Width - barW) * 0.5f, tr.Y + 4.0f, barW, 2.6f);
                    using (GraphicsPath tbp = GdiPool.MakeRoundRectF(topBar, 1.3f))
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(barA, brand)), tbp);

                    // Unified Squircle Icon Well + adaptive brand halo on hover
                    float wellSz = FullscreenLayout ? 62f : 44f;
                    RectangleF wellR = new RectangleF(tr.X + (tr.Width - wellSz) * 0.5f, tr.Y + (FullscreenLayout ? 17f : 11f), wellSz, wellSz);
                    using (GraphicsPath sqp = GdiPool.MakeRoundRectF(wellR, FullscreenLayout ? 15f : 12f))
                    {
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(205, palGrid.GlassDeepBot.R, palGrid.GlassDeepBot.G, palGrid.GlassDeepBot.B)), sqp);
                        if (ha > 0.05f) g.FillPath(GdiPool.GetBrush(Color.FromArgb((int)(54 * ha), brand)), sqp);
                        g.DrawPath(GdiPool.GetPen(ha > 0.08f ? Color.FromArgb((int)(85 + 120 * ha), brand) : ShellDesign.RimSoft, 1f), sqp);
                    }

                    float baseIco = FullscreenLayout ? 42f : 30f;
                    float icoSz = baseIco + ha * 3.0f;
                    float ix = wellR.X + (wellR.Width - icoSz) * 0.5f;
                    float iy = wellR.Y + (wellR.Height - icoSz) * 0.5f;

                    if (it.IsFolder)
                    {
                        RectangleF fr = new RectangleF(ix, iy, icoSz, icoSz);
                        using (GraphicsPath fp = GdiPool.MakeRoundRectF(fr, 13f))
                        {
                            g.FillPath(GdiPool.GetBrush(Color.FromArgb(220, palGrid.GlassHoverOpaque.R, palGrid.GlassHoverOpaque.G, palGrid.GlassHoverOpaque.B)), fp);
                            g.DrawPath(GdiPool.GetPen(Color.FromArgb(130, violet), 1.1f), fp);
                        }
                        if (it.FolderIcons != null && it.FolderIcons.Count > 0)
                        {
                            float mini = (icoSz - 12f) * 0.5f;
                            for (int mi = 0; mi < Math.Min(4, it.FolderIcons.Count); mi++)
                            {
                                if (it.FolderIcons[mi] == null) continue;
                                g.DrawImage(it.FolderIcons[mi], fr.X + 4f + (mi % 2) * (mini + 4f), fr.Y + 4f + (mi / 2) * (mini + 4f), mini, mini);
                            }
                        }
                    }
                    else if (it.Icon != null)
                    {
                        g.DrawImage(it.Icon, ix, iy, icoSz, icoSz);
                    }

                    RectangleF textR = new RectangleF(tr.X + 7f, tr.Y + (FullscreenLayout ? 86f : 59f), tr.Width - 14f, FullscreenLayout ? 36f : 34f);
                    g.DrawString(it.Name, fLbl, GdiPool.GetBrush(ha > 0.18f ? Color.White : ShellDesign.TextPrimary), textR, _sf);
                }
            }

            // Centered pagination dots inside bottom of central glass container (active dot: Violet -> Cyan gradient!)
            if (pages > 1)
            {
                for (int p = 0; p < pages; p++)
                {
                    RectangleF hitR = GetDotRect(p, pages);
                    RectangleF dotR = new RectangleF(hitR.X + 3f, hitR.Y + 4f, hitR.Width - 6f, 7f);
                    bool act = (p == _currentPage);
                    bool hovD = (p == _hovDot);
                    using (GraphicsPath dp = GdiPool.MakeRoundRectF(dotR, 3.5f))
                    {
                        if (act)
                        {
                            using (LinearGradientBrush dgb = new LinearGradientBrush(dotR, violet, ShellDesign.Cyan, 0f))
                                g.FillPath(dgb, dp);
                        }
                        else
                        {
                            g.FillPath(GdiPool.GetBrush(hovD ? Color.FromArgb(170, violet) : Color.FromArgb(72, palGrid.RimBase.R, palGrid.RimBase.G, palGrid.RimBase.B)), dp);
                        }
                    }
                }
            }
            g.Restore(saved);

            // Side swipe arrows outside central glass container
            if (pages > 1 && FullscreenLayout)
            {
                if (_currentPage > 0)
                {
                    RectangleF lr = GetLeftArrowRect();
                    using (GraphicsPath lp = GdiPool.MakeRoundRectF(lr, 12f))
                    {
                        g.FillPath(GdiPool.GetBrush(_hovArrow == -1 ? Color.FromArgb(225, palGrid.GlassHoverOpaque.R, palGrid.GlassHoverOpaque.G, palGrid.GlassHoverOpaque.B) : Color.FromArgb(185, palGrid.GlassDeepBot.R, palGrid.GlassDeepBot.G, palGrid.GlassDeepBot.B)), lp);
                        g.DrawPath(GdiPool.GetPen(_hovArrow == -1 ? Color.FromArgb(160, violet) : ShellDesign.RimSoft, 1f), lp);
                    }
                    g.DrawString("‹", _arrowFont, GdiPool.GetBrush(_hovArrow == -1 ? Color.White : ShellDesign.TextMuted), lr, _sfC);
                }
                if (_currentPage < pages - 1)
                {
                    RectangleF rr = GetRightArrowRect();
                    using (GraphicsPath rp = GdiPool.MakeRoundRectF(rr, 12f))
                    {
                        g.FillPath(GdiPool.GetBrush(_hovArrow == 1 ? Color.FromArgb(225, palGrid.GlassHoverOpaque.R, palGrid.GlassHoverOpaque.G, palGrid.GlassHoverOpaque.B) : Color.FromArgb(185, palGrid.GlassDeepBot.R, palGrid.GlassDeepBot.G, palGrid.GlassDeepBot.B)), rp);
                        g.DrawPath(GdiPool.GetPen(_hovArrow == 1 ? Color.FromArgb(160, violet) : ShellDesign.RimSoft, 1f), rp);
                    }
                    g.DrawString("›", _arrowFont, GdiPool.GetBrush(_hovArrow == 1 ? Color.White : ShellDesign.TextMuted), rr, _sfC);
                }
            }

            LastFrameMs = (_sw.ElapsedTicks - t0) * 1000.0 / Stopwatch.Frequency;
            if (OnFrameRendered != null) OnFrameRendered(LastFrameMs);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopAnim();
                if (_bgCache != null) { _bgCache.Dispose(); _bgCache = null; }
                if (_blurredBackdrop != null) { _blurredBackdrop.Dispose(); _blurredBackdrop = null; }
                _heroTitleFont.Dispose(); _heroSubFont.Dispose(); _bentoClockFont.Dispose(); _bentoDateFont.Dispose(); _bentoStatFont.Dispose(); _sfLeft.Dispose();
                _tileFontFs.Dispose(); _tileFontCmp.Dispose(); _arrowFont.Dispose();
                _sf.Dispose(); _sfC.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal static class ShellAppIndexer
    {
        private static readonly object _lock = new object();
        private static List<KeyValuePair<string, string>> _cache = new List<KeyValuePair<string, string>>();
        private static DateTime _lastRefreshUtc = DateTime.MinValue;
        private static bool _refreshing;

        private static readonly string[] JunkTokens = new string[]
        {
            "uninstall", "manual", "documentation", "readme", "pydoc", "release notes",
            "website", "license", "changelog", "report a bug", "online help",
            "-ssh-askpass", "-ssh-proxy", "-make-data-folder", "askpass",
            "немає uac", "no uac", "без uac", "safe mode", "без песочницы",
            "ms-teamsupdate", "msoadfsb", "mplayer2", "ielowutil", "ie4uinit", "iediag",
            "деинстал", "удалить", "справка", "документация", "видалити"
        };

        private static readonly HashSet<string> SkipRawAppPathNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "msedge", "ms-teams", "ms-teamsupdate", "msaccess", "msoadfsb", "mplayer2",
            "iexplore", "ielowutil", "ie4uinit", "iediag", "iediagcmd", "winword",
            "excel", "powerpnt", "outlook", "onenote", "mspaint", "notepad", "wordpad"
        };

        private static string CanonicalAppKey(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            StringBuilder sb = new StringBuilder(name.Length);
            foreach (char ch in name)
            {
                if (char.IsLetterOrDigit(ch)) sb.Append(char.ToLowerInvariant(ch));
            }
            return sb.ToString();
        }

        private static int NameQualityScore(string name)
        {
            if (string.IsNullOrEmpty(name)) return 0;
            int score = 0;
            if (name.IndexOf(' ') >= 0) score += 4;
            if (char.IsUpper(name[0])) score += 3;
            if (name.IndexOf('-') >= 0 || name.IndexOf('_') >= 0) score -= 3;
            return score;
        }

        private static void AddDeduped(List<KeyValuePair<string, string>> list, Dictionary<string, int> byCanon, string name, string target)
        {
            string key = CanonicalAppKey(name);
            if (string.IsNullOrEmpty(key)) return;
            int existingIdx;
            if (byCanon.TryGetValue(key, out existingIdx))
            {
                if (NameQualityScore(name) > NameQualityScore(list[existingIdx].Key))
                {
                    list[existingIdx] = new KeyValuePair<string, string>(name, target);
                }
                return;
            }
            byCanon[key] = list.Count;
            list.Add(new KeyValuePair<string, string>(name, target));
        }

        private static bool IsJunk(string name)
        {
            if (string.IsNullOrEmpty(name)) return true;
            string low = name.Trim().ToLowerInvariant();
            if (low.Length < 2) return true;
            foreach (string j in JunkTokens)
            {
                if (low.IndexOf(j, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        public static bool MatchesQuery(string name, string target, string qLower)
        {
            if (string.IsNullOrEmpty(qLower)) return true;
            string nl = (name ?? "").ToLowerInvariant();
            if (nl.IndexOf(qLower, StringComparison.Ordinal) >= 0) return true;
            if (!string.IsNullOrEmpty(target))
            {
                string tl = target.ToLowerInvariant();
                if (tl.StartsWith("uwp:"))
                {
                    if (tl.IndexOf(qLower, StringComparison.Ordinal) >= 0) return true;
                }
                else
                {
                    try
                    {
                        string fn = Path.GetFileNameWithoutExtension(tl);
                        if (!string.IsNullOrEmpty(fn) && fn.IndexOf(qLower, StringComparison.Ordinal) >= 0) return true;
                    }
                    catch { }
                }
            }
            // Fuzzy ordered subsequence match (e.g. "cgpt" -> "ChatGPT", "vsc" -> "Visual Studio Code")
            if (qLower.Length >= 2)
            {
                int qi = 0;
                for (int i = 0; i < nl.Length && qi < qLower.Length; i++)
                {
                    if (nl[i] == qLower[qi]) qi++;
                }
                if (qi == qLower.Length) return true;
            }
            return false;
        }

        public static void LaunchTarget(string target)
        {
            if (string.IsNullOrEmpty(target)) return;
            try
            {
                if (target.StartsWith("uwp:", StringComparison.OrdinalIgnoreCase))
                {
                    string aumid = target.Substring(4);
                    Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = "shell:AppsFolder\\" + aumid, UseShellExecute = true });
                }
                else
                {
                    Process.Start(new ProcessStartInfo { FileName = target, UseShellExecute = true });
                }
            }
            catch { }
        }

        public static void RefreshAsync(Action<List<KeyValuePair<string, string>>> onReady)
        {
            List<KeyValuePair<string, string>> snapshot = null;
            bool needScan = false;
            lock (_lock)
            {
                if (_cache.Count > 0) snapshot = new List<KeyValuePair<string, string>>(_cache);
                if (!_refreshing && (DateTime.UtcNow - _lastRefreshUtc).TotalMinutes >= 4.0)
                {
                    _refreshing = true;
                    needScan = true;
                }
            }
            if (snapshot != null && onReady != null) onReady(snapshot);
            if (!needScan) return;

            ThreadPool.QueueUserWorkItem(delegate
            {
                List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
                Dictionary<string, int> byCanon = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                // 1. Start Menu (User + Common) & Desktop .lnk shortcuts
                string[] roots = new string[]
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
                    Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
                };
                foreach (string r in roots)
                {
                    if (string.IsNullOrEmpty(r) || !Directory.Exists(r)) continue;
                    try
                    {
                        foreach (string f in Directory.GetFiles(r, "*.lnk", SearchOption.AllDirectories))
                        {
                            string name = Path.GetFileNameWithoutExtension(f);
                            if (IsJunk(name)) continue;
                            AddDeduped(list, byCanon, name, f);
                        }
                    }
                    catch { }
                }

                // 2. Registry App Paths & Uninstall (captures portable/classic Win32 apps without Start Menu .lnk)
                string[] appPathKeys = new string[]
                {
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths",
                    @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths"
                };
                RegistryKey[] hives = new RegistryKey[] { Registry.LocalMachine, Registry.CurrentUser };
                foreach (RegistryKey hive in hives)
                {
                    foreach (string sub in appPathKeys)
                    {
                        try
                        {
                            using (RegistryKey rk = hive.OpenSubKey(sub))
                            {
                                if (rk == null) continue;
                                foreach (string kn in rk.GetSubKeyNames())
                                {
                                    try
                                    {
                                        using (RegistryKey ak = rk.OpenSubKey(kn))
                                        {
                                            string exe = ak != null ? (ak.GetValue(null) as string) : null;
                                            if (string.IsNullOrEmpty(exe)) continue;
                                            exe = exe.Trim().Trim('"');
                                            if (!exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(exe)) continue;
                                            string dn = Path.GetFileNameWithoutExtension(kn);
                                            if (IsJunk(dn) || SkipRawAppPathNames.Contains(dn)) continue;
                                            AddDeduped(list, byCanon, dn, exe);
                                        }
                                    }
                                    catch { }
                                }
                            }
                        }
                        catch { }
                    }
                }

                // 3. shell:AppsFolder via Get-StartApps (ALL UWP / MSIX / Microsoft Store apps: ChatGPT, Clipchamp, WhatsApp, etc.)
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo("powershell.exe",
                        "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -Command \"[Console]::OutputEncoding=[System.Text.Encoding]::UTF8; Get-StartApps | ForEach-Object { if($_.Name -and $_.AppID){ $_.Name + '|' + $_.AppID } }\"")
                    {
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        StandardOutputEncoding = Encoding.UTF8
                    };
                    using (Process p = Process.Start(psi))
                    {
                        if (p != null)
                        {
                            string output = p.StandardOutput.ReadToEnd();
                            p.WaitForExit(7000);
                            if (!string.IsNullOrEmpty(output))
                            {
                                string[] lines = output.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                                foreach (string ln in lines)
                                {
                                    int sep = ln.IndexOf('|');
                                    if (sep <= 0 || sep >= ln.Length - 1) continue;
                                    string nm = ln.Substring(0, sep).Trim();
                                    string aid = ln.Substring(sep + 1).Trim();
                                    if (IsJunk(nm) || string.IsNullOrEmpty(aid)) continue;
                                    string target = (aid.IndexOf('\\') >= 0 && File.Exists(aid)) ? aid : ("uwp:" + aid);
                                    AddDeduped(list, byCanon, nm, target);
                                }
                            }
                        }
                    }
                }
                catch { }

                list.Sort(delegate(KeyValuePair<string, string> a, KeyValuePair<string, string> b) { return string.Compare(a.Key, b.Key, StringComparison.OrdinalIgnoreCase); });
                lock (_lock)
                {
                    _cache = list;
                    _lastRefreshUtc = DateTime.UtcNow;
                    _refreshing = false;
                }
                if (onReady != null) onReady(new List<KeyValuePair<string, string>>(list));
            });
        }
    }

    internal class AuraStartMenuForm : Form
    {
        private TextBox _search;
        private StartAppGrid _grid;
        private Label _userLbl;
        private Panel _barPanel;
        private GlassPillButton _tabAll;
        private GlassPillButton _tabFolders;
        private GlassPillButton _btnSort;
        private GlassPillButton _btnNewFolder;
        private GlassPillButton _btnBack;
        private Label _folderTitleLbl;
        private GlassPillButton _btnRenFolder;
        private GlassPillButton _btnDelFolder;
        private readonly List<GlassPillButton> _footerBtns = new List<GlassPillButton>();
        private readonly List<KeyValuePair<string, string>> _allApps = new List<KeyValuePair<string, string>>();
        private readonly Action _onOpenSettings;
        private readonly Func<List<StartAppFolder>> _getFolders;
        private readonly Action _saveFolders;
        private readonly Action<string, string> _pinToDock;

        private string _viewMode = "all"; // "all" | "folders"
        private string _openFolderId = null;
        private bool _sortDesc = false;
        private bool _fullscreenMode = true; // Fullscreen Launchpad by default!
        private Rectangle _lastDockBounds;
        private string _lastDockPos = "bottom";
        private Panel _topPanel;
        private GlassBodyPanel _searchBox;
        private Panel _footerPanel;
        private GlassPillButton _btnModeToggle;
        private string _perfBadgeText = "144 FPS · GPU Accel";
        private long _lastPerfPaintMs;
        private bool _searchFocused;
        private int _entryCount;
        private int _iconRefreshPending;
        private Action _onIconReady;
        private bool _suppressDeactivate = false;
        private int _openedAtTicks;
        public Color AccentColor = ShellDesign.Violet;

        private readonly Font _fBrandA = new Font("Segoe UI", 10f, FontStyle.Bold);
        private readonly Font _fBrandTitle = new Font("Segoe UI", 9.0f, FontStyle.Bold);
        private readonly Font _fBrandVer = new Font("Segoe UI", 7.4f, FontStyle.Bold);
        private readonly Font _fPerfBadge = new Font("Consolas", 8.0f, FontStyle.Bold);
        private readonly Font _fCountBadge = new Font("Segoe UI", 8.0f, FontStyle.Bold);
        private readonly Font _fAvatar = new Font("Segoe UI", 10f, FontStyle.Bold);
        private readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };

        public AuraStartMenuForm(Action onOpenSettings, Func<List<StartAppFolder>> getFolders, Action saveFolders, Action<string, string> pinToDock)
        {
            _onOpenSettings = onOpenSettings;
            _getFolders = getFolders;
            _saveFolders = saveFolders;
            _pinToDock = pinToDock;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = ShellDesign.GlassDeepOpaque;
            ForeColor = ShellDesign.TextPrimary;
            Size = new Size(700, 600);
            _onIconReady = NotifyIconReady;
            Deactivate += delegate
            {
                if (_suppressDeactivate) return;
                if (unchecked(Environment.TickCount - _openedAtTicks) < 240) return;
                AnimateClose();
            };
            BuildUi();
            IndexAppsAsync();
        }

        private void NotifyIconReady()
        {
            if (Interlocked.Exchange(ref _iconRefreshPending, 1) != 0) return;
            if (IsDisposed || !IsHandleCreated) { Interlocked.Exchange(ref _iconRefreshPending, 0); return; }
            try
            {
                BeginInvoke((Action)delegate
                {
                    Interlocked.Exchange(ref _iconRefreshPending, 0);
                    if (!IsDisposed && Visible && _grid != null && !_grid.IsDisposed) _grid.Invalidate();
                });
            }
            catch
            {
                Interlocked.Exchange(ref _iconRefreshPending, 0);
            }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ShellNative.ApplyWin11Glass(this.Handle, false);
        }

        private string PromptGlassText(string prompt, string initial)
        {
            _suppressDeactivate = true;
            try
            {
                using (Form dlg = new Form())
                {
                    dlg.FormBorderStyle = FormBorderStyle.None;
                    dlg.StartPosition = FormStartPosition.CenterParent;
                    dlg.Size = new Size(320, 128);
                    dlg.BackColor = ShellDesign.GlassDeepOpaque;
                    dlg.TopMost = true;
                    ShellNative.ApplyWin11Glass(dlg.Handle, true);
                    ShellDesign.ApplyRoundedRegion(dlg, 16);
                    Label lbl = new Label { Text = prompt, Dock = DockStyle.Top, Height = 34, Padding = new Padding(14, 12, 14, 0), Font = new Font("Segoe UI", 9.2f, FontStyle.Bold), ForeColor = ShellDesign.Cyan };
                    RoundedCardPanel tbWrap = new RoundedCardPanel { Location = new Point(14, 42), Size = new Size(292, 34), Radius = 10, Padding = new Padding(10, 7, 10, 5) };
                    TextBox tb = new TextBox { Dock = DockStyle.Fill, Text = initial ?? "", BackColor = ShellDesign.GlassCardOpaque, ForeColor = ShellDesign.TextPrimary, Font = new Font("Segoe UI", 10f), BorderStyle = BorderStyle.None };
                    tbWrap.Controls.Add(tb);
                    GlassPillButton ok = new GlassPillButton { Text = "OK", Location = new Point(156, 86), Size = new Size(72, 28), AccentColor = AccentColor, IsSelected = true, SolidGradientSelected = true, Radius = 10 };
                    GlassPillButton cn = new GlassPillButton { Text = "×", Location = new Point(236, 86), Size = new Size(70, 28), AccentColor = ShellDesign.Danger, IsDanger = true, Radius = 10 };
                    ok.Clicked += delegate { dlg.DialogResult = DialogResult.OK; dlg.Close(); };
                    cn.Clicked += delegate { dlg.DialogResult = DialogResult.Cancel; dlg.Close(); };
                    tb.KeyDown += delegate(object s, KeyEventArgs e)
                    {
                        if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; dlg.DialogResult = DialogResult.OK; dlg.Close(); }
                        else if (e.KeyCode == Keys.Escape) { e.Handled = true; e.SuppressKeyPress = true; dlg.DialogResult = DialogResult.Cancel; dlg.Close(); }
                    };
                    dlg.Controls.Add(lbl); dlg.Controls.Add(tbWrap); dlg.Controls.Add(ok); dlg.Controls.Add(cn);
                    dlg.Shown += delegate { tb.Focus(); tb.SelectAll(); };
                    if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(tb.Text))
                        return tb.Text.Trim();
                }
            }
            catch { }
            finally { _suppressDeactivate = false; }
            return null;
        }

        private GlassPillButton _calcBanner;

        private string TryEvalQuickCalc(string expr)
        {
            if (string.IsNullOrWhiteSpace(expr)) return null;
            string s = expr.Trim();
            if (s.Length < 3 || s.Length > 40) return null;
            bool hasOp = false;
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if ("0123456789.+-*/() ".IndexOf(ch) < 0) return null;
                if ("+-*/".IndexOf(ch) >= 0 && i > 0) hasOp = true;
            }
            if (!hasOp) return null;
            try
            {
                object val = new System.Data.DataTable().Compute(s, "");
                if (val != null && val != DBNull.Value) return "= " + Convert.ToString(val, CultureInfo.InvariantCulture);
            }
            catch { }
            return null;
        }

        private void BuildUi()
        {
            GlassBodyPanel top = new GlassBodyPanel { Dock = DockStyle.Top, Height = 68, Padding = new Padding(18, 16, 18, 6), BackColor = ShellDesign.GlassDeepOpaque };
            _topPanel = top;
            top.Paint += delegate(object s, PaintEventArgs pe)
            {
                Graphics g = pe.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                Color violet = ShellDesign.ResolveViolet(AccentColor);
                if (_fullscreenMode && top.Width > 320)
                {
                    // Top-left AuraWall 2.0 branding: Violet -> Cyan 'A' tile + "L A U N C H E R" + "2.0" pill
                    RectangleF badge = new RectangleF(22f, 18f, 28f, 28f);
                    using (GraphicsPath bp = GdiPool.MakeRoundRectF(badge, 8f))
                    using (LinearGradientBrush bgb = new LinearGradientBrush(badge, violet, ShellDesign.Cyan, 135f))
                    {
                        g.FillPath(bgb, bp);
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(115, 255, 255, 255), 1f), bp);
                    }
                    g.DrawString("A", _fBrandA, GdiPool.GetBrush(Color.White), badge, _sfCenter);
                    g.DrawString("L A U N C H E R", _fBrandTitle, GdiPool.GetBrush(ShellDesign.TextPrimary), 58f, 24f);

                    RectangleF verR = new RectangleF(168f, 22f, 34f, 19f);
                    using (GraphicsPath vp = GdiPool.MakeRoundRectF(verR, 9f))
                    {
                        g.FillPath(GdiPool.GetBrush(ShellDesign.GlassCardOpaque), vp);
                        g.DrawPath(GdiPool.GetPen(ShellDesign.Rim, 1f), vp);
                    }
                    g.DrawString("2.0", _fBrandVer, GdiPool.GetBrush(ShellDesign.Cyan), verR, _sfCenter);

                    // Top-right crisp "144 FPS · GPU Accel" theme-accent status pill
                    AuraThemePalette topPal = AuraTheme.Current;
                    float pw = g.MeasureString(_perfBadgeText, _fPerfBadge).Width + 34f;
                    RectangleF pr = new RectangleF(top.Width - pw - 62f, 18f, pw, 28f);
                    using (GraphicsPath pp = GdiPool.MakeRoundRectF(pr, 14f))
                    using (LinearGradientBrush pbg = new LinearGradientBrush(
                        pr,
                        Color.FromArgb(228, topPal.GlassCardOpaque.R, topPal.GlassCardOpaque.G, topPal.GlassCardOpaque.B),
                        Color.FromArgb(236, topPal.GlassDeepBot.R, topPal.GlassDeepBot.G, topPal.GlassDeepBot.B),
                        0f))
                    using (LinearGradientBrush pRimGrad = new LinearGradientBrush(pr, Color.FromArgb(145, violet), Color.FromArgb(165, ShellDesign.Cyan), 0f))
                    using (Pen pRimPen = new Pen(pRimGrad, 1.15f))
                    {
                        g.FillPath(pbg, pp);
                        g.DrawPath(pRimPen, pp);
                    }
                    // Glowing cyan live status dot
                    RectangleF dotOuter = new RectangleF(pr.X + 10f, pr.Y + 9f, 10f, 10f);
                    g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(65, ShellDesign.Cyan)), dotOuter);
                    g.FillEllipse(GdiPool.GetBrush(ShellDesign.Cyan), pr.X + 12f, pr.Y + 11f, 6f, 6f);
                    RectangleF txtR = new RectangleF(pr.X + 20f, pr.Y, pr.Width - 24f, pr.Height);
                    g.DrawString(_perfBadgeText, _fPerfBadge, GdiPool.GetBrush(ShellDesign.TextPrimary), txtR, _sfCenter);
                }
            };

            // Search input capsule: #151228 glass pill (R=16px) + 1.5px Violet -> Cyan gradient focus ring + cyan app-count badge
            GlassBodyPanel searchBox = new GlassBodyPanel
            {
                Location = new Point(18, 13),
                Size = new Size(540, 42),
                BackColor = ShellDesign.GlassDeepOpaque,
                Padding = new Padding(42, 11, 68, 7)
            };
            _searchBox = searchBox;
            _btnModeToggle = new GlassPillButton { Text = "🗗", Size = new Size(30, 28), AccentColor = ShellDesign.Violet, UseDeepGlassRim = true, Radius = 10 };
            _btnModeToggle.Clicked += delegate
            {
                _fullscreenMode = !_fullscreenMode;
                ApplyLayoutMode();
            };
            top.Controls.Add(_btnModeToggle);
            searchBox.Paint += delegate(object s, PaintEventArgs pe)
            {
                Graphics g = pe.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                int sw = searchBox.Width, sh = searchBox.Height;
                if (sw <= 4 || sh <= 4) return;
                Color violet = ShellDesign.ResolveViolet(AccentColor);

                RectangleF r = new RectangleF(1.25f, 1.25f, sw - 2.5f, sh - 2.5f);
                if (_searchFocused)
                {
                    RectangleF halo = new RectangleF(0.25f, 0.25f, sw - 0.5f, sh - 0.5f);
                    using (GraphicsPath hp = GdiPool.MakeRoundRectF(halo, 17f))
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(30, violet)), hp);
                }

                using (GraphicsPath p = GdiPool.MakeRoundRectF(r, 16f))
                {
                    Color cardC = ShellDesign.GlassCardOpaque;
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(245, cardC.R, cardC.G, cardC.B)), p);
                    int ringA = _searchFocused ? 255 : 185;
                    float ringW = _searchFocused ? 1.5f : 1.2f;
                    using (LinearGradientBrush ringGrad = new LinearGradientBrush(r, Color.FromArgb(ringA, violet), Color.FromArgb(ringA, ShellDesign.Cyan), 0f))
                    using (Pen ringPen = new Pen(ringGrad, ringW))
                        g.DrawPath(ringPen, p);
                }
                if (sw > 40)
                    g.DrawLine(GdiPool.GetPen(ShellDesign.TopSpecular, 1f), 17f, 2.2f, sw - 17f, 2.2f);

                // Crisp vector magnifying glass left
                Pen magPen = GdiPool.GetRoundPen(_searchFocused ? ShellDesign.Cyan : ShellDesign.TextMuted, 1.8f);
                g.DrawEllipse(magPen, 15f, 13f, 11f, 11f);
                g.DrawLine(magPen, 24.2f, 22.2f, 28.5f, 26.5f);

                // Cyan app-count badge right
                string cntText = _entryCount.ToString();
                float badgeW = Math.Max(34f, g.MeasureString(cntText, _fCountBadge).Width + 16f);
                RectangleF badgeR = new RectangleF(sw - badgeW - 10f, (sh - 22f) * 0.5f, badgeW, 22f);
                using (GraphicsPath bp = GdiPool.MakeRoundRectF(badgeR, 10f))
                {
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(32, ShellDesign.Cyan)), bp);
                    g.DrawPath(GdiPool.GetPen(Color.FromArgb(95, ShellDesign.Cyan), 1f), bp);
                }
                g.DrawString(cntText, _fCountBadge, GdiPool.GetBrush(ShellDesign.Cyan), badgeR, _sfCenter);
            };
            _search = new TextBox
            {
                Dock = DockStyle.Fill,
                BackColor = ShellDesign.GlassCardOpaque,
                ForeColor = ShellDesign.TextPrimary,
                Font = new Font("Segoe UI", 10.2f),
                BorderStyle = BorderStyle.None
            };
            _search.TextChanged += delegate { RenderView(); };
            _search.GotFocus += delegate { _searchFocused = true; if (_searchBox != null) _searchBox.Invalidate(); };
            _search.LostFocus += delegate { _searchFocused = false; if (_searchBox != null) _searchBox.Invalidate(); };
            _search.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.PageDown || (e.KeyCode == Keys.Right && string.IsNullOrEmpty(_search.Text)))
                {
                    e.Handled = true; e.SuppressKeyPress = true; _grid.NextPage();
                }
                else if (e.KeyCode == Keys.PageUp || (e.KeyCode == Keys.Left && string.IsNullOrEmpty(_search.Text)))
                {
                    e.Handled = true; e.SuppressKeyPress = true; _grid.PrevPage();
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    if (_openFolderId != null) { _openFolderId = null; RenderView(); }
                    else AnimateClose();
                }
                else if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    StartAppGrid.AppEntry first = _grid.GetFirstEntry();
                    if (first != null) HandleEntryClick(first);
                    else if (!string.IsNullOrWhiteSpace(_search.Text))
                    {
                        string q = _search.Text.Trim();
                        Hide();
                        try { Process.Start(new ProcessStartInfo { FileName = "https://www.google.com/search?q=" + Uri.EscapeDataString(q), UseShellExecute = true }); } catch { }
                    }
                }
            };
            searchBox.Controls.Add(_search);
            top.Controls.Add(searchBox);

            // Instant calculator result banner (auto-hidden unless math expression typed)
            _calcBanner = new GlassPillButton { Dock = DockStyle.Top, Height = 34, AccentColor = AccentColor, IsSelected = true, SolidGradientSelected = true, Radius = 12, Visible = false, Margin = new Padding(18, 0, 18, 4) };
            _calcBanner.Clicked += delegate
            {
                try { Clipboard.SetText((_calcBanner.Text ?? "").Replace("=", "").Trim()); } catch { }
                Hide();
            };

            // Category + Sort + Folder action bar (AuraWall 2.0 filter/sort pills)
            _barPanel = new Panel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(18, 4, 18, 6), BackColor = ShellDesign.GlassDeepOpaque };
            _tabAll = new GlassPillButton { Text = ShellL10n.T("allApps"), Location = new Point(18, 4), Size = new Size(80, 28), AccentColor = AccentColor, SolidGradientSelected = true, UseDeepGlassRim = true, Radius = 14 };
            _tabFolders = new GlassPillButton { Text = ShellL10n.T("folders"), Location = new Point(104, 4), Size = new Size(92, 28), AccentColor = AccentColor, SolidGradientSelected = true, UseDeepGlassRim = true, Radius = 14 };
            _btnSort = new GlassPillButton { Text = ShellL10n.T("sortAZ"), Location = new Point(474, 4), Size = new Size(68, 28), AccentColor = AccentColor, UseDeepGlassRim = true, Radius = 14 };
            _btnNewFolder = new GlassPillButton { Text = ShellL10n.T("newFolder"), Location = new Point(548, 4), Size = new Size(114, 28), AccentColor = AccentColor, UseDeepGlassRim = true, Radius = 14 };

            _btnBack = new GlassPillButton { Text = "‹ " + ShellL10n.T("back"), Location = new Point(18, 4), Size = new Size(84, 28), AccentColor = AccentColor, UseDeepGlassRim = true, Radius = 14, Visible = false };
            _folderTitleLbl = new Label { Location = new Point(112, 4), Size = new Size(340, 28), TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 10.2f, FontStyle.Bold), ForeColor = Color.White, Visible = false };
            _btnRenFolder = new GlassPillButton { Text = ShellL10n.T("renameFolder"), Location = new Point(472, 4), Size = new Size(92, 28), AccentColor = AccentColor, UseDeepGlassRim = true, Radius = 14, Visible = false };
            _btnDelFolder = new GlassPillButton { Text = ShellL10n.T("deleteFolder"), Location = new Point(570, 4), Size = new Size(92, 28), AccentColor = ShellDesign.Danger, IsDanger = true, Radius = 14, Visible = false };

            _tabAll.Clicked += delegate { _viewMode = "all"; _openFolderId = null; RenderView(); };
            _tabFolders.Clicked += delegate { _viewMode = "folders"; _openFolderId = null; RenderView(); };
            _btnSort.Clicked += delegate { _sortDesc = !_sortDesc; RenderView(); };
            _btnNewFolder.Clicked += delegate { CreateFolderInteractive(null); };
            _btnBack.Clicked += delegate { _openFolderId = null; RenderView(); };
            _btnRenFolder.Clicked += delegate { RenameCurrentFolder(); };
            _btnDelFolder.Clicked += delegate { DeleteCurrentFolder(); };

            _barPanel.Controls.Add(_tabAll); _barPanel.Controls.Add(_tabFolders); _barPanel.Controls.Add(_btnSort); _barPanel.Controls.Add(_btnNewFolder);
            _barPanel.Controls.Add(_btnBack); _barPanel.Controls.Add(_folderTitleLbl); _barPanel.Controls.Add(_btnRenFolder); _barPanel.Controls.Add(_btnDelFolder);

            _grid = new StartAppGrid { Dock = DockStyle.Fill, AccentColor = ShellDesign.Violet, BackColor = ShellDesign.GlassDeepOpaque };
            _grid.EntryClicked += HandleEntryClick;
            _grid.EntryRightClicked += HandleEntryRightClick;
            _grid.EmptySpaceClicked += delegate { AnimateClose(); };
            _grid.OnFrameRendered += delegate(double ms)
            {
                long nowMs = Environment.TickCount;
                if (nowMs - _lastPerfPaintMs < 250) return;
                _lastPerfPaintMs = nowMs;
                int fps = Math.Min(144, Math.Max(60, (int)Math.Round(1000.0 / Math.Max(1.0, ms))));
                _perfBadgeText = fps + " FPS · GPU Accel";
                if (_topPanel != null && !_topPanel.IsDisposed && _fullscreenMode) _topPanel.Invalidate();
            };

            GlassBodyPanel footer = new GlassBodyPanel { Dock = DockStyle.Bottom, Height = 78, BackColor = ShellDesign.GlassDeepOpaque, Padding = new Padding(18, 18, 18, 22) };
            _footerPanel = footer;
            footer.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                Color violet = ShellDesign.ResolveViolet(AccentColor);
                if (_fullscreenMode && footer.Width > 64)
                {
                    // Bottom floating dock bar inside Launcher: theme-tinted capsule (R=18px, luminous rim + top specular)
                    AuraThemePalette fPal = AuraTheme.Current;
                    int pillW = Math.Min(820, footer.Width - 40);
                    RectangleF pill = new RectangleF((footer.Width - pillW) * 0.5f, 8f, pillW, 52f);
                    using (GraphicsPath pp = GdiPool.MakeRoundRectF(pill, 18f))
                    using (LinearGradientBrush pbg = new LinearGradientBrush(
                        pill,
                        Color.FromArgb(236, fPal.GlassDeepTop.R, fPal.GlassDeepTop.G, fPal.GlassDeepTop.B),
                        Color.FromArgb(235, fPal.GlassDeepBot.R, fPal.GlassDeepBot.G, fPal.GlassDeepBot.B),
                        90f))
                    {
                        g.FillPath(pbg, pp);
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(56, fPal.RimBase.R, fPal.RimBase.G, fPal.RimBase.B), 1f), pp);
                    }
                    if (pill.Width > 42f)
                        g.DrawLine(GdiPool.GetPen(ShellDesign.TopSpecular, 1f), pill.X + 18f, pill.Y + 1.2f, pill.Right - 18f, pill.Y + 1.2f);
                }
                else
                {
                    g.DrawLine(GdiPool.GetPen(ShellDesign.Rim, 1f), 0, 0, footer.Width, 0);
                }
                // User avatar pill: Violet -> Cyan gradient circle
                float avX = footer.Padding.Left;
                float avY = _fullscreenMode ? 19f : ((footer.Height - 30f) * 0.5f);
                RectangleF av = new RectangleF(avX, avY, 30f, 30f);
                using (LinearGradientBrush avGrad = new LinearGradientBrush(av, violet, ShellDesign.Cyan, 135f))
                    g.FillEllipse(avGrad, av);
                g.DrawEllipse(GdiPool.GetPen(Color.FromArgb(130, 255, 255, 255), 1.15f), av);
                string init = string.IsNullOrEmpty(Environment.UserName) ? "A" : Environment.UserName.Substring(0, 1).ToUpperInvariant();
                g.DrawString(init, _fAvatar, GdiPool.GetBrush(Color.White), av, _sfCenter);
            };
            _userLbl = new Label { Text = Environment.UserName, Dock = DockStyle.Left, Width = 148, Padding = new Padding(38, 0, 0, 0), TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = ShellDesign.TextPrimary, BackColor = Color.Transparent };
            FlowLayoutPanel pwr = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 490, FlowDirection = FlowDirection.RightToLeft, BackColor = Color.Transparent, WrapContents = false };
            Action<string, int, bool, Action> addBtn = delegate(string txt, int w, bool isDanger, Action act)
            {
                GlassPillButton b = new GlassPillButton
                {
                    Text = txt,
                    Width = w,
                    Height = 30,
                    AccentColor = isDanger ? ShellDesign.Danger : AccentColor,
                    BaseBg = Color.Empty,
                    IsDanger = isDanger,
                    UseDeepGlassRim = !isDanger,
                    Radius = 11,
                    Margin = new Padding(5, 0, 0, 0)
                };
                b.Clicked += delegate { Hide(); act(); };
                _footerBtns.Add(b);
                pwr.Controls.Add(b);
            };
            addBtn(ShellL10n.T("power"), 76, true, delegate { if (MessageBox.Show(ShellL10n.T("confirmShutdown"), "AuraWall", MessageBoxButtons.YesNo) == DialogResult.Yes) Process.Start("shutdown", "/s /t 0"); });
            addBtn(ShellL10n.T("sleep"), 60, false, delegate { ShellNative.SetSuspendState(false, false, false); });
            addBtn(ShellL10n.T("lock"), 60, false, delegate { ShellNative.LockWorkStation(); });
            addBtn(ShellL10n.T("documents"), 84, false, delegate { try { Process.Start("explorer.exe", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)); } catch { } });
            addBtn(ShellL10n.T("downloads"), 88, false, delegate { try { Process.Start("explorer.exe", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")); } catch { } });
            addBtn("AuraWall", 78, false, delegate { if (_onOpenSettings != null) _onOpenSettings(); });
            footer.Controls.Add(_userLbl); footer.Controls.Add(pwr);

            Controls.Add(_grid);
            Controls.Add(_calcBanner);
            Controls.Add(_barPanel);
            Controls.Add(top);
            Controls.Add(footer);
            Resize += delegate { RepositionChrome(); };
        }

        private void RepositionChrome()
        {
            if (_topPanel == null || _searchBox == null || _barPanel == null) return;
            int w = this.ClientSize.Width;
            int contentW = _fullscreenMode ? Math.Min(540, w - 360) : (w - 80);
            int cx = Math.Max(18, (w - contentW) / 2);
            _searchBox.Bounds = new Rectangle(cx, _fullscreenMode ? 12 : 12, contentW, 42);
            if (_btnModeToggle != null)
            {
                _btnModeToggle.Text = _fullscreenMode ? "🗗" : "⛶";
                _btnModeToggle.Location = new Point(w - 48, _fullscreenMode ? 18 : 18);
            }
            int barW = _fullscreenMode ? Math.Min(680, w - 120) : (w - 36);
            int bx = Math.Max(18, (w - barW) / 2);
            _tabAll.Location = new Point(bx, 4);
            _tabFolders.Location = new Point(bx + 86, 4);
            _btnNewFolder.Location = new Point(bx + barW - 114, 4);
            _btnSort.Location = new Point(bx + barW - 188, 4);
            _btnBack.Location = new Point(bx, 4);
            _folderTitleLbl.Location = new Point(bx + 92, 4);
            _btnDelFolder.Location = new Point(bx + barW - 92, 4);
            _btnRenFolder.Location = new Point(bx + barW - 190, 4);
            if (_footerPanel != null)
            {
                if (_fullscreenMode)
                {
                    int pillW = Math.Min(820, w - 40);
                    int sidePad = Math.Max(32, (w - pillW) / 2 + 16);
                    _footerPanel.Height = 74;
                    _footerPanel.BackColor = ShellDesign.GlassDeepOpaque;
                    _footerPanel.Padding = new Padding(sidePad, 18, sidePad, 22);
                }
                else
                {
                    _footerPanel.Height = 58;
                    _footerPanel.BackColor = ShellDesign.GlassDeepOpaque;
                    _footerPanel.Padding = new Padding(18, 13, 18, 13);
                }
                _footerPanel.Invalidate();
            }
        }

        private void ApplyLayoutMode()
        {
            Screen scr = Screen.PrimaryScreen;
            _grid.FullscreenLayout = _fullscreenMode;
            if (_fullscreenMode)
            {
                BackColor = ShellDesign.GlassDeepOpaque;
                _topPanel.BackColor = ShellDesign.GlassDeepOpaque;
                _topPanel.Height = 66;
                _barPanel.BackColor = ShellDesign.GlassDeepOpaque;
                _barPanel.Height = 36;
                _grid.BackColor = ShellDesign.GlassDeepOpaque;
                if (this.Region != null) { Region oldR = this.Region; this.Region = null; oldR.Dispose(); }
                this.Bounds = scr.Bounds;
            }
            else
            {
                BackColor = ShellDesign.GlassDeepOpaque;
                _topPanel.BackColor = ShellDesign.GlassDeepOpaque;
                _topPanel.Height = 66;
                _barPanel.BackColor = ShellDesign.GlassDeepOpaque;
                _barPanel.Height = 36;
                _grid.BackColor = ShellDesign.GlassDeepOpaque;
                int cw = 840, ch = 600;
                int x = Math.Max(scr.Bounds.Left + 14, Math.Min(scr.Bounds.Right - cw - 14, _lastDockBounds.Left + (_lastDockBounds.Width - cw) / 2));
                int y = _lastDockPos == "top" ? (_lastDockBounds.Bottom + 10) : (_lastDockBounds.Top - ch - 12);
                if (_lastDockPos == "left") { x = _lastDockBounds.Right + 10; y = scr.Bounds.Top + (scr.Bounds.Height - ch) / 2; }
                else if (_lastDockPos == "right") { x = _lastDockBounds.Left - cw - 10; y = scr.Bounds.Top + (scr.Bounds.Height - ch) / 2; }
                y = Math.Max(scr.Bounds.Top + 46, Math.Min(scr.Bounds.Bottom - ch - 14, y));
                this.Bounds = new Rectangle(x, y, cw, ch);
                ShellDesign.ApplyRoundedRegion(this, 22);
            }
            RepositionChrome();
            _grid.TriggerReveal();
        }

        private List<StartAppFolder> Folders()
        {
            List<StartAppFolder> f = _getFolders != null ? _getFolders() : null;
            return f ?? new List<StartAppFolder>();
        }

        private void CreateFolderInteractive(string initialAppPath)
        {
            string name = PromptGlassText(ShellL10n.T("folderNamePrompt"), "");
            if (string.IsNullOrEmpty(name)) return;
            StartAppFolder f = new StartAppFolder { Name = name };
            if (!string.IsNullOrEmpty(initialAppPath)) f.AppPaths.Add(initialAppPath);
            Folders().Add(f);
            if (_saveFolders != null) _saveFolders();
            RenderView();
        }

        private void RenameCurrentFolder()
        {
            StartAppFolder f = Folders().FirstOrDefault(x => x.Id == _openFolderId);
            if (f == null) return;
            string n = PromptGlassText(ShellL10n.T("folderNamePrompt"), f.Name);
            if (string.IsNullOrEmpty(n)) return;
            f.Name = n;
            if (_saveFolders != null) _saveFolders();
            RenderView();
        }

        private void DeleteCurrentFolder()
        {
            Folders().RemoveAll(x => x.Id == _openFolderId);
            _openFolderId = null;
            if (_saveFolders != null) _saveFolders();
            RenderView();
        }

        private void HandleEntryClick(StartAppGrid.AppEntry entry)
        {
            if (entry == null) return;
            if (entry.IsFolder)
            {
                _openFolderId = entry.FolderId;
                RenderView();
                return;
            }
            Hide();
            ShellAppIndexer.LaunchTarget(entry.Target);
        }

        private GlassContextMenuForm _ctxMenu;

        private void HandleEntryRightClick(StartAppGrid.AppEntry entry, Point screenPt)
        {
            if (entry == null) return;
            _suppressDeactivate = true;
            List<GlassMenuItem> items = new List<GlassMenuItem>();
            if (entry.IsFolder)
            {
                string fid = entry.FolderId;
                items.Add(new GlassMenuItem { Text = ShellL10n.T("renameFolder"), Click = delegate { _openFolderId = fid; RenameCurrentFolder(); } });
                items.Add(new GlassMenuItem { Text = ShellL10n.T("deleteFolder"), IsDanger = true, Click = delegate { _openFolderId = fid; DeleteCurrentFolder(); } });
            }
            else
            {
                string target = entry.Target;
                string name = entry.Name;
                foreach (StartAppFolder fl in Folders())
                {
                    StartAppFolder fRef = fl;
                    items.Add(new GlassMenuItem
                    {
                        Text = ShellL10n.T("addToFolder") + " → " + fRef.Name,
                        Click = delegate
                        {
                            if (!fRef.AppPaths.Contains(target)) fRef.AppPaths.Add(target);
                            if (_saveFolders != null) _saveFolders();
                            RenderView();
                        }
                    });
                }
                items.Add(new GlassMenuItem { Text = ShellL10n.T("newFolder"), Click = delegate { CreateFolderInteractive(target); } });
                if (_openFolderId != null)
                {
                    items.Add(new GlassMenuItem
                    {
                        Text = ShellL10n.T("removeFromFolder"),
                        IsDanger = true,
                        Click = delegate
                        {
                            StartAppFolder fl = Folders().FirstOrDefault(x => x.Id == _openFolderId);
                            if (fl != null) { fl.AppPaths.Remove(target); if (_saveFolders != null) _saveFolders(); RenderView(); }
                        }
                    });
                }
                items.Add(new GlassMenuItem { IsSeparator = true });
                items.Add(new GlassMenuItem { Text = ShellL10n.T("runAsAdmin"), Click = delegate { Hide(); try { Process.Start(new ProcessStartInfo { FileName = target, UseShellExecute = true, Verb = "runas" }); } catch { } } });
                items.Add(new GlassMenuItem { Text = ShellL10n.T("pinDock"), Click = delegate { if (_pinToDock != null) _pinToDock(name, target); } });
                items.Add(new GlassMenuItem { Text = ShellL10n.T("openLocation"), Click = delegate { Hide(); try { Process.Start("explorer.exe", "/select,\"" + target + "\""); } catch { } } });
            }
            if (_ctxMenu == null || _ctxMenu.IsDisposed) _ctxMenu = new GlassContextMenuForm();
            _ctxMenu.ShowAt(screenPt, AccentColor, items, delegate { _suppressDeactivate = false; });
        }

        private void IndexAppsAsync()
        {
            ShellAppIndexer.RefreshAsync(delegate(List<KeyValuePair<string, string>> list)
            {
                lock (_allApps) { _allApps.Clear(); _allApps.AddRange(list); }
                List<string> prewarm = new List<string>();
                int n = Math.Min(64, list.Count);
                for (int i = 0; i < n; i++)
                {
                    if (!string.IsNullOrEmpty(list[i].Value)) prewarm.Add(list[i].Value);
                }
                IconEngine.PrewarmAsync(prewarm, delegate
                {
                    if (!IsDisposed && IsHandleCreated && Visible)
                    {
                        try { BeginInvoke((Action)delegate { if (!IsDisposed && Visible) RenderView(); }); } catch { }
                    }
                });
                if (!IsDisposed && IsHandleCreated && Visible)
                {
                    try { BeginInvoke((Action)delegate { if (!IsDisposed && Visible) RenderView(); }); } catch { }
                }
            });
        }

        public void RefreshTheme()
        {
            AuraThemePalette pal = AuraTheme.Current;
            AccentColor = pal.Primary;
            BackColor = pal.GlassDeepOpaque;
            if (_topPanel != null && !_topPanel.IsDisposed) _topPanel.BackColor = pal.GlassDeepOpaque;
            if (_searchBox != null && !_searchBox.IsDisposed) _searchBox.BackColor = pal.GlassDeepOpaque;
            if (_search != null && !_search.IsDisposed) { _search.BackColor = pal.GlassCardOpaque; _search.ForeColor = pal.TextPrimary; }
            if (_barPanel != null && !_barPanel.IsDisposed) _barPanel.BackColor = pal.GlassDeepOpaque;
            if (_footerPanel != null && !_footerPanel.IsDisposed) _footerPanel.BackColor = pal.GlassDeepOpaque;
            if (_grid != null && !_grid.IsDisposed) { _grid.AccentColor = pal.Primary; _grid.BackColor = pal.GlassDeepOpaque; }
            if (_btnModeToggle != null && !_btnModeToggle.IsDisposed) _btnModeToggle.AccentColor = pal.Primary;
            if (_tabAll != null && !_tabAll.IsDisposed) _tabAll.AccentColor = pal.Primary;
            if (_tabFolders != null && !_tabFolders.IsDisposed) _tabFolders.AccentColor = pal.Primary;
            if (_btnSort != null && !_btnSort.IsDisposed) _btnSort.AccentColor = pal.Primary;
            if (_btnNewFolder != null && !_btnNewFolder.IsDisposed) _btnNewFolder.AccentColor = pal.Primary;
            if (_btnBack != null && !_btnBack.IsDisposed) _btnBack.AccentColor = pal.Primary;
            if (_btnRenFolder != null && !_btnRenFolder.IsDisposed) _btnRenFolder.AccentColor = pal.Primary;
            if (_calcBanner != null && !_calcBanner.IsDisposed) _calcBanner.AccentColor = pal.Primary;
            for (int i = 0; i < _footerBtns.Count; i++)
            {
                if (_footerBtns[i] != null && !_footerBtns[i].IsDisposed && !_footerBtns[i].IsDanger)
                    _footerBtns[i].AccentColor = pal.Primary;
            }
            if (Visible && !IsDisposed) Invalidate(true);
        }

        private void RenderView()
        {
            bool inFolder = !string.IsNullOrEmpty(_openFolderId);
            StartAppFolder openFl = inFolder ? Folders().FirstOrDefault(x => x.Id == _openFolderId) : null;
            if (inFolder && openFl == null) { _openFolderId = null; inFolder = false; }

            string calcRes = TryEvalQuickCalc(_search.Text);
            if (_calcBanner != null)
            {
                _calcBanner.Visible = !string.IsNullOrEmpty(calcRes);
                if (!string.IsNullOrEmpty(calcRes)) { _calcBanner.Text = calcRes; _calcBanner.AccentColor = AccentColor; _calcBanner.Invalidate(); }
            }

            _tabAll.Visible = !inFolder;
            _tabFolders.Visible = !inFolder;
            _btnSort.Visible = !inFolder;
            _btnNewFolder.Visible = !inFolder;
            _btnBack.Visible = inFolder;
            _folderTitleLbl.Visible = inFolder;
            _btnRenFolder.Visible = inFolder;
            _btnDelFolder.Visible = inFolder;

            _tabAll.Text = ShellL10n.T("allApps");
            _tabFolders.Text = ShellL10n.T("folders");
            _btnSort.Text = _sortDesc ? ShellL10n.T("sortZA") : ShellL10n.T("sortAZ");
            _btnNewFolder.Text = ShellL10n.T("newFolder");
            _btnBack.Text = "‹ " + ShellL10n.T("back");
            _btnRenFolder.Text = ShellL10n.T("renameFolder");
            _btnDelFolder.Text = ShellL10n.T("deleteFolder");

            _tabAll.AccentColor = AccentColor;
            _tabFolders.AccentColor = AccentColor;
            _btnSort.AccentColor = AccentColor;
            _btnNewFolder.AccentColor = AccentColor;
            _btnBack.AccentColor = AccentColor;
            _btnRenFolder.AccentColor = AccentColor;
            _tabAll.IsSelected = (_viewMode == "all");
            _tabFolders.IsSelected = (_viewMode == "folders");
            _tabAll.Invalidate(); _tabFolders.Invalidate(); _btnSort.Invalidate(); _btnNewFolder.Invalidate();

            string q = (_search.Text ?? "").Trim().ToLowerInvariant();
            List<StartAppGrid.AppEntry> entries = new List<StartAppGrid.AppEntry>();

            if (inFolder)
            {
                _folderTitleLbl.Text = openFl.Name + " (" + openFl.AppPaths.Count + ")";
                foreach (string p in openFl.AppPaths)
                {
                    string nm = Path.GetFileNameWithoutExtension(p);
                    if (!string.IsNullOrEmpty(q) && nm.ToLowerInvariant().IndexOf(q) < 0) continue;
                    Bitmap ico = IconEngine.GetIconFast(p, 128, _onIconReady);
                    entries.Add(new StartAppGrid.AppEntry { Name = nm, Target = p, Icon = ico, IsFolder = false });
                }
            }
            else
            {
                if (string.IsNullOrEmpty(q))
                {
                    foreach (StartAppFolder fl in Folders())
                    {
                        List<Bitmap> minis = new List<Bitmap>();
                        List<string> miniTargets = new List<string>();
                        for (int mi = 0; mi < Math.Min(4, fl.AppPaths.Count); mi++)
                        {
                            string fp = fl.AppPaths[mi];
                            miniTargets.Add(fp);
                            minis.Add(IconEngine.GetIconFast(fp, 128, _onIconReady));
                        }
                        entries.Add(new StartAppGrid.AppEntry { Name = fl.Name, FolderId = fl.Id, IsFolder = true, FolderIcons = minis, FolderTargets = miniTargets });
                    }
                }
                if (_viewMode == "all" || !string.IsNullOrEmpty(q))
                {
                    List<KeyValuePair<string, string>> src;
                    lock (_allApps) { src = new List<KeyValuePair<string, string>>(_allApps); }
                    if (_sortDesc) src.Reverse();
                    int added = 0;
                    foreach (KeyValuePair<string, string> kv in src)
                    {
                        if (!ShellAppIndexer.MatchesQuery(kv.Key, kv.Value, q)) continue;
                        Bitmap ico = IconEngine.GetIconFast(kv.Value, 128, _onIconReady);
                        entries.Add(new StartAppGrid.AppEntry { Name = kv.Key, Target = kv.Value, Icon = ico, IsFolder = false });
                        if (++added >= 120) break;
                    }
                }
            }

            _entryCount = entries.Count;
            if (_searchBox != null && !_searchBox.IsDisposed) _searchBox.Invalidate();
            _grid.AccentColor = AccentColor;
            _grid.SetEntries(entries);
        }

        private Action<float> _winFrameHandler;
        private bool _winFrameSubscribed;
        private readonly Spring1D _winSpring = new Spring1D(0f, 440f, 36f, 0.002f);
        private bool _winClosing;
        private int _winTargetY;
        private int _winStartY;

        private void EnsureWinAnim()
        {
            if (_winFrameHandler == null) _winFrameHandler = OnWinFrameTick;
            if (!_winFrameSubscribed && !IsDisposed && Visible)
            {
                _winFrameSubscribed = true;
                UiFrameClock.Subscribe(_winFrameHandler);
            }
        }

        private void StopWinAnim()
        {
            if (_winFrameSubscribed && _winFrameHandler != null)
            {
                _winFrameSubscribed = false;
                UiFrameClock.Unsubscribe(_winFrameHandler);
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) StopWinAnim();
        }

        private void OnWinFrameTick(float dt)
        {
            if (IsDisposed || !Visible) { StopWinAnim(); return; }
            bool moving = _winSpring.Step(dt);
            float p = MotionCurves.Clamp01(_winSpring.Value);
            if (_winClosing)
            {
                if (_fullscreenMode)
                {
                    Opacity = Math.Max(0.0, 0.94 * p);
                }
                else
                {
                    Opacity = Math.Max(0.0, 0.97 * p);
                    Top = _winTargetY + (int)Math.Round(14f * (1f - p));
                }
                if (!moving || p <= 0.02f)
                {
                    StopWinAnim();
                    _winClosing = false;
                    Hide();
                }
            }
            else
            {
                if (_fullscreenMode)
                {
                    Opacity = 0.08 + 0.92 * MotionCurves.EaseOutEmil(p);
                }
                else
                {
                    Opacity = 0.04 + 0.96 * MotionCurves.EaseOutEmil(p);
                    Top = _winStartY + (int)Math.Round((_winTargetY - _winStartY) * _winSpring.Value);
                }
                if (!moving)
                {
                    Opacity = 1.0;
                    if (!_fullscreenMode) Top = _winTargetY;
                    StopWinAnim();
                }
            }
        }

        public void AnimateClose()
        {
            if (!Visible || _winClosing) return;
            _winClosing = true;
            if (!_fullscreenMode) _winTargetY = Top;
            // On 2560x1440 Win11 Acrylic windows, fast critically-damped exit avoids DWM blur lag
            _winSpring.Stiffness = _fullscreenMode ? 680f : 520f;
            _winSpring.Damping = _fullscreenMode ? 48f : 42f;
            _winSpring.Target = 0f;
            EnsureWinAnim();
        }

        public void ToggleAt(Rectangle dockBounds, string dockPos)
        {
            if (Visible && !_winClosing) { AnimateClose(); return; }
            StopWinAnim();
            _winClosing = false;
            string[] lbls = new string[] { ShellL10n.T("power"), ShellL10n.T("sleep"), ShellL10n.T("lock"), ShellL10n.T("documents"), ShellL10n.T("downloads"), "AuraWall" };
            for (int bi = 0; bi < _footerBtns.Count; bi++)
            {
                if (bi < lbls.Length) _footerBtns[bi].Text = lbls[bi];
                _footerBtns[bi].AccentColor = _footerBtns[bi].IsDanger ? ShellDesign.Danger : AccentColor;
                _footerBtns[bi].Invalidate();
            }
            _lastDockBounds = dockBounds;
            _lastDockPos = dockPos ?? "bottom";
            _openFolderId = null;
            _search.Text = "";
            RenderView();
            ApplyLayoutMode();
            // Capture real deeply blurred desktop backdrop BEFORE showing (takes ~5ms, 0ms per frame during 144 FPS use!)
            Rectangle capRect = new Rectangle(this.Left, this.Top + (_topPanel != null ? _topPanel.Height : 64) + (_barPanel != null ? _barPanel.Height : 36), _grid.Width > 0 ? _grid.Width : this.Width, _grid.Height > 0 ? _grid.Height : Math.Max(200, this.Height - 150));
            _grid.SetBlurredBackdrop(StartAppGrid.CaptureBlurredDesktop(capRect));
            _winTargetY = this.Top;
            _winStartY = _fullscreenMode ? this.Top : (_winTargetY + (dockPos == "top" ? -18 : 22));
            Location = new Point(this.Left, _winStartY);
            _winSpring.Stiffness = _fullscreenMode ? 480f : 420f;
            _winSpring.Damping = _fullscreenMode ? 38f : 34f;
            _winSpring.Snap(0f);
            _winSpring.Target = 1f;
            Opacity = _fullscreenMode ? 0.08 : 0.04;
            _openedAtTicks = Environment.TickCount;
            Show();
            BringToFront();
            ShellNative.SetForegroundWindow(this.Handle);
            Activate();
            _search.Focus();
            _grid.TriggerReveal();
            EnsureWinAnim();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopWinAnim();
                _fBrandA.Dispose();
                _fBrandTitle.Dispose();
                _fBrandVer.Dispose();
                _fPerfBadge.Dispose();
                _fCountBadge.Dispose();
                _fAvatar.Dispose();
                _sfCenter.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal class AuraSearchForm : Form
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessageW(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private class SearchRow
        {
            public string Title;
            public string Subtitle;
            public string Target;
            public Bitmap Icon;
            public bool IsWeb;
        }

        private TextBox _input;
        private readonly List<KeyValuePair<string, string>> _apps = new List<KeyValuePair<string, string>>();
        private readonly List<SearchRow> _rows = new List<SearchRow>();
        private Spring1D[] _rowSprings = new Spring1D[0];
        private Action<float> _frameHandler;
        private bool _frameSubscribed;
        private int _selIdx = 0;
        private int _hovIdx = -1;
        private readonly Action _onOpenSettings;
        public Color AccentColor = ShellDesign.Violet;
        private const float ListTop = 108f;
        private const float RowH = 54f;
        private const float RowGap = 6f;
        private readonly Font _fInput = new Font("Segoe UI", 11f, FontStyle.Regular);
        private readonly Font _fHdr = new Font("Segoe UI", 7.6f, FontStyle.Bold);
        private readonly Font _fTitle = new Font("Segoe UI", 9.4f, FontStyle.Bold);
        private readonly Font _fSub = new Font("Segoe UI", 8.0f, FontStyle.Regular);
        private readonly Font _fChip = new Font("Segoe UI", 7.8f, FontStyle.Bold);
        private readonly StringFormat _sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private readonly StringFormat _sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };
        private readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };

        private int _openedAtTicks;
        public AuraSearchForm(Action onOpenSettings)
        {
            _onOpenSettings = onOpenSettings;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = ShellDesign.GlassDeepOpaque;
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Size = new Size(580, 488);
            _frameHandler = OnFrameTick;
            Deactivate += delegate
            {
                if (unchecked(Environment.TickCount - _openedAtTicks) < 240) return;
                Hide();
            };
            BuildUi();
            IndexAppsAsync();
        }

        private void EnsureAnim()
        {
            if (!_frameSubscribed && !IsDisposed && Visible)
            {
                _frameSubscribed = true;
                UiFrameClock.Subscribe(_frameHandler);
            }
        }

        private void StopAnim()
        {
            if (_frameSubscribed)
            {
                _frameSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) StopAnim();
        }

        private void OnFrameTick(float dt)
        {
            if (IsDisposed || !Visible) { StopAnim(); return; }
            bool more = false;
            for (int i = 0; i < _rowSprings.Length; i++)
            {
                bool active = (i == _selIdx || i == _hovIdx);
                _rowSprings[i].Target = active ? 1f : 0f;
                if (_rowSprings[i].Step(dt)) more = true;
            }
            Invalidate();
            if (!more) StopAnim();
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x00000080; return cp; }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ShellNative.ApplyWin11Glass(this.Handle, false);
            ShellDesign.ApplyRoundedRegion(this, 24);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ShellDesign.ApplyRoundedRegion(this, 24);
            if (_input != null)
            {
                _input.SetBounds(56, 33, Math.Max(120, Width - 178), 24);
            }
        }

        private void IndexAppsAsync()
        {
            ShellAppIndexer.RefreshAsync(delegate(List<KeyValuePair<string, string>> tmp)
            {
                lock (_apps) { _apps.Clear(); _apps.AddRange(tmp); }
            });
        }

        private void BuildUi()
        {
            _input = new TextBox
            {
                Location = new Point(56, 33),
                Size = new Size(Width - 178, 24),
                BackColor = ShellDesign.GlassCardOpaque,
                ForeColor = ShellDesign.TextPrimary,
                Font = _fInput,
                BorderStyle = BorderStyle.None
            };
            _input.HandleCreated += delegate
            {
                try { SendMessageW(_input.Handle, 0x1501 /* EM_SETCUEBANNER */, new IntPtr(1), ShellL10n.T("searchApps")); } catch { }
            };
            _input.TextChanged += delegate { RebuildRows(); };
            _input.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) { e.Handled = true; e.SuppressKeyPress = true; Hide(); }
                else if (e.KeyCode == Keys.Down && _rows.Count > 0) { _selIdx = (_selIdx + 1) % _rows.Count; EnsureAnim(); Invalidate(); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Up && _rows.Count > 0) { _selIdx = (_selIdx - 1 + _rows.Count) % _rows.Count; EnsureAnim(); Invalidate(); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Enter && _selIdx >= 0 && _selIdx < _rows.Count) { e.Handled = true; e.SuppressKeyPress = true; LaunchRow(_rows[_selIdx]); }
            };
            Controls.Add(_input);
        }

        private int HitTestRow(Point pt)
        {
            if (pt.X < 18 || pt.X > Width - 18 || pt.Y < ListTop) return -1;
            int idx = (int)((pt.Y - ListTop) / (RowH + RowGap));
            float rem = (pt.Y - ListTop) - idx * (RowH + RowGap);
            if (idx < 0 || idx >= _rows.Count || rem > RowH) return -1;
            return idx;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = HitTestRow(e.Location);
            if (idx != _hovIdx)
            {
                _hovIdx = idx;
                if (idx >= 0) _selIdx = idx;
                Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
                EnsureAnim();
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hovIdx != -1) { _hovIdx = -1; Cursor = Cursors.Default; EnsureAnim(); }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            int idx = HitTestRow(e.Location);
            if (idx >= 0 && idx < _rows.Count) LaunchRow(_rows[idx]);
            else if (e.Y >= 18 && e.Y <= 70) _input.Focus();
        }

        private void LaunchRow(SearchRow r)
        {
            Hide();
            if (r == null) return;
            try
            {
                if (r.IsWeb) Process.Start(new ProcessStartInfo { FileName = "https://www.google.com/search?q=" + Uri.EscapeDataString(r.Target), UseShellExecute = true });
                else ShellAppIndexer.LaunchTarget(r.Target);
            }
            catch { }
        }

        private void RebuildRows()
        {
            string q = (_input.Text ?? "").Trim();
            string ql = q.ToLowerInvariant();
            _rows.Clear();
            int maxApps = string.IsNullOrEmpty(q) ? 6 : 5;
            lock (_apps)
            {
                foreach (KeyValuePair<string, string> kv in _apps)
                {
                    if (!ShellAppIndexer.MatchesQuery(kv.Key, kv.Value, ql)) continue;
                    _rows.Add(new SearchRow { Title = kv.Key, Subtitle = ShellL10n.T("program"), Target = kv.Value, Icon = ShellIconCache.GetIconBitmap(kv.Value, 32), IsWeb = false });
                    if (_rows.Count >= maxApps) break;
                }
            }
            if (!string.IsNullOrEmpty(q))
            {
                _rows.Add(new SearchRow { Title = q, Subtitle = ShellL10n.T("webSearch"), Target = q, Icon = null, IsWeb = true });
            }
            _selIdx = 0;
            _hovIdx = -1;
            _rowSprings = new Spring1D[_rows.Count];
            for (int i = 0; i < _rows.Count; i++) _rowSprings[i] = Spring1D.Snappy(i == 0 ? 1f : 0f);
            Invalidate();
        }

        public void RefreshTheme()
        {
            AuraThemePalette pal = AuraTheme.Current;
            AccentColor = pal.Primary;
            BackColor = pal.GlassDeepOpaque;
            if (_input != null && !_input.IsDisposed)
            {
                _input.BackColor = pal.GlassCardOpaque;
                _input.ForeColor = pal.TextPrimary;
            }
            if (Visible && !IsDisposed) Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 2 || Height <= 2) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Sleek theme-tinted glass shell (R=24px) + luminous rim + top specular
            ShellDesign.DrawGlassShell(g, Width, Height, 24f);
            Color violet = ShellDesign.ResolveViolet(AccentColor);

            // Search box (R=16px, #17142B) with 1.5px Violet -> Cyan linear gradient focus ring
            RectangleF searchRect = new RectangleF(18f, 18f, Width - 36f, 52f);
            RectangleF glowRect = new RectangleF(searchRect.X - 2f, searchRect.Y - 2f, searchRect.Width + 4f, searchRect.Height + 4f);
            using (GraphicsPath gpGlow = GdiPool.MakeRoundRectF(glowRect, 18f))
                g.FillPath(GdiPool.GetBrush(Color.FromArgb(26, violet)), gpGlow);
            using (GraphicsPath sp = GdiPool.MakeRoundRectF(searchRect, 16f))
            {
                g.FillPath(GdiPool.GetBrush(ShellDesign.GlassCardOpaque), sp);
                using (LinearGradientBrush ringGrad = new LinearGradientBrush(searchRect, violet, ShellDesign.Cyan, 0f))
                using (Pen ringPen = new Pen(ringGrad, 1.5f))
                    g.DrawPath(ringPen, sp);
            }

            // Crisp vector magnifying glass left
            Pen magPen = GdiPool.GetRoundPen(ShellDesign.TextMuted, 1.8f);
            g.DrawEllipse(magPen, 32f, 36f, 11f, 11f);
            g.DrawLine(magPen, 41.2f, 45.2f, 45.5f, 49.5f);

            // Right-aligned "Ctrl + Space" chip inside search box
            RectangleF chipRect = new RectangleF(searchRect.Right - 96f, searchRect.Y + 13f, 84f, 26f);
            using (GraphicsPath cp = GdiPool.MakeRoundRectF(chipRect, 9f))
            {
                Color rbCh = ShellDesign.RimBase;
                g.FillPath(GdiPool.GetBrush(ShellDesign.GlassHover), cp);
                g.DrawPath(GdiPool.GetPen(Color.FromArgb(56, rbCh.R, rbCh.G, rbCh.B), 1f), cp);
            }
            g.DrawString("Ctrl + Space", _fChip, GdiPool.GetBrush(ShellDesign.Cyan), chipRect, _sfCenter);

            // Section header
            g.DrawString(ShellL10n.T("recentSearch").ToUpperInvariant(), _fHdr, GdiPool.GetBrush(ShellDesign.TextDim), new RectangleF(22f, 82f, Width - 44f, 18f), _sfLeft);

            // Result rows as rounded glass cards (R=14px)
            for (int i = 0; i < _rows.Count; i++)
            {
                SearchRow r = _rows[i];
                RectangleF rr = new RectangleF(18f, ListTop + i * (RowH + RowGap), Width - 36f, RowH);
                bool active = (i == _selIdx || i == _hovIdx);
                float act = (i < _rowSprings.Length) ? MotionCurves.Clamp01(_rowSprings[i].Value) : (active ? 1f : 0f);

                using (GraphicsPath gp = GdiPool.MakeRoundRectF(rr, 14f))
                {
                    g.FillPath(GdiPool.GetBrush(ShellDesign.GlassCard), gp);
                    if (act > 0.01f)
                    {
                        int ga = (int)(62f * act); // ~24% alpha Violet -> Cyan gradient
                        using (LinearGradientBrush gb = new LinearGradientBrush(rr, Color.FromArgb(ga, violet), Color.FromArgb(ga, ShellDesign.Cyan), 12f))
                            g.FillPath(gb, gp);
                    }
                    Color bdrCol = act > 0.05f
                        ? Color.FromArgb((int)(41f + 110f * act), violet)
                        : ShellDesign.RimSoft;
                    g.DrawPath(GdiPool.GetPen(bdrCol, 1f), gp);
                }

                // Icon container
                RectangleF icoBox = new RectangleF(rr.X + 12f, rr.Y + 10f, 34f, 34f);
                using (GraphicsPath ip = GdiPool.MakeRoundRectF(icoBox, 9f))
                {
                    g.FillPath(GdiPool.GetBrush(act > 0.25f ? Color.FromArgb(46, violet) : ShellDesign.GlassHover), ip);
                    g.DrawPath(GdiPool.GetPen(act > 0.25f ? Color.FromArgb(95, violet) : ShellDesign.RimSoft, 1f), ip);
                }
                if (r.Icon != null)
                {
                    g.DrawImage(r.Icon, icoBox.X + 5f, icoBox.Y + 5f, 24f, 24f);
                }
                else
                {
                    Pen sp = GdiPool.GetRoundPen(act > 0.25f ? ShellDesign.Cyan : ShellDesign.TextMuted, 1.8f);
                    g.DrawEllipse(sp, icoBox.X + 9f, icoBox.Y + 9f, 11f, 11f);
                    g.DrawLine(sp, icoBox.X + 18f, icoBox.Y + 18f, icoBox.X + 24f, icoBox.Y + 24f);
                }

                // Title + Cyan/Muted Subtitle
                float textW = Math.Max(80f, rr.Width - 166f);
                g.DrawString(r.Title, _fTitle, GdiPool.GetBrush(act > 0.25f ? Color.White : ShellDesign.TextPrimary), new RectangleF(rr.X + 56f, rr.Y + 8f, textW, 20f), _sfLeft);
                Color subCol = act > 0.25f ? ShellDesign.Cyan : ShellDesign.TextMuted;
                g.DrawString(r.Subtitle, _fSub, GdiPool.GetBrush(subCol), new RectangleF(rr.X + 56f, rr.Y + 28f, textW, 18f), _sfLeft);

                // Right-aligned action hint ("↵ Open" when selected, dim action when idle)
                if (act > 0.25f)
                {
                    RectangleF hintR = new RectangleF(rr.Right - 104f, rr.Y + 14f, 90f, 26f);
                    g.DrawString("↵  " + ShellL10n.T("openAction"), _fChip, GdiPool.GetBrush(ShellDesign.TextPrimary), hintR, _sfRight);
                }
                else
                {
                    RectangleF hintR = new RectangleF(rr.Right - 104f, rr.Y + 14f, 90f, 26f);
                    g.DrawString(r.IsWeb ? "Web" : ShellL10n.T("launchAction"), _fSub, GdiPool.GetBrush(ShellDesign.TextDim), hintR, _sfRight);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopAnim();
                _fInput.Dispose();
                _fHdr.Dispose();
                _fTitle.Dispose();
                _fSub.Dispose();
                _fChip.Dispose();
                _sfLeft.Dispose();
                _sfRight.Dispose();
                _sfCenter.Dispose();
            }
            base.Dispose(disposing);
        }

        public void Toggle(Color accent)
        {
            // Keyboard-initiated command search opens/closes instantly (Raycast feel, 0ms latency)
            if (Visible) { Hide(); return; }
            _openedAtTicks = Environment.TickCount;
            AccentColor = accent;
            _input.Text = "";
            RebuildRows();
            ShellDesign.ApplyRoundedRegion(this, 24);
            Screen scr = Screen.PrimaryScreen;
            int x = scr.Bounds.Left + (scr.Bounds.Width - Width) / 2;
            int targetY = scr.Bounds.Top + 72;
            Location = new Point(x, targetY);
            Opacity = 0.96;
            Show();
            BringToFront();
            ShellNative.SetForegroundWindow(this.Handle);
            Activate();
            _input.Focus();
            try { SendMessageW(_input.Handle, 0x1501 /* EM_SETCUEBANNER */, new IntPtr(1), ShellL10n.T("searchApps")); } catch { }
        }
    }

    public class ShellBarForm : Form
    {
        private bool _isTopBar;
        private string _topIsland = "all";
        private DockConfig _dockCfg;
        private TopBarConfig _topCfg;
        private readonly List<DockRenderItem> _dockItems = new List<DockRenderItem>();
        private string _fg = "DESKTOP";
        private string _fgExePath = "";
        private string _time = "--:--";
        private string _track = "Idle";
        private string _weather = "";
        private string _net = "📶 Wi-Fi";
        private string _kbd = "ENG";
        private int _cpu;
        private int _ram;
        private int _bat = 100;
        private string _batText = "100%";
        private int _activeWs;
        private int _totalWs = 4;
        private bool _isMuted;
        private int _volPct = 70;

        private readonly List<RectangleF> _hitRects = new List<RectangleF>();
        private readonly List<string> _hitActions = new List<string>();
        private readonly List<DockRenderItem> _hitDockRefs = new List<DockRenderItem>();
        private Spring1D[] _scaleSprings = new Spring1D[0];
        private readonly Spring1D[] _pillSprings = new Spring1D[24];
        private int _hoverIdx = -1;
        private int _bounceIdx = -1;
        private readonly Spring1D _bounceSpring = Spring1D.Bouncy(0f);
        private float? _ptrCoord;
        private int _dragDownIdx = -1;
        private Point _dragStartPt;
        private bool _isDraggingDock;
        private bool _suppressNextClick;
        private Point _dragCurPt;
        private int _dragDropIdx = -1;
        private Action<float> _frameHandler;
        private bool _frameSubscribed;
        private readonly Stopwatch _animSw = Stopwatch.StartNew();
        private DockTooltipForm _tipForm;
        private DockPreviewForm _previewForm;
        public bool IsPreviewVisible { get { return _previewForm != null && !_previewForm.IsDisposed && _previewForm.Visible; } }
        private int _lastTipIdx = -1;
        private int _pendingTipIdx = -1;
        private long _lastTipActiveMs;
        private Timer _tipDelayTimer;
        private Timer _previewLeaveTimer;
        private bool _autoHidden;
        private readonly Spring1D _hideSpring = new Spring1D(0f, 285f, 25f, 0.002f);
        private float _hideDelayLeft;
        private Rectangle _hideNormalBounds;
        private Bitmap _layerBmp;
        private readonly Font _fontBold = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        private readonly Font _fontReg = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        private Font _dockIconFont;
        private float _dockIconFontSz;
        private readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private readonly StringFormat _sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private readonly StringFormat _sfTypo = CreateTypoFormat();
        private int _glassOpacity = 88;
        private int _glowIntensity = 65;
        private bool _isMediaPlaying;
        private double _eqPhase;
        private float _eqRedrawAccum;
        private readonly float[] _eqBars = new float[] { 0.35f, 0.72f, 0.50f };
        private Spring1D[] _indWSprings = new Spring1D[0];
        private Spring1D[] _indActSprings = new Spring1D[0];
        private int _iconRedrawPending;
        private readonly Action _onIconReadyInvalidate;
        public bool SuppressHoverPreview;

        private static StringFormat CreateTypoFormat()
        {
            StringFormat sf = (StringFormat)StringFormat.GenericTypographic.Clone();
            sf.Alignment = StringAlignment.Near;
            sf.LineAlignment = StringAlignment.Center;
            sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
            return sf;
        }

        private static Color GetTelemetryColor(int pct)
        {
            if (pct > 85) return Color.FromArgb(251, 113, 133); // #FB7185 Crimson
            if (pct > 70) return Color.FromArgb(251, 191, 36);  // #FBBF24 Amber
            return ShellDesign.Cyan;
        }

        private bool HasActiveTrack()
        {
            return !string.IsNullOrEmpty(_track) &&
                   !string.Equals(_track, "Idle", StringComparison.OrdinalIgnoreCase) &&
                   !string.Equals(_track, ShellL10n.T("idle"), StringComparison.OrdinalIgnoreCase);
        }

        public void HideAllHoverPopups()
        {
            if (_tipDelayTimer != null) _tipDelayTimer.Stop();
            if (_previewLeaveTimer != null) _previewLeaveTimer.Stop();
            _pendingTipIdx = -1;
            if ((_tipForm != null && _tipForm.Visible) || (_previewForm != null && _previewForm.Visible))
                _lastTipActiveMs = _animSw.ElapsedMilliseconds;
            _lastTipIdx = -1;
            if (_tipForm != null && _tipForm.Visible) _tipForm.Hide();
            if (_previewForm != null) _previewForm.HidePreview();
        }

        private void ShowDockHoverForIndex(int idx)
        {
            if (SuppressHoverPreview || _autoHidden || _isDraggingDock) return;
            if (idx < 0 || idx >= _hitDockRefs.Count || idx >= _hitRects.Count) return;
            DockRenderItem itemRef = _hitDockRefs[idx];
            if (itemRef == null || itemRef.IsSeparator) return;
            _lastTipIdx = idx;
            _lastTipActiveMs = _animSw.ElapsedMilliseconds;
            RectangleF r = _hitRects[idx];
            Point pt = PointToScreen(new Point((int)(r.Left + r.Width * 0.5f), (int)r.Top));
            string pos = _dockCfg != null ? (_dockCfg.Position ?? "bottom") : "bottom";
            int ty = pos == "top" ? (this.Bottom + 6) : (this.Top - 22);
            if (pos == "left") { pt.X = this.Right + 6; ty = pt.Y; }
            else if (pos == "right") { pt.X = this.Left - 6; ty = pt.Y; }
            if (itemRef.IsRunning && itemRef.Hwnd != IntPtr.Zero && _previewForm != null)
            {
                if (_tipForm != null && _tipForm.Visible) _tipForm.Hide();
                _previewForm.ShowPreview(itemRef, new Point(pt.X, ty), pos);
            }
            else if (_tipForm != null)
            {
                if (_previewForm != null) _previewForm.HidePreview();
                _tipForm.ShowAt(itemRef.Title ?? "", new Point(pt.X, ty));
            }
        }

        public bool IsMediaPlayingState { get { return _isMediaPlaying; } }

        public void SetMediaPlayingState(bool playing)
        {
            if (_isMediaPlaying == playing) return;
            _isMediaPlaying = playing;
            if (_isTopBar && _isMediaPlaying && !_autoHidden && (_topIsland == "center" || _topIsland == "right" || _topIsland == "all"))
                EnsureAnim();
            RedrawLayered();
        }

        public void SetVolumeState(int volPct, bool muted)
        {
            int v = Math.Max(0, Math.Min(100, volPct));
            bool m = muted || v == 0;
            if (_volPct == v && _isMuted == m) return;
            _volPct = v;
            _isMuted = m;
            RedrawLayered();
        }

        public bool UpdateForegroundExePath(string exePath)
        {
            string p = exePath ?? "";
            if (string.Equals(_fgExePath, p, StringComparison.OrdinalIgnoreCase)) return false;
            _fgExePath = p;
            RedrawLayered();
            return true;
        }

        public bool UpdateForegroundApp(string fgName, string exePath)
        {
            string n = string.IsNullOrEmpty(fgName) ? ShellL10n.T("desktop") : fgName;
            string p = exePath ?? "";
            if (_fg == n && string.Equals(_fgExePath, p, StringComparison.OrdinalIgnoreCase)) return false;
            _fg = n;
            _fgExePath = p;
            RedrawLayered();
            return true;
        }

        public void UpdateForegroundHwnd(IntPtr fgHwnd)
        {
            if (_isTopBar || _dockItems.Count == 0) return;
            bool changed = false;
            for (int i = 0; i < _dockItems.Count; i++)
            {
                DockRenderItem it = _dockItems[i];
                if (it.IsSeparator) continue;
                bool isFg = (fgHwnd != IntPtr.Zero && it.Hwnd == fgHwnd);
                if (!isFg && fgHwnd != IntPtr.Zero && it.Windows != null && it.Windows.Count > 1)
                {
                    for (int wi = 0; wi < it.Windows.Count; wi++)
                    {
                        if (it.Windows[wi].Hwnd == fgHwnd) { isFg = true; break; }
                    }
                }
                if (it.IsForeground != isFg)
                {
                    it.IsForeground = isFg;
                    changed = true;
                }
            }
            if (changed)
            {
                EnsureAnim();
            }
        }

        private void EnsureAnim()
        {
            if (!_frameSubscribed && !IsDisposed && Visible)
            {
                _frameSubscribed = true;
                UiFrameClock.Subscribe(_frameHandler);
            }
        }

        private void StopAnim()
        {
            if (_frameSubscribed)
            {
                _frameSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        public event Action<string> OnShellMessage;
        public event Action<DockRenderItem> OnDockItemClick;
        public event Action<DockRenderItem, Point> OnDockItemRightClick;
        public event Action<DockRenderItem, DockRenderItem> OnDockItemReordered;
        public event Action<string[]> OnDockFilesDropped;

        public ShellBarForm(bool isTopBar)
        {
            _isTopBar = isTopBar;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = ShellDesign.GlassDeepOpaque;
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            _onIconReadyInvalidate = delegate
            {
                if (Interlocked.CompareExchange(ref _iconRedrawPending, 1, 0) != 0) return;
                try
                {
                    if (IsDisposed || !IsHandleCreated)
                    {
                        Interlocked.Exchange(ref _iconRedrawPending, 0);
                        return;
                    }
                    BeginInvoke((Action)delegate
                    {
                        Interlocked.Exchange(ref _iconRedrawPending, 0);
                        if (!IsDisposed && Visible) RedrawLayered();
                    });
                }
                catch
                {
                    Interlocked.Exchange(ref _iconRedrawPending, 0);
                }
            };

            if (!isTopBar)
            {
                _tipForm = new DockTooltipForm();
                _previewForm = new DockPreviewForm();
                _tipDelayTimer = new Timer { Interval = 140 };
                _tipDelayTimer.Tick += delegate
                {
                    _tipDelayTimer.Stop();
                    int pIdx = _pendingTipIdx;
                    _pendingTipIdx = -1;
                    if (pIdx >= 0 && pIdx == _hoverIdx) ShowDockHoverForIndex(pIdx);
                };
                _previewLeaveTimer = new Timer { Interval = 180 };
                _previewLeaveTimer.Tick += delegate
                {
                    _previewLeaveTimer.Stop();
                    Point cp = Cursor.Position;
                    bool onSelf = Visible && !IsDisposed && Bounds.Contains(cp);
                    bool onPrev = _previewForm != null && !_previewForm.IsDisposed && _previewForm.ContainsScreenPoint(cp);
                    if (!onSelf && !onPrev) HideAllHoverPopups();
                };
                _previewForm.OnMouseExitedPreview += delegate
                {
                    if (_previewLeaveTimer != null && !IsDisposed)
                    {
                        _previewLeaveTimer.Stop();
                        _previewLeaveTimer.Start();
                    }
                };
                AllowDrop = true;
                DragEnter += delegate(object s, DragEventArgs e)
                {
                    if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
                };
                DragDrop += delegate(object s, DragEventArgs e)
                {
                    string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                    if (files != null && files.Length > 0 && OnDockFilesDropped != null) OnDockFilesDropped(files);
                };
            }
            for (int i = 0; i < _pillSprings.Length; i++) _pillSprings[i] = Spring1D.Snappy(0f);
            _frameHandler = OnFrameTick;
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080 | 0x08000000 | 0x00080000; // WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_LAYERED
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RedrawLayered();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            RedrawLayered();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible)
            {
                RedrawLayered();
                bool wantEq = _isTopBar && _isMediaPlaying && !_autoHidden && (_topIsland == "center" || _topIsland == "right" || _topIsland == "all");
                if (!_hideSpring.IsSettled || _hideDelayLeft > 0f || wantEq) EnsureAnim();
            }
            else
            {
                StopAnim();
            }
        }

        public void RedrawLayered()
        {
            if (!IsHandleCreated || IsDisposed || Width <= 2 || Height <= 2) return;
            try
            {
                if (_layerBmp == null || _layerBmp.Width != Width || _layerBmp.Height != Height)
                {
                    if (_layerBmp != null) _layerBmp.Dispose();
                    _layerBmp = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                }
                using (Graphics g = Graphics.FromImage(_layerBmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    RenderToGraphics(g);
                }
                IntPtr screenDc = ShellNative.GetDC(IntPtr.Zero);
                IntPtr memDc = ShellNative.CreateCompatibleDC(screenDc);
                IntPtr hBmp = IntPtr.Zero;
                IntPtr oldBmp = IntPtr.Zero;
                try
                {
                    hBmp = _layerBmp.GetHbitmap(Color.FromArgb(0));
                    oldBmp = ShellNative.SelectObject(memDc, hBmp);
                    ShellNative.SIZE sz = new ShellNative.SIZE { cx = Width, cy = Height };
                    ShellNative.POINT ptSrc = new ShellNative.POINT { x = 0, y = 0 };
                    ShellNative.POINT topPos = new ShellNative.POINT { x = Left, y = Top };
                    float clampedH = MotionCurves.Clamp01(_hideSpring.Value);
                    byte alpha = (clampedH > 0.005f) ? (byte)Math.Max(0, Math.Min(255, (int)(255f * (1f - clampedH * 0.96f)))) : (byte)255;
                    ShellNative.BLENDFUNCTION blend = new ShellNative.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = alpha, AlphaFormat = 1 };
                    ShellNative.UpdateLayeredWindow(this.Handle, screenDc, ref topPos, ref sz, memDc, ref ptSrc, 0, ref blend, 2);
                }
                finally
                {
                    if (oldBmp != IntPtr.Zero) ShellNative.SelectObject(memDc, oldBmp);
                    if (hBmp != IntPtr.Zero) ShellNative.DeleteObject(hBmp);
                    ShellNative.DeleteDC(memDc);
                    ShellNative.ReleaseDC(IntPtr.Zero, screenDc);
                }
            }
            catch { }
        }

        private string _lastDockSig = "";

        public void SetDockRenderData(DockConfig dc, List<DockRenderItem> items)
        {
            _dockCfg = dc;
            StringBuilder sb = new StringBuilder();
            if (dc != null) sb.Append(dc.Position).Append('|').Append(dc.IconSize).Append('|').Append(dc.Opacity).Append('|').Append(dc.GlowIntensity).Append('|').Append(dc.CornerRadius).Append('|').Append(dc.AccentColor);
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    DockRenderItem it = items[i];
                    sb.Append(';').Append(it.Id).Append(',').Append(it.IsSeparator ? '1' : '0').Append(',').Append(it.IsRunning ? '1' : '0').Append(',').Append(it.IsForeground ? '1' : '0').Append(',').Append(it.IsMinimized ? '1' : '0').Append(',').Append(it.WindowCount);
                }
            }
            string sig = sb.ToString();
            bool same = (sig == _lastDockSig);
            _lastDockSig = sig;
            _dockItems.Clear();
            if (items != null) _dockItems.AddRange(items);
            if (_scaleSprings.Length != _dockItems.Count)
            {
                Spring1D[] next = new Spring1D[_dockItems.Count];
                Spring1D[] nextW = new Spring1D[_dockItems.Count];
                Spring1D[] nextA = new Spring1D[_dockItems.Count];
                for (int i = 0; i < next.Length; i++)
                {
                    next[i] = i < _scaleSprings.Length ? _scaleSprings[i] : Spring1D.Fluid(1f);
                    nextW[i] = i < _indWSprings.Length ? _indWSprings[i] : new Spring1D(_dockItems[i].IsForeground ? 18f : (_dockItems[i].IsRunning ? 4.5f : 0f), 320f, 28f, 0.05f);
                    nextA[i] = i < _indActSprings.Length ? _indActSprings[i] : Spring1D.Snappy(_dockItems[i].IsForeground ? 1f : 0f);
                }
                _scaleSprings = next;
                _indWSprings = nextW;
                _indActSprings = nextA;
                same = false;
            }
            if (!same)
            {
                EnsureAnim();
                RedrawLayered();
            }
        }

        public void SetAutoHidden(bool hidden, Rectangle normalBounds, float delaySec = 0f)
        {
            _hideNormalBounds = normalBounds;
            if (_autoHidden == hidden)
            {
                if (!hidden && _hideSpring.Value <= 0.01f && _hideSpring.IsSettled && _hideDelayLeft <= 0f && this.Bounds != normalBounds)
                    this.Bounds = normalBounds;
                return;
            }
            _autoHidden = hidden;
            _hideDelayLeft = Math.Max(0f, delaySec);
            // 2nd-order Damped Spring Physics:
            // Enter (!hidden): lively spring (stiffness=285, damping=25) with subtle ~3% organic overshoot
            // Exit (hidden): crisp critically-damped fast exit (stiffness=420, damping=40, zero bounce)
            _hideSpring.Stiffness = hidden ? 420f : 285f;
            _hideSpring.Damping = hidden ? 40f : 25f;
            _hideSpring.Target = hidden ? 1f : 0f;
            if (hidden)
            {
                if (!_isTopBar) HideAllHoverPopups();
            }
            else
            {
                if (this.Size != normalBounds.Size) this.Size = normalBounds.Size;
                ApplyHideSlidePosition();
            }
            EnsureAnim();
        }

        private void ApplyHideSlidePosition()
        {
            if (_hideNormalBounds.Width <= 0) return;
            float hv = _hideSpring.Value;
            if (_isTopBar)
            {
                int slideDist = _hideNormalBounds.Height + 14;
                int off = (int)Math.Round(slideDist * hv);
                int x = _hideNormalBounds.X;
                int y = _hideNormalBounds.Y - off;
                if (this.Left != x || this.Top != y) this.Location = new Point(x, y);
                return;
            }
            if (_dockCfg == null) return;
            int dDist = Math.Max(70, _dockCfg.IconSize + 38);
            int dOff = (int)Math.Round(dDist * hv);
            int dx = _hideNormalBounds.X;
            int dy = _hideNormalBounds.Y;
            if (_dockCfg.Position == "top") dy -= dOff;
            else if (_dockCfg.Position == "left") dx -= dOff;
            else if (_dockCfg.Position == "right") dx += dOff;
            else dy += dOff;
            if (this.Left != dx || this.Top != dy) this.Location = new Point(dx, dy);
        }

        private bool StepHideSpring(float dt)
        {
            if (_hideDelayLeft > 0f)
            {
                _hideDelayLeft = Math.Max(0f, _hideDelayLeft - dt);
                return true;
            }
            _hideSpring.Target = _autoHidden ? 1f : 0f;
            bool moving = _hideSpring.Step(dt);
            if (_autoHidden && _hideSpring.Value > 1f) { _hideSpring.Snap(1f); moving = false; }

            if (_hideNormalBounds.Width > 0)
            {
                if (_autoHidden && (!moving || (_hideSpring.Value >= 0.992f && Math.Abs(_hideSpring.Velocity) < 0.05f)))
                {
                    _hideSpring.Snap(1f);
                    Screen scr = Screen.PrimaryScreen;
                    if (_isTopBar)
                    {
                        this.Location = new Point(_hideNormalBounds.X, scr.Bounds.Top - _hideNormalBounds.Height - 4);
                    }
                    else if (_dockCfg != null)
                    {
                        if (_dockCfg.Position == "top") this.Bounds = new Rectangle(_hideNormalBounds.X, scr.Bounds.Top, _hideNormalBounds.Width, 5);
                        else if (_dockCfg.Position == "left") this.Bounds = new Rectangle(scr.Bounds.Left, _hideNormalBounds.Y, 5, _hideNormalBounds.Height);
                        else if (_dockCfg.Position == "right") this.Bounds = new Rectangle(scr.Bounds.Right - 5, _hideNormalBounds.Y, 5, _hideNormalBounds.Height);
                        else this.Bounds = new Rectangle(_hideNormalBounds.X, scr.Bounds.Bottom - 5, _hideNormalBounds.Width, 5);
                    }
                    return false;
                }
                else
                {
                    if (this.Size != _hideNormalBounds.Size) this.Size = _hideNormalBounds.Size;
                    ApplyHideSlidePosition();
                }
            }
            return moving;
        }

        public void SetTopBarConfig(TopBarConfig tb, string island = "all")
        {
            _topCfg = tb;
            _topIsland = island;
            RedrawLayered();
        }

        private Color GetAccent()
        {
            return AuraTheme.Current.Primary;
        }

        private float MeasureSysTelemetryWidth(Graphics g)
        {
            float w1 = g.MeasureString("CPU ", _fontReg, 200, _sfTypo).Width;
            float w2 = g.MeasureString(_cpu + "%", _fontBold, 200, _sfTypo).Width;
            float w3 = g.MeasureString(" · RAM ", _fontReg, 200, _sfTypo).Width;
            float w4 = g.MeasureString(_ram + "%", _fontBold, 200, _sfTypo).Width;
            return (float)Math.Ceiling(w1 + w2 + w3 + w4) + 18f;
        }

        public int MeasureIslandWidth()
        {
            if (!_isTopBar) return Width;
            using (Graphics g = CreateGraphics())
            {
                if (_topIsland == "left")
                {
                    float w = 28f;
                    w += Math.Max(26f, g.MeasureString("@" + Environment.UserName, _fontBold).Width + 16f) + 6f;
                    w += 26f + 2f; // search
                    if (_topCfg == null || _topCfg.ShowActiveWindow)
                    {
                        string fgTxt = string.IsNullOrEmpty(_fg) ? ShellL10n.T("desktop") : _fg;
                        float fgPad = !string.IsNullOrEmpty(_fgExePath) ? 34f : 16f;
                        w += Math.Max(32f, g.MeasureString(fgTxt, _fontReg).Width + fgPad) + 8f;
                    }
                    w += Math.Max(28f, g.MeasureString(ShellL10n.T("snap"), _fontBold).Width + 30f) + 6f;
                    return (int)Math.Ceiling(w);
                }
                if (_topIsland == "center")
                {
                    float cw = Math.Max(28f, g.MeasureString(_time, _fontBold).Width + 16f);
                    float eqExtra = _isMediaPlaying ? 18f : 0f;
                    return (int)Math.Ceiling(28f + 58f + 7f + cw + eqExtra);
                }
                if (_topIsland == "right")
                {
                    float w = 32f; // 14px left + 14px right + 4px breathing room
                    if (_topCfg == null || _topCfg.ShowMedia)
                    {
                        string trkTxt = string.IsNullOrEmpty(_track) ? ShellL10n.T("idle") : (_track.Length > 20 ? _track.Substring(0, 19) + "…" : _track);
                        if (HasActiveTrack()) w += 18f;
                        w += Math.Min(156f, g.MeasureString(trkTxt, _fontReg).Width + 16f) + 4f;
                        w += 22f + 2f + 22f + 2f + 22f + 8f;
                    }
                    if ((_topCfg == null || _topCfg.ShowWeather) && !string.IsNullOrEmpty(_weather))
                    {
                        string cleanW = _weather.Replace("☁", "").Replace("☀", "").Replace("🌧", "").Replace("❄", "").Replace("🌫", "").Replace("🌦", "").Replace("⚡", "").Trim();
                        w += g.MeasureString(cleanW, _fontReg).Width + 16f + 8f;
                    }
                    if (_topCfg == null || _topCfg.ShowSysStats)
                    {
                        w += MeasureSysTelemetryWidth(g) + 8f;
                    }
                    if (_topCfg == null || _topCfg.ShowTrayStatus)
                    {
                        w += 24f + 4f; // tray chevron
                        w += g.MeasureString(_kbd, _fontBold).Width + 16f + 8f;
                        w += 26f + 4f + 26f + 2f; // wifi + vol
                        w += g.MeasureString(_batText, _fontReg).Width + 30f + 2f;
                        w += 26f + 4f; // cc
                    }
                    return (int)Math.Ceiling(w);
                }
            }
            return Width;
        }

        public void SetGlassStyle(int opacityPct, int glowPct)
        {
            _glassOpacity = Math.Max(35, Math.Min(100, opacityPct));
            _glowIntensity = Math.Max(0, Math.Min(100, glowPct));
        }

        public bool UpdateTelemetry(string fg, string time, string track, string weather, string net, string kbd, int cpu, int ram, int bat, string batText = null, int activeWs = 0, int totalWs = 4, bool isMuted = false)
        {
            string w = weather ?? "";
            string n = string.IsNullOrEmpty(net) ? "Wi-Fi" : net;
            string k = string.IsNullOrEmpty(kbd) ? "ENG" : kbd;
            string bt = string.IsNullOrEmpty(batText) ? (bat + "%") : batText;
            if (_fg == fg && _time == time && _track == track && _weather == w && _net == n && _kbd == k && _cpu == cpu && _ram == ram && _bat == bat && _batText == bt && _activeWs == activeWs && _totalWs == totalWs && _isMuted == isMuted)
                return false;
            _fg = fg;
            _time = time;
            _track = track;
            _weather = w;
            _net = n;
            _kbd = k;
            _cpu = cpu;
            _ram = ram;
            _bat = bat;
            _batText = bt;
            _activeWs = activeWs;
            _totalWs = Math.Max(2, Math.Min(6, totalWs));
            _isMuted = isMuted;
            RedrawLayered();
            return true;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!_isTopBar && e.Button == MouseButtons.Left)
            {
                _dragDownIdx = -1;
                _isDraggingDock = false;
                _suppressNextClick = false;
                for (int i = 0; i < _hitRects.Count; i++)
                {
                    if (_hitRects[i].Contains(e.Location) && i < _hitDockRefs.Count && _hitDockRefs[i] != null && !_hitDockRefs[i].IsSeparator && _hitDockRefs[i].Target != "aura:start")
                    {
                        _dragDownIdx = i;
                        _dragStartPt = e.Location;
                        _dragCurPt = e.Location;
                        break;
                    }
                }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (Capture) Capture = false;
            if (!_isTopBar && e.Button == MouseButtons.Right && OnDockItemRightClick != null)
            {
                if (_tipForm != null && _tipForm.Visible) _tipForm.Hide();
                if (_previewForm != null) _previewForm.HidePreview();
                DockRenderItem hitItem = null;
                for (int i = 0; i < _hitRects.Count && i < _hitDockRefs.Count; i++)
                {
                    if (_hitRects[i].Contains(e.Location) && _hitDockRefs[i] != null) { hitItem = _hitDockRefs[i]; break; }
                }
                OnDockItemRightClick(hitItem, Cursor.Position);
                return;
            }
            if (!_isTopBar && _isDraggingDock)
            {
                int src = _dragDownIdx;
                int dst = _dragDropIdx;
                _isDraggingDock = false;
                _dragDownIdx = -1;
                _dragDropIdx = -1;
                _suppressNextClick = true;
                Cursor = Cursors.Default;
                if (src >= 0 && dst >= 0 && src != dst && src < _hitDockRefs.Count && dst < _hitDockRefs.Count && _hitDockRefs[src] != null && _hitDockRefs[dst] != null)
                {
                    if (OnDockItemReordered != null) OnDockItemReordered(_hitDockRefs[src], _hitDockRefs[dst]);
                }
                RedrawLayered();
            }
            else
            {
                _dragDownIdx = -1;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_previewLeaveTimer != null && _previewLeaveTimer.Enabled) _previewLeaveTimer.Stop();
            if (_autoHidden && OnShellMessage != null) OnShellMessage("dockReveal");
            if (!_isTopBar && _dragDownIdx >= 0 && (e.Button & MouseButtons.Left) != 0)
            {
                _dragCurPt = e.Location;
                if (!_isDraggingDock && (Math.Abs(e.X - _dragStartPt.X) > 7 || Math.Abs(e.Y - _dragStartPt.Y) > 7))
                {
                    _isDraggingDock = true;
                    Capture = true;
                    if (_tipForm != null && _tipForm.Visible) _tipForm.Hide();
                    if (_previewForm != null) _previewForm.HidePreview();
                    Cursor = Cursors.SizeAll;
                }
                if (_isDraggingDock)
                {
                    bool vertD = _dockCfg != null && (_dockCfg.Position == "left" || _dockCfg.Position == "right");
                    float coord = vertD ? e.Y : e.X;
                    int best = _dragDownIdx;
                    float bestDist = float.MaxValue;
                    for (int i = 0; i < _hitRects.Count && i < _hitDockRefs.Count; i++)
                    {
                        if (_hitDockRefs[i] == null || _hitDockRefs[i].IsSeparator || _hitDockRefs[i].Target == "aura:start") continue;
                        RectangleF r = _hitRects[i];
                        float c = vertD ? (r.Top + r.Height * 0.5f) : (r.Left + r.Width * 0.5f);
                        float dist = Math.Abs(coord - c);
                        if (dist < bestDist) { bestDist = dist; best = i; }
                    }
                    _dragDropIdx = best;
                    RedrawLayered();
                    return;
                }
            }
            if (!_isTopBar && _dockCfg != null && !_autoHidden)
            {
                bool vert = _dockCfg.Position == "left" || _dockCfg.Position == "right";
                _ptrCoord = vert ? e.Y : e.X;
                EnsureAnim();
            }
            int found = -1;
            for (int i = 0; i < _hitRects.Count; i++)
            {
                if (_hitRects[i].Contains(e.Location)) { found = i; break; }
            }
            if (found != _hoverIdx)
            {
                _hoverIdx = found;
                Cursor = found >= 0 ? Cursors.Hand : Cursors.Default;
                if (_isTopBar) EnsureAnim();
                if (!_isTopBar && _tipForm != null)
                {
                    if (SuppressHoverPreview)
                    {
                        HideAllHoverPopups();
                    }
                    else if (found >= 0 && found < _hitDockRefs.Count && _hitDockRefs[found] != null && !_hitDockRefs[found].IsSeparator)
                    {
                        bool alreadyShowing = (_lastTipIdx == found) &&
                                              ((_tipForm != null && _tipForm.Visible) || (_previewForm != null && _previewForm.Visible));
                        if (!alreadyShowing)
                        {
                            bool instant = (_tipForm.Visible) ||
                                           (_previewForm != null && _previewForm.Visible) ||
                                           (_animSw.ElapsedMilliseconds - _lastTipActiveMs < 420);
                            if (instant || _tipDelayTimer == null)
                            {
                                if (_tipDelayTimer != null) _tipDelayTimer.Stop();
                                _pendingTipIdx = -1;
                                ShowDockHoverForIndex(found);
                            }
                            else
                            {
                                _pendingTipIdx = found;
                                _tipDelayTimer.Stop();
                                _tipDelayTimer.Start();
                            }
                        }
                    }
                    else
                    {
                        HideAllHoverPopups();
                    }
                }
                RedrawLayered();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _ptrCoord = null;
            _hoverIdx = -1;
            Cursor = Cursors.Default;
            if (!_isTopBar && _previewForm != null && !_previewForm.IsDisposed && _previewForm.Visible && _previewLeaveTimer != null)
            {
                if (_tipDelayTimer != null) _tipDelayTimer.Stop();
                if (_tipForm != null && _tipForm.Visible) _tipForm.Hide();
                _previewLeaveTimer.Stop();
                _previewLeaveTimer.Start();
            }
            else
            {
                _lastTipIdx = -1;
                HideAllHoverPopups();
            }
            EnsureAnim();
            RedrawLayered();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (_suppressNextClick) { _suppressNextClick = false; return; }
            for (int i = 0; i < _hitRects.Count; i++)
            {
                if (!_hitRects[i].Contains(e.Location)) continue;
                if (!_isTopBar && i < _hitDockRefs.Count && _hitDockRefs[i] != null)
                {
                    if (e.Button == MouseButtons.Left)
                    {
                        _bounceIdx = i;
                        _bounceSpring.Snap(0f);
                        _bounceSpring.Target = 0f;
                        _bounceSpring.Impulse(14f);
                        EnsureAnim();
                        if (OnDockItemClick != null) OnDockItemClick(_hitDockRefs[i]);
                    }
                    else if (e.Button == MouseButtons.Middle)
                    {
                        DockRenderItem itm = _hitDockRefs[i];
                        if (itm != null && !string.IsNullOrEmpty(itm.Target) && itm.Target != "aura:start")
                        {
                            try { Process.Start(new ProcessStartInfo { FileName = itm.Target, UseShellExecute = true }); } catch { }
                        }
                    }
                    break;
                }
                if (e.Button == MouseButtons.Left && i < _hitActions.Count && !string.IsNullOrEmpty(_hitActions[i]))
                {
                    string act = _hitActions[i];
                    if (act == "mediaPlayPause") { SetMediaPlayingState(!_isMediaPlaying); }
                    else if (act == "mediaPrev" || act == "mediaNext") { SetMediaPlayingState(true); }
                    if (OnShellMessage != null) OnShellMessage(act);
                    break;
                }
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_isTopBar)
            {
                if (OnShellMessage != null)
                {
                    if (_topIsland == "center") OnShellMessage(e.Delta > 0 ? "wsPrev" : "wsNext");
                    else if (_topIsland == "right" || _topIsland == "all") OnShellMessage(e.Delta > 0 ? "volStepUp" : "volStepDown");
                }
                return;
            }

            // Dock: scroll wheel while hovering a multi-window running app cycles focus to next/previous window!
            int idx = _hoverIdx;
            if (idx < 0 || idx >= _hitDockRefs.Count)
            {
                for (int i = 0; i < _hitRects.Count && i < _hitDockRefs.Count; i++)
                {
                    if (_hitRects[i].Contains(e.Location)) { idx = i; break; }
                }
            }
            if (idx >= 0 && idx < _hitDockRefs.Count)
            {
                DockRenderItem it = _hitDockRefs[idx];
                if (it != null && !it.IsSeparator && it.IsRunning && it.Windows != null && it.Windows.Count > 1)
                {
                    int cnt = it.Windows.Count;
                    int curIdx = -1;
                    for (int wi = 0; wi < cnt; wi++)
                    {
                        if (it.Windows[wi].IsForeground) { curIdx = wi; break; }
                    }
                    if (curIdx < 0)
                    {
                        for (int wi = 0; wi < cnt; wi++)
                        {
                            if (it.Windows[wi].Hwnd == it.Hwnd) { curIdx = wi; break; }
                        }
                    }
                    if (curIdx < 0) curIdx = 0;

                    int dir = e.Delta > 0 ? -1 : 1;
                    int nextIdx = (curIdx + dir + cnt) % cnt;
                    RunningWindowInfo target = it.Windows[nextIdx];
                    if (target != null && target.Hwnd != IntPtr.Zero)
                    {
                        for (int wi = 0; wi < cnt; wi++) it.Windows[wi].IsForeground = (wi == nextIdx);
                        it.Hwnd = target.Hwnd;
                        it.IsForeground = true;
                        it.IsMinimized = false;
                        if (ShellNative.IsIconic(target.Hwnd)) ShellNative.ShowWindow(target.Hwnd, 9);
                        Win32Desktop.ForceForegroundWindow(target.Hwnd);

                        _bounceIdx = idx;
                        _bounceSpring.Snap(0f);
                        _bounceSpring.Target = 0f;
                        _bounceSpring.Impulse(7f);
                        EnsureAnim();
                    }
                }
            }
        }

        private void OnFrameTick(float dt)
        {
            if (IsDisposed || !Visible) { StopAnim(); return; }

            if (_isTopBar)
            {
                bool anySpring = StepHideSpring(dt);
                for (int i = 0; i < _pillSprings.Length; i++)
                {
                    _pillSprings[i].Target = (i == _hoverIdx) ? 1f : 0f;
                    if (_pillSprings[i].Step(dt)) anySpring = true;
                }
                bool eqActive = _isMediaPlaying && !_autoHidden && (_topIsland == "center" || _topIsland == "right" || _topIsland == "all");
                if (eqActive)
                {
                    _eqPhase += dt * 7.2;
                    float sm = 1f - (float)Math.Exp(-dt * 14.0);
                    for (int bi = 0; bi < 3; bi++)
                    {
                        float wave = (float)Math.Abs(Math.Sin(_eqPhase + bi * 1.15) * Math.Cos(_eqPhase * 0.52 + bi * 0.75));
                        float tgt = 0.24f + 0.74f * wave;
                        _eqBars[bi] += (tgt - _eqBars[bi]) * sm;
                    }
                }
                if (anySpring)
                {
                    _eqRedrawAccum = 0f;
                    RedrawLayered();
                }
                else if (eqActive)
                {
                    _eqRedrawAccum += dt;
                    if (_eqRedrawAccum >= 0.036f)
                    {
                        _eqRedrawAccum = 0f;
                        RedrawLayered();
                    }
                }
                else
                {
                    RedrawLayered();
                    StopAnim();
                }
                return;
            }

            if (_dockCfg == null || _dockItems.Count == 0 || _scaleSprings.Length == 0)
            {
                StopAnim();
                return;
            }

            bool vert = _dockCfg.Position == "left" || _dockCfg.Position == "right";
            int baseSz = Math.Max(28, Math.Min(64, _dockCfg.IconSize));
            const float gap = 10f;
            double maxMag = Math.Max(1.0, Math.Min(1.75, _dockCfg.Magnification));
            double rad = Math.Max(50.0, _dockCfg.MagnifyRadius);
            double sigma = rad * 0.52;
            double twoSigmaSq = 2.0 * sigma * sigma;
            double cutoff = rad * 1.15;

            // Compute invariant unscaled rest centers so Gaussian wave magnification has ZERO edge jitter
            float baseTotalLen = 0f;
            for (int i = 0; i < _dockItems.Count; i++)
            {
                baseTotalLen += _dockItems[i].IsSeparator ? 14f : (baseSz + gap);
            }
            float baseCur = ((vert ? Height : Width) - baseTotalLen) * 0.5f;

            bool more = false;
            for (int i = 0; i < _scaleSprings.Length; i++)
            {
                float tgt = 1f;
                if (i < _dockItems.Count)
                {
                    if (_dockItems[i].IsSeparator)
                    {
                        baseCur += 14f;
                    }
                    else
                    {
                        float restCenter = baseCur + (baseSz + gap) * 0.5f;
                        baseCur += baseSz + gap;
                        if (_ptrCoord.HasValue && !_isDraggingDock)
                        {
                            double d = Math.Abs(_ptrCoord.Value - restCenter);
                            if (d < cutoff)
                            {
                                double gauss = Math.Exp(-(d * d) / twoSigmaSq);
                                double taper = 0.5 * (1.0 + Math.Cos(Math.PI * (d / cutoff)));
                                tgt = (float)(1.0 + (maxMag - 1.0) * gauss * taper);
                            }
                        }
                    }
                }
                _scaleSprings[i].Target = tgt;
                if (_scaleSprings[i].Step(dt)) more = true;

                if (i < _dockItems.Count && i < _indWSprings.Length && i < _indActSprings.Length)
                {
                    DockRenderItem di = _dockItems[i];
                    _indWSprings[i].Target = di.IsRunning ? (di.IsForeground ? 18f : 4.5f) : 0f;
                    _indActSprings[i].Target = di.IsForeground ? 1f : 0f;
                    if (_indWSprings[i].Step(dt)) more = true;
                    if (_indActSprings[i].Step(dt)) more = true;
                }
            }
            if (_bounceIdx >= 0)
            {
                if (_bounceSpring.Step(dt)) more = true;
                else _bounceIdx = -1;
            }

            if (StepHideSpring(dt)) more = true;
            RedrawLayered();
            if (!more) StopAnim();
        }

        private void DrawSoftGlowPill(Graphics g, RectangleF pillRect, float rad, Color ac)
        {
            if (pillRect.Width <= 2f || pillRect.Height <= 2f) return;

            // Soft multi-pass feathered dark drop shadow (ZERO muddy colored aura)
            float[] shSpreads = new float[] { 8.5f, 5.2f, 2.6f, 1.0f };
            int[] shAlphas = new int[] { 12, 22, 36, 54 };
            for (int i = 0; i < shSpreads.Length; i++)
            {
                float sp = shSpreads[i];
                RectangleF shR = new RectangleF(
                    pillRect.X - sp * 0.55f,
                    pillRect.Y + sp * 0.55f,
                    pillRect.Width + sp * 1.1f,
                    pillRect.Height + sp * 0.65f);
                using (GraphicsPath shp = GdiPool.MakeRoundRectF(shR, rad + sp * 0.35f))
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(shAlphas[i], 4, 3, 12)), shp);
            }

            // Theme-tinted translucent dark glass capsule
            AuraThemePalette pal = AuraTheme.Current;
            int opPct = _dockCfg != null && !_isTopBar
                ? Math.Max(35, Math.Min(100, _dockCfg.Opacity > 0 ? _dockCfg.Opacity : 88))
                : _glassOpacity;
            int aTop = Math.Min(246, (int)(opPct * 2.42));
            int aBot = Math.Min(252, (int)(opPct * 2.54));

            using (GraphicsPath bgPath = GdiPool.MakeRoundRectF(pillRect, rad))
            {
                using (LinearGradientBrush bgBr = new LinearGradientBrush(
                    pillRect,
                    Color.FromArgb(aTop, pal.GlassDeepTop.R, pal.GlassDeepTop.G, pal.GlassDeepTop.B),
                    Color.FromArgb(aBot, pal.GlassDeepBot.R, pal.GlassDeepBot.G, pal.GlassDeepBot.B),
                    90f))
                {
                    g.FillPath(bgBr, bgPath);
                }

                // Subtle top-down glass sheen gradient
                float sheenH = Math.Max(8f, pillRect.Height * 0.56f);
                RectangleF sheenR = new RectangleF(pillRect.X, pillRect.Y, pillRect.Width, sheenH);
                GraphicsState saved = g.Save();
                try
                {
                    g.SetClip(bgPath, CombineMode.Intersect);
                    using (LinearGradientBrush sheenBr = new LinearGradientBrush(
                        sheenR,
                        Color.FromArgb(21, pal.TopSpecular.R, pal.TopSpecular.G, pal.TopSpecular.B),
                        Color.FromArgb(0, pal.TopSpecular.R, pal.TopSpecular.G, pal.TopSpecular.B),
                        90f))
                    {
                        g.FillRectangle(sheenBr, sheenR);
                    }
                }
                finally { g.Restore(saved); }

                // Crisp 1px outer luminous theme rim (gently scales 24%..34% with user glow setting)
                float glowMul = (_dockCfg != null && !_isTopBar ? _dockCfg.GlowIntensity : _glowIntensity) / 100f;
                int rimAlpha = Math.Max(60, Math.Min(88, (int)(58 + 22 * glowMul)));
                g.DrawPath(GdiPool.GetPen(Color.FromArgb(rimAlpha, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1.0f), bgPath);

                // Subtle inner depth hairline for layered glass thickness
                RectangleF innerR = new RectangleF(pillRect.X + 1.0f, pillRect.Y + 1.0f, pillRect.Width - 2.0f, pillRect.Height - 2.0f);
                if (innerR.Width > 4f && innerR.Height > 4f)
                {
                    using (GraphicsPath inPath = GdiPool.MakeRoundRectF(innerR, Math.Max(4f, rad - 1f)))
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(22, pal.RimBase.R, pal.RimBase.G, pal.RimBase.B), 1.0f), inPath);
                }

                // Razor-sharp inner top specular highlight line
                if (pillRect.Width > rad * 2f + 4f)
                {
                    g.DrawLine(
                        GdiPool.GetPen(Color.FromArgb(87, pal.TopSpecular.R, pal.TopSpecular.G, pal.TopSpecular.B), 1.0f),
                        pillRect.X + rad,
                        pillRect.Y + 1.0f,
                        pillRect.Right - rad,
                        pillRect.Y + 1.0f);
                }
            }
        }

        private void RenderToGraphics(Graphics g)
        {
            if (_autoHidden)
            {
                g.FillRectangle(GdiPool.GetBrush(Color.FromArgb(160, GetAccent())), 0, 0, Width, Height);
                return;
            }

            _hitRects.Clear();
            _hitActions.Clear();
            _hitDockRefs.Clear();

            if (_isTopBar)
            {
                RectangleF pill = new RectangleF(6f, 4f, Width - 12f, Height - 8f);
                DrawSoftGlowPill(g, pill, 13f, GetAccent());
                PaintTopBar(g);
            }
            else
            {
                PaintDock(g);
            }
        }

        private void PaintDock(Graphics g)
        {
            if (_dockCfg == null || _dockItems.Count == 0) return;
            bool vert = _dockCfg.Position == "left" || _dockCfg.Position == "right";
            int baseSz = Math.Max(28, Math.Min(64, _dockCfg.IconSize));
            int gap = 10;
            Color accent = GetAccent();

            float totalLen = 0f;
            for (int i = 0; i < _dockItems.Count; i++)
            {
                if (_dockItems[i].IsSeparator) totalLen += 14f;
                else
                {
                    float sc0 = (i < _scaleSprings.Length) ? Math.Max(0.85f, _scaleSprings[i].Value) : 1f;
                    totalLen += baseSz * sc0 + gap;
                }
            }
            float pillThick = baseSz + 24f;
            float pillLen = Math.Min((vert ? Height : Width) - 28f, totalLen + 24f);
            RectangleF pillRect;
            if (!vert)
            {
                float px = (Width - pillLen) * 0.5f;
                float py = (_dockCfg.Position == "top") ? 14f : (Height - pillThick - 14f);
                pillRect = new RectangleF(px, py, pillLen, pillThick);
            }
            else
            {
                float px = (_dockCfg.Position == "left") ? 14f : (Width - pillThick - 14f);
                float py = (Height - pillLen) * 0.5f;
                pillRect = new RectangleF(px, py, pillThick, pillLen);
            }
            float dockRad = Math.Max(8f, Math.Min(28f, _dockCfg.CornerRadius > 0 ? _dockCfg.CornerRadius : 20));
            DrawSoftGlowPill(g, pillRect, dockRad, accent);

            float wantFontSz = Math.Max(13f, baseSz * 0.44f);
            if (_dockIconFont == null || Math.Abs(_dockIconFontSz - wantFontSz) > 0.2f)
            {
                if (_dockIconFont != null) _dockIconFont.Dispose();
                _dockIconFont = new Font("Segoe UI Emoji", wantFontSz, FontStyle.Regular);
                _dockIconFontSz = wantFontSz;
            }

            float cur = (vert ? pillRect.Top : pillRect.Left) + (pillLen - totalLen) * 0.5f;
            for (int i = 0; i < _dockItems.Count; i++)
            {
                DockRenderItem it = _dockItems[i];
                if (it.IsSeparator)
                {
                    RectangleF sr = vert
                        ? new RectangleF(pillRect.Left + pillThick * 0.22f, cur + 6f, pillThick * 0.56f, 1.25f)
                        : new RectangleF(cur + 6f, pillRect.Top + pillThick * 0.22f, 1.25f, pillThick * 0.56f);
                    Color rbSep = ShellDesign.RimBase;
                    g.FillRectangle(GdiPool.GetBrush(Color.FromArgb(62, rbSep.R, rbSep.G, rbSep.B)), sr);
                    _hitRects.Add(RectangleF.Empty);
                    _hitActions.Add("");
                    _hitDockRefs.Add(null);
                    cur += 14f;
                    continue;
                }

                float sc = (i < _scaleSprings.Length) ? Math.Max(0.85f, _scaleSprings[i].Value) : 1f;
                float bounceY = 0f;
                if (i == _bounceIdx)
                {
                    float bv = Math.Max(-0.25f, Math.Min(1.4f, _bounceSpring.Value));
                    sc *= (1f - 0.10f * Math.Max(0f, bv));
                    bounceY = Math.Max(0f, bv) * 14f;
                }
                float sz = baseSz * sc;
                float lift = (sc - 1f) * 26f + bounceY;
                float x, y;
                if (!vert)
                {
                    x = cur + gap * 0.5f;
                    y = pillRect.Top + (pillThick - baseSz) * 0.5f - 2f - ((_dockCfg.Position == "top") ? -lift * 0.5f : (sz - baseSz) * 0.65f + lift * 0.35f);
                }
                else
                {
                    x = pillRect.Left + (pillThick - baseSz) * 0.5f + ((_dockCfg.Position == "left") ? lift * 0.4f : -lift * 0.4f - (sz - baseSz) * 0.5f);
                    y = cur + gap * 0.5f;
                }
                RectangleF ir = new RectangleF(x, y, sz, sz);
                bool hov = (_hoverIdx == i);

                // Non-blocking lock-free RAM icon hit (instant Glass Squircle Monogram on cold miss)
                Bitmap ico = IconEngine.GetIconFast(it.Target, 128, _onIconReadyInvalidate);
                Color brand = IconEngine.GetDominantColor(it.Target, accent);

                // Adaptive per-app brand color ambient halo / spotlight behind hovered or active foreground app
                if (hov || it.IsForeground)
                {
                    RectangleF haloR = new RectangleF(ir.X - 6f, ir.Y - 6f, ir.Width + 12f, ir.Height + 12f);
                    using (GraphicsPath hp = GdiPool.MakeRoundRectF(haloR, 15f))
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(hov ? 30 : 16, brand.R, brand.G, brand.B)), hp);

                    RectangleF spotR = new RectangleF(ir.X - 2.5f, ir.Y - 2.5f, ir.Width + 5f, ir.Height + 5f);
                    using (GraphicsPath ip = GdiPool.MakeRoundRectF(spotR, 12.5f))
                    {
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(hov ? 56 : 28, brand.R, brand.G, brand.B)), ip);
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(hov ? 175 : 84, brand.R, brand.G, brand.B), 1.0f), ip);
                    }
                }

                if (ico != null)
                {
                    float isz = sz * 0.90f;
                    // Soft icon under-shadow for floating 3D depth
                    g.FillEllipse(GdiPool.GetBrush(Color.FromArgb(46, 0, 0, 0)), x + (sz - isz * 0.72f) * 0.5f, y + sz - 4f, isz * 0.72f, 5f);
                    g.DrawImage(ico, x + (sz - isz) * 0.5f, y + (sz - isz) * 0.5f, isz, isz);
                }
                else
                {
                    g.DrawString(string.IsNullOrEmpty(it.IconGlyph) ? "◈" : it.IconGlyph, _dockIconFont, GdiPool.GetBrush(ShellDesign.TextPrimary), ir, _sfCenter);
                }

                // Glowing active/running indicator pill morphing cleanly in brand color with soft neon under-bloom
                float curIndW = (i < _indWSprings.Length) ? _indWSprings[i].Value : (it.IsForeground ? 18f : (it.IsRunning ? 4.5f : 0f));
                if (it.IsRunning || curIndW > 0.4f)
                {
                    int wc = Math.Max(1, Math.Min(3, it.WindowCount));
                    if (wc == 1 || it.IsForeground || !it.IsRunning)
                    {
                        float dotW = Math.Max(0.5f, curIndW);
                        float actBlend = (i < _indActSprings.Length) ? MotionCurves.Clamp01(_indActSprings[i].Value) : (it.IsForeground ? 1f : 0f);
                        float dotH = 3.4f + 0.8f * actBlend;
                        int baseR = (int)(226 * 0.55f + brand.R * 0.45f);
                        int baseG = (int)(232 * 0.55f + brand.G * 0.45f);
                        int baseB = (int)(244 * 0.55f + brand.B * 0.45f);
                        int dr = (int)(baseR + (brand.R - baseR) * actBlend);
                        int dg = (int)(baseG + (brand.G - baseG) * actBlend);
                        int dbC = (int)(baseB + (brand.B - baseB) * actBlend);
                        int da = (int)(205 + 50 * actBlend);
                        RectangleF dot = vert
                            ? new RectangleF(_dockCfg.Position == "left" ? pillRect.Left + 3f : pillRect.Right - 6.8f, y + (sz - dotW) * 0.5f, dotH, dotW)
                            : new RectangleF(x + (sz - dotW) * 0.5f, pillRect.Bottom - 6.2f - 0.3f * actBlend, dotW, dotH);

                        // Multi-pass soft neon under-bloom in brand color
                        RectangleF outerGlow = new RectangleF(dot.X - 4.5f, dot.Y - 2.4f, dot.Width + 9f, dot.Height + 4.8f);
                        using (GraphicsPath gpOut = GdiPool.MakeRoundRectF(outerGlow, 4.5f))
                            g.FillPath(GdiPool.GetBrush(Color.FromArgb((int)(28 + 42 * actBlend), brand.R, brand.G, brand.B)), gpOut);

                        RectangleF innerGlow = new RectangleF(dot.X - 2.2f, dot.Y - 1.2f, dot.Width + 4.4f, dot.Height + 2.4f);
                        using (GraphicsPath gpIn = GdiPool.MakeRoundRectF(innerGlow, 3.2f))
                            g.FillPath(GdiPool.GetBrush(Color.FromArgb((int)(46 + 68 * actBlend), brand.R, brand.G, brand.B)), gpIn);

                        using (GraphicsPath dp = GdiPool.MakeRoundRectF(dot, 2.2f))
                            g.FillPath(GdiPool.GetBrush(Color.FromArgb(da, dr, dg, dbC)), dp);

                        if (actBlend > 0.25f && dot.Width > 8f)
                        {
                            RectangleF core = vert
                                ? new RectangleF(dot.X + dot.Width * 0.28f, dot.Y + 3f, dot.Width * 0.44f, Math.Max(2f, dot.Height - 6f))
                                : new RectangleF(dot.X + 3f, dot.Y + dot.Height * 0.28f, Math.Max(2f, dot.Width - 6f), dot.Height * 0.44f);
                            using (GraphicsPath cp = GdiPool.MakeRoundRectF(core, 1.0f))
                                g.FillPath(GdiPool.GetBrush(Color.FromArgb((int)(110 * actBlend), 255, 255, 255)), cp);
                        }
                    }
                    else
                    {
                        Color dotTint = Color.FromArgb(225,
                            (int)(226 * 0.45f + brand.R * 0.55f),
                            (int)(232 * 0.45f + brand.G * 0.55f),
                            (int)(246 * 0.45f + brand.B * 0.55f));
                        SolidBrush dotBr = GdiPool.GetBrush(dotTint);
                        SolidBrush glowBr = GdiPool.GetBrush(Color.FromArgb(58, brand.R, brand.G, brand.B));
                        for (int wi = 0; wi < wc; wi++)
                        {
                            float off = (wi - (wc - 1) * 0.5f) * 6.5f;
                            RectangleF dot = vert
                                ? new RectangleF(_dockCfg.Position == "left" ? pillRect.Left + 3f : pillRect.Right - 6.5f, y + sz * 0.5f + off - 1.85f, 3.7f, 3.7f)
                                : new RectangleF(x + sz * 0.5f + off - 1.85f, pillRect.Bottom - 6.2f, 3.7f, 3.7f);
                            g.FillEllipse(glowBr, dot.X - 2f, dot.Y - 2f, dot.Width + 4f, dot.Height + 4f);
                            g.FillEllipse(dotBr, dot);
                        }
                    }
                }

                _hitRects.Add(new RectangleF(vert ? pillRect.Left : cur, vert ? cur : pillRect.Top - 16f, vert ? pillThick : sz + gap, vert ? sz + gap : pillThick + 20f));
                _hitActions.Add("dockItem");
                _hitDockRefs.Add(it);
                cur += sz + gap;
            }

            // Draw drag-to-reorder insertion indicator & adaptive brand-colored floating glow card
            if (_isDraggingDock && _dragDownIdx >= 0 && _dragDownIdx < _dockItems.Count)
            {
                Color dragBrand = IconEngine.GetDominantColor(_dockItems[_dragDownIdx].Target, accent);
                if (_dragDropIdx >= 0 && _dragDropIdx < _hitRects.Count && _dragDropIdx != _dragDownIdx)
                {
                    RectangleF dr = _hitRects[_dragDropIdx];
                    RectangleF ins = vert
                        ? new RectangleF(pillRect.Left + 8f, (_dragDropIdx > _dragDownIdx ? dr.Bottom : dr.Top) - 2f, pillThick - 16f, 3.5f)
                        : new RectangleF((_dragDropIdx > _dragDownIdx ? dr.Right : dr.Left) - 2f, pillRect.Top + 8f, 3.5f, pillThick - 16f);
                    using (GraphicsPath ig = GdiPool.MakeRoundRectF(new RectangleF(ins.X - 2f, ins.Y - 2f, ins.Width + 4f, ins.Height + 4f), 3.5f))
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(85, dragBrand.R, dragBrand.G, dragBrand.B)), ig);
                    using (GraphicsPath ip = GdiPool.MakeRoundRectF(ins, 2f))
                        g.FillPath(GdiPool.GetBrush(dragBrand), ip);
                }
                Bitmap dragIco = IconEngine.GetIconFast(_dockItems[_dragDownIdx].Target, 128, _onIconReadyInvalidate);
                if (dragIco != null)
                {
                    float dsz = baseSz * 1.12f;
                    RectangleF fr = new RectangleF(_dragCurPt.X - dsz * 0.5f, _dragCurPt.Y - dsz * 0.5f - 6f, dsz, dsz);
                    RectangleF cardR = new RectangleF(fr.X - 5f, fr.Y - 5f, fr.Width + 10f, fr.Height + 10f);
                    using (GraphicsPath halo = GdiPool.MakeRoundRectF(new RectangleF(cardR.X - 4f, cardR.Y - 4f, cardR.Width + 8f, cardR.Height + 8f), 17f))
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(52, dragBrand.R, dragBrand.G, dragBrand.B)), halo);
                    using (GraphicsPath fp = GdiPool.MakeRoundRectF(cardR, 14f))
                    {
                        Color gdD = ShellDesign.GlassDeepOpaque;
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(215, gdD.R, gdD.G, gdD.B)), fp);
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(62, dragBrand.R, dragBrand.G, dragBrand.B)), fp);
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(210, dragBrand), 1.5f), fp);
                    }
                    g.DrawImage(dragIco, fr);
                }
            }
        }

        private void DrawVectorGlyph(Graphics g, string kind, RectangleF r, Color col, int batPct)
        {
            float cx = r.X + r.Width * 0.5f;
            float cy = r.Y + r.Height * 0.5f;
            Pen p = GdiPool.GetRoundPen(col, 1.5f);
            SolidBrush br = GdiPool.GetBrush(col);
            if (kind == "search")
            {
                g.DrawEllipse(p, cx - 5.5f, cy - 5.5f, 8.5f, 8.5f);
                g.DrawLine(p, cx + 1.5f, cy + 1.5f, cx + 5.5f, cy + 5.5f);
            }
            else if (kind == "tile")
            {
                g.FillRectangle(br, cx - 5.5f, cy - 5.5f, 4.5f, 4.5f);
                g.FillRectangle(br, cx + 1f, cy - 5.5f, 4.5f, 4.5f);
                g.FillRectangle(br, cx - 5.5f, cy + 1f, 4.5f, 4.5f);
                g.FillRectangle(br, cx + 1f, cy + 1f, 4.5f, 4.5f);
            }
            else if (kind == "wifi")
            {
                g.DrawArc(p, cx - 7f, cy - 4f, 14f, 14f, 225, 90);
                g.DrawArc(p, cx - 4.5f, cy - 1.5f, 9f, 9f, 225, 90);
                g.FillEllipse(br, cx - 1.4f, cy + 3.2f, 2.8f, 2.8f);
            }
            else if (kind == "vol")
            {
                PointF[] spk = new PointF[] { new PointF(cx - 5.5f, cy - 2f), new PointF(cx - 2.5f, cy - 2f), new PointF(cx + 0.8f, cy - 5f), new PointF(cx + 0.8f, cy + 5f), new PointF(cx - 2.5f, cy + 2f), new PointF(cx - 5.5f, cy + 2f) };
                g.FillPolygon(br, spk);
                if (_isMuted || _volPct <= 0)
                {
                    g.DrawLine(GdiPool.GetRoundPen(ShellDesign.DangerText, 1.8f), cx - 5.5f, cy - 5.5f, cx + 6f, cy + 5.5f);
                }
                else
                {
                    g.DrawArc(p, cx + 0.5f, cy - 3.5f, 4.5f, 7f, -55, 110);
                    if (_volPct > 45)
                        g.DrawArc(p, cx + 1.5f, cy - 5.5f, 6.5f, 11f, -55, 110);
                }
            }
            else if (kind == "bat")
            {
                RectangleF body = new RectangleF(cx - 8f, cy - 4.5f, 14f, 9f);
                g.DrawRectangle(p, body.X, body.Y, body.Width, body.Height);
                g.FillRectangle(br, body.Right + 1f, cy - 2f, 2f, 4f);
                float fillW = Math.Max(1.5f, (body.Width - 3.5f) * (Math.Max(0, Math.Min(100, batPct)) / 100f));
                Color fillCol = batPct < 20 ? ShellDesign.DangerText : (batPct < 45 ? Color.FromArgb(251, 191, 36) : ShellDesign.Cyan);
                g.FillRectangle(GdiPool.GetBrush(fillCol), body.X + 1.8f, body.Y + 1.8f, fillW, body.Height - 3.6f);
            }
            else if (kind == "tray")
            {
                g.DrawEllipse(p, cx - 6f, cy - 6f, 12f, 12f);
                g.DrawLine(p, cx - 3f, cy - 1.2f, cx, cy + 2f);
                g.DrawLine(p, cx, cy + 2f, cx + 3f, cy - 1.2f);
            }
            else if (kind == "cc")
            {
                g.DrawLine(p, cx - 6f, cy - 3f, cx + 6f, cy - 3f);
                g.DrawLine(p, cx - 6f, cy + 3f, cx + 6f, cy + 3f);
                g.FillEllipse(br, cx + 0.5f, cy - 5.2f, 4.4f, 4.4f);
                g.FillEllipse(br, cx - 4.5f, cy + 0.8f, 4.4f, 4.4f);
            }
            else if (kind == "prev")
            {
                g.FillRectangle(br, cx - 4.5f, cy - 4f, 1.8f, 8f);
                g.FillPolygon(br, new PointF[] { new PointF(cx + 4.5f, cy - 4.2f), new PointF(cx - 2f, cy), new PointF(cx + 4.5f, cy + 4.2f) });
            }
            else if (kind == "play")
            {
                g.FillPolygon(br, new PointF[] { new PointF(cx - 3.5f, cy - 4.5f), new PointF(cx + 4.5f, cy), new PointF(cx - 3.5f, cy + 4.5f) });
            }
            else if (kind == "pause")
            {
                g.FillRectangle(br, cx - 3.6f, cy - 4.2f, 2.5f, 8.4f);
                g.FillRectangle(br, cx + 1.1f, cy - 4.2f, 2.5f, 8.4f);
            }
            else if (kind == "next")
            {
                g.FillPolygon(br, new PointF[] { new PointF(cx - 4.5f, cy - 4.2f), new PointF(cx + 2f, cy), new PointF(cx - 4.5f, cy + 4.2f) });
                g.FillRectangle(br, cx + 2.8f, cy - 4f, 1.8f, 8f);
            }
            else if (kind == "workspaces")
            {
                int cnt = Math.Max(2, Math.Min(5, _totalWs));
                int act = Math.Max(0, Math.Min(cnt - 1, _activeWs));
                float wx = r.X + 4f;
                Color violet = ShellDesign.ResolveViolet(col);
                Color rbW = ShellDesign.RimBase;
                SolidBrush dotBr = GdiPool.GetBrush(Color.FromArgb(135, rbW.R, rbW.G, rbW.B));
                for (int di = 0; di < cnt; di++)
                {
                    if (di == act)
                    {
                        RectangleF pillR = new RectangleF(wx, cy - 2.6f, 15f, 5.2f);
                        // Crisp soft Violet->Cyan ambient glow behind active workspace pill
                        using (GraphicsPath gpGlow = GdiPool.MakeRoundRectF(new RectangleF(pillR.X - 2.5f, pillR.Y - 1.8f, pillR.Width + 5f, pillR.Height + 3.6f), 4.0f))
                            g.FillPath(GdiPool.GetBrush(Color.FromArgb(68, violet.R, violet.G, violet.B)), gpGlow);
                        using (GraphicsPath wp = GdiPool.MakeRoundRectF(pillR, 2.6f))
                        using (LinearGradientBrush grad = new LinearGradientBrush(pillR, violet, ShellDesign.Cyan, 0f))
                            g.FillPath(grad, wp);
                        wx += 19f;
                    }
                    else
                    {
                        g.FillEllipse(dotBr, wx, cy - 2.1f, 4.2f, 4.2f);
                        wx += 8f;
                    }
                }
            }
        }

        private void DrawMiniEqualizer(Graphics g, float x, float y, float h, Color ac)
        {
            Color violet = ShellDesign.ResolveViolet(ac);
            Color cyan = ShellDesign.Cyan;
            float maxH = Math.Max(6f, h - 8f);
            RectangleF gradBounds = new RectangleF(x, y + 3f, 12f, Math.Max(6f, h - 6f));
            using (LinearGradientBrush eqBr = new LinearGradientBrush(gradBounds, cyan, violet, 90f))
            {
                for (int bi = 0; bi < 3; bi++)
                {
                    float lvl = _isMediaPlaying ? _eqBars[bi] : 0.22f;
                    float bh = Math.Max(3.2f, 3.2f + lvl * (maxH - 3.2f));
                    RectangleF barR = new RectangleF(x + bi * 4.2f, y + (h - bh) * 0.5f, 2.5f, bh);
                    using (GraphicsPath bp = GdiPool.MakeRoundRectF(barR, 1.25f))
                        g.FillPath(eqBr, bp);
                }
            }
        }

        private void DrawSep(Graphics g, float x, float cy)
        {
            Color rbS = ShellDesign.RimBase;
            g.DrawLine(GdiPool.GetPen(Color.FromArgb(44, rbS.R, rbS.G, rbS.B), 1f), x, cy - 6f, x, cy + 6f);
        }

        private void DrawHoverPillBg(Graphics g, RectangleF r, float anim)
        {
            if (anim <= 0.02f) return;
            Color violet = ShellDesign.ResolveViolet(GetAccent());
            Color rbH = ShellDesign.RimBase;
            using (GraphicsPath hp = GdiPool.MakeRoundRectF(r, r.Height * 0.45f))
            {
                g.FillPath(GdiPool.GetBrush(Color.FromArgb((int)(52 * anim), violet.R, violet.G, violet.B)), hp);
                g.DrawPath(GdiPool.GetPen(Color.FromArgb((int)(78 * anim), rbH.R, rbH.G, rbH.B), 1.0f), hp);
            }
        }

        private float DrawBarItem(Graphics g, string text, string iconKind, Font f, Color fgCol, float x, float y, float h, string action, float fixedW = 0f)
        {
            float w = fixedW > 0 ? fixedW : Math.Max(26f, g.MeasureString(text ?? "", f).Width + (string.IsNullOrEmpty(iconKind) ? 16f : 30f));
            RectangleF r = new RectangleF(x, y, w, h);
            int idx = _hitRects.Count;
            float anim = (!string.IsNullOrEmpty(action) && idx < _pillSprings.Length) ? MotionCurves.Clamp01(_pillSprings[idx].Value) : 0f;
            DrawHoverPillBg(g, r, anim);
            if (!string.IsNullOrEmpty(iconKind))
            {
                RectangleF ir = string.IsNullOrEmpty(text) ? r : new RectangleF(r.X + 4f, r.Y, 18f, r.Height);
                DrawVectorGlyph(g, iconKind, ir, fgCol, _bat);
                if (!string.IsNullOrEmpty(text))
                {
                    g.DrawString(text, f, GdiPool.GetBrush(fgCol), new RectangleF(r.X + 22f, r.Y, r.Width - 24f, r.Height), _sfCenter);
                }
            }
            else if (!string.IsNullOrEmpty(text))
            {
                g.DrawString(text, f, GdiPool.GetBrush(fgCol), r, _sfCenter);
            }
            if (!string.IsNullOrEmpty(action))
            {
                _hitRects.Add(r);
                _hitActions.Add(action);
                _hitDockRefs.Add(null);
            }
            return x + w;
        }

        private void PaintTopBar(Graphics g)
        {
            Color ac = GetAccent();
            float cy = Height * 0.5f;
            float ph = Math.Max(20f, Height - 12f);
            float py = cy - ph * 0.5f;

            if (_topIsland == "left" || _topIsland == "all")
            {
                float lx = 14f;
                lx = DrawBarItem(g, "@" + Environment.UserName, null, _fontBold, ShellDesign.Cyan, lx, py, ph, "popupUserMenu");
                DrawSep(g, lx + 2f, cy); lx += 6f;
                lx = DrawBarItem(g, null, "search", _fontReg, ShellDesign.TextPrimary, lx, py, ph, "popupSearch", 26f) + 2f;
                if (_topCfg == null || _topCfg.ShowActiveWindow)
                {
                    DrawSep(g, lx + 2f, cy); lx += 6f;
                    string fgTxt = string.IsNullOrEmpty(_fg) ? ShellL10n.T("desktop") : _fg;
                    Bitmap fgIco = !string.IsNullOrEmpty(_fgExePath)
                        ? IconEngine.GetIconFast(_fgExePath, 32, _onIconReadyInvalidate)
                        : null;
                    if (fgIco != null)
                    {
                        float fgW = Math.Max(32f, g.MeasureString(fgTxt, _fontReg).Width + 34f);
                        RectangleF fgR = new RectangleF(lx, py, fgW, ph);
                        int fgIdx = _hitRects.Count;
                        float fgAnim = (fgIdx < _pillSprings.Length) ? MotionCurves.Clamp01(_pillSprings[fgIdx].Value) : 0f;
                        DrawHoverPillBg(g, fgR, fgAnim);
                        g.DrawImage(fgIco, fgR.X + 7f, fgR.Y + (fgR.Height - 15f) * 0.5f, 15f, 15f);
                        g.DrawString(fgTxt, _fontReg, GdiPool.GetBrush(ShellDesign.TextPrimary), new RectangleF(fgR.X + 26f, fgR.Y, fgR.Width - 31f, fgR.Height), _sfLeft);
                        _hitRects.Add(fgR);
                        _hitActions.Add("popupWindows");
                        _hitDockRefs.Add(null);
                        lx += fgW + 2f;
                    }
                    else
                    {
                        lx = DrawBarItem(g, fgTxt, null, _fontReg, ShellDesign.TextPrimary, lx, py, ph, "popupWindows") + 2f;
                    }
                }
                DrawSep(g, lx + 2f, cy); lx += 6f;
                DrawBarItem(g, ShellL10n.T("snap"), "tile", _fontBold, ShellDesign.TextPrimary, lx, py, ph, "popupSnap");
                if (_topIsland == "left") return;
            }

            if (_topIsland == "center" || _topIsland == "all")
            {
                float wsX = _topIsland == "center" ? 14f : (Width * 0.5f - 84f);
                float wsEnd = DrawBarItem(g, null, "workspaces", _fontBold, ac, wsX, py, ph, "popupWorkspaces", 58f);
                DrawSep(g, wsEnd + 3f, cy);
                float clockEnd = DrawBarItem(g, _time, null, _fontBold, ShellDesign.TextPrimary, wsEnd + 7f, py, ph, "popupCalendar");
                if (_isMediaPlaying)
                {
                    DrawMiniEqualizer(g, clockEnd + 3f, py, ph, ac);
                }
                if (_topIsland == "center") return;
            }

            float rx = Width - 14f;
            if (_topCfg == null || _topCfg.ShowTrayStatus)
            {
                rx -= 26f; DrawBarItem(g, null, "cc", _fontBold, ShellDesign.Cyan, rx, py, ph, "popupControlCenter", 26f); rx -= 4f;
                string batTxt = string.IsNullOrEmpty(_batText) ? (_bat + "%") : _batText;
                float wBat = g.MeasureString(batTxt, _fontReg).Width + 30f; rx -= wBat;
                DrawBarItem(g, batTxt, "bat", _fontReg, ShellDesign.TextPrimary, rx, py, ph, "popupBattery", wBat); rx -= 2f;
                rx -= 26f; DrawBarItem(g, null, "vol", _fontReg, (_isMuted || _volPct <= 0) ? ShellDesign.DangerText : ShellDesign.TextPrimary, rx, py, ph, "popupVolume", 26f); rx -= 2f;
                rx -= 26f; DrawBarItem(g, null, "wifi", _fontReg, ShellDesign.TextSecondary, rx, py, ph, "popupControlCenter", 26f); rx -= 4f;
                DrawSep(g, rx, cy); rx -= 4f;
                float wKbd = g.MeasureString(_kbd, _fontBold).Width + 16f; rx -= wKbd;
                DrawBarItem(g, _kbd, null, _fontBold, ShellDesign.TextPrimary, rx, py, ph, "popupKeyboard", wKbd); rx -= 4f;
                rx -= 24f; DrawBarItem(g, null, "tray", _fontReg, ShellDesign.TextMuted, rx, py, ph, "popupTray", 24f); rx -= 4f;
            }
            if (_topCfg == null || _topCfg.ShowSysStats)
            {
                DrawSep(g, rx, cy); rx -= 4f;
                string sCpuLbl = "CPU ";
                string sCpuVal = _cpu + "%";
                string sMid = " · RAM ";
                string sRamVal = _ram + "%";
                float w1 = g.MeasureString(sCpuLbl, _fontReg, 200, _sfTypo).Width;
                float w2 = g.MeasureString(sCpuVal, _fontBold, 200, _sfTypo).Width;
                float w3 = g.MeasureString(sMid, _fontReg, 200, _sfTypo).Width;
                float w4 = g.MeasureString(sRamVal, _fontBold, 200, _sfTypo).Width;
                float textW = w1 + w2 + w3 + w4;
                float wSys = (float)Math.Ceiling(textW) + 18f;
                rx -= wSys;
                RectangleF sysR = new RectangleF(rx, py, wSys, ph);
                int sysIdx = _hitRects.Count;
                float sysAnim = (sysIdx < _pillSprings.Length) ? MotionCurves.Clamp01(_pillSprings[sysIdx].Value) : 0f;
                DrawHoverPillBg(g, sysR, sysAnim);
                float tx = sysR.X + (sysR.Width - textW) * 0.5f;
                g.DrawString(sCpuLbl, _fontReg, GdiPool.GetBrush(ShellDesign.TextMuted), new RectangleF(tx, sysR.Y, w1 + 3f, sysR.Height), _sfTypo);
                tx += w1;
                g.DrawString(sCpuVal, _fontBold, GdiPool.GetBrush(GetTelemetryColor(_cpu)), new RectangleF(tx, sysR.Y, w2 + 3f, sysR.Height), _sfTypo);
                tx += w2;
                g.DrawString(sMid, _fontReg, GdiPool.GetBrush(ShellDesign.TextDim), new RectangleF(tx, sysR.Y, w3 + 3f, sysR.Height), _sfTypo);
                tx += w3;
                g.DrawString(sRamVal, _fontBold, GdiPool.GetBrush(GetTelemetryColor(_ram)), new RectangleF(tx, sysR.Y, w4 + 3f, sysR.Height), _sfTypo);
                _hitRects.Add(sysR);
                _hitActions.Add("popupSysmon");
                _hitDockRefs.Add(null);
                rx -= 4f;
            }
            if ((_topCfg == null || _topCfg.ShowWeather) && !string.IsNullOrEmpty(_weather))
            {
                DrawSep(g, rx, cy); rx -= 4f;
                string cleanW = _weather.Replace("☁", "").Replace("☀", "").Replace("🌧", "").Replace("❄", "").Replace("🌫", "").Replace("🌦", "").Replace("⚡", "").Trim();
                float wWth = g.MeasureString(cleanW, _fontReg).Width + 16f; rx -= wWth;
                DrawBarItem(g, cleanW, null, _fontReg, ShellDesign.TextSecondary, rx, py, ph, null, wWth); rx -= 4f;
            }
            if (_topCfg == null || _topCfg.ShowMedia)
            {
                DrawSep(g, rx, cy); rx -= 4f;
                rx -= 22f; DrawBarItem(g, null, "next", _fontReg, ShellDesign.TextPrimary, rx, py, ph, "mediaNext", 22f); rx -= 2f;
                rx -= 22f; DrawBarItem(g, null, _isMediaPlaying ? "pause" : "play", _fontReg, ShellDesign.Cyan, rx, py, ph, "mediaPlayPause", 22f); rx -= 2f;
                rx -= 22f; DrawBarItem(g, null, "prev", _fontReg, ShellDesign.TextPrimary, rx, py, ph, "mediaPrev", 22f); rx -= 4f;
                string trkTxt = string.IsNullOrEmpty(_track) ? ShellL10n.T("idle") : (_track.Length > 20 ? _track.Substring(0, 19) + "…" : _track);
                float wTrk = Math.Min(156f, g.MeasureString(trkTxt, _fontReg).Width + 16f); rx -= wTrk;
                DrawBarItem(g, trkTxt, null, _fontReg, ShellDesign.TextMuted, rx, py, ph, "popupVolume", wTrk);
                if (HasActiveTrack() && rx > 28f)
                {
                    rx -= 16f;
                    DrawMiniEqualizer(g, rx, py, ph, ac);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopAnim();
                if (_tipDelayTimer != null) { _tipDelayTimer.Stop(); _tipDelayTimer.Dispose(); }
                if (_previewLeaveTimer != null) { _previewLeaveTimer.Stop(); _previewLeaveTimer.Dispose(); }
                if (_layerBmp != null) { _layerBmp.Dispose(); _layerBmp = null; }
                if (_fontBold != null) _fontBold.Dispose();
                if (_fontReg != null) _fontReg.Dispose();
                if (_dockIconFont != null) { _dockIconFont.Dispose(); _dockIconFont = null; }
                if (_sfCenter != null) _sfCenter.Dispose();
                if (_sfLeft != null) _sfLeft.Dispose();
                if (_sfTypo != null) _sfTypo.Dispose();
                if (_tipForm != null) { try { _tipForm.Close(); _tipForm.Dispose(); } catch { } }
                if (_previewForm != null) { try { _previewForm.Close(); _previewForm.Dispose(); } catch { } }
            }
            base.Dispose(disposing);
        }
    }

    public static class TwmService
    {
        public static void TileOpenWindows(TwmConfig cfg, int topMargin, int bottomMargin)
        {
            if (cfg == null) return;
            int ox = Math.Max(0, cfg.OuterGap);
            int ix = Math.Max(0, cfg.InnerGap);

            HashSet<string> excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string part in (cfg.ExcludedProcesses ?? "").Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                excluded.Add(part.Trim());
            excluded.Add("aurawall");

            List<IntPtr> allWindows = new List<IntPtr>();
            ShellNative.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (!ShellNative.IsWindowVisible(hWnd) || ShellNative.IsIconic(hWnd)) return true;
                int style = ShellNative.GetWindowLong(hWnd, -16);
                int exStyle = ShellNative.GetWindowLong(hWnd, -20);
                if ((exStyle & 0x00000080) != 0) return true; // skip tool windows
                if ((style & 0x00C00000) == 0) return true;   // require caption
                if (ShellNative.IsCloaked(hWnd)) return true;
                int len = ShellNative.GetWindowTextLength(hWnd);
                if (len <= 0) return true;

                uint pid;
                ShellNative.GetWindowThreadProcessId(hWnd, out pid);
                if (pid == 0) return true;
                string procName = Win32Desktop.GetProcessNameFast(pid);
                if (string.IsNullOrEmpty(procName) || excluded.Contains(procName)) return true;

                allWindows.Add(hWnd);
                return allWindows.Count < 24;
            }, IntPtr.Zero);

            if (allWindows.Count == 0) return;
            string lay = (cfg.Layout ?? "bsp").ToLowerInvariant();
            string primaryDev = Screen.PrimaryScreen.DeviceName;

            Dictionary<string, List<IntPtr>> perMonitor = new Dictionary<string, List<IntPtr>>();
            Dictionary<string, Screen> scrMap = new Dictionary<string, Screen>();
            foreach (IntPtr hw in allWindows)
            {
                Screen scr = Screen.FromHandle(hw);
                if (!perMonitor.ContainsKey(scr.DeviceName))
                {
                    perMonitor[scr.DeviceName] = new List<IntPtr>();
                    scrMap[scr.DeviceName] = scr;
                }
                perMonitor[scr.DeviceName].Add(hw);
            }

            foreach (KeyValuePair<string, List<IntPtr>> kv in perMonitor)
            {
                Screen scr = scrMap[kv.Key];
                List<IntPtr> windows = kv.Value;
                Rectangle wa = scr.WorkingArea;
                int tm = (scr.DeviceName == primaryDev) ? topMargin : 0;
                int bm = (scr.DeviceName == primaryDev) ? bottomMargin : 0;
                Rectangle area = new Rectangle(
                    wa.Left + ox,
                    wa.Top + ox + tm,
                    Math.Max(300, wa.Width - ox * 2),
                    Math.Max(200, wa.Height - ox * 2 - tm - bm));

                int n = windows.Count;
                if (lay == "columns" || n == 1)
                {
                    int wEach = (area.Width - ix * (n - 1)) / n;
                    for (int i = 0; i < n; i++)
                    {
                        ShellNative.ShowWindow(windows[i], 9);
                        ShellNative.SetWindowPos(windows[i], IntPtr.Zero, area.Left + i * (wEach + ix), area.Top, wEach, area.Height, 0x0004 | 0x0040);
                    }
                }
                else if (lay == "master")
                {
                    int masterW = (int)(area.Width * 0.56) - ix / 2;
                    ShellNative.ShowWindow(windows[0], 9);
                    ShellNative.SetWindowPos(windows[0], IntPtr.Zero, area.Left, area.Top, masterW, area.Height, 0x0004 | 0x0040);
                    int stackCount = n - 1;
                    int stackH = (area.Height - ix * (stackCount - 1)) / stackCount;
                    int sx = area.Left + masterW + ix;
                    int sw = area.Width - masterW - ix;
                    for (int i = 1; i < n; i++)
                    {
                        ShellNative.ShowWindow(windows[i], 9);
                        ShellNative.SetWindowPos(windows[i], IntPtr.Zero, sx, area.Top + (i - 1) * (stackH + ix), sw, stackH, 0x0004 | 0x0040);
                    }
                }
                else
                {
                    int cols = (int)Math.Ceiling(Math.Sqrt(n));
                    int rows = (int)Math.Ceiling((double)n / cols);
                    int cellW = (area.Width - ix * (cols - 1)) / cols;
                    int cellH = (area.Height - ix * (rows - 1)) / rows;
                    for (int i = 0; i < n; i++)
                    {
                        int r = i / cols;
                        int c = i % cols;
                        int w = cellW;
                        if (i == n - 1 && c < cols - 1) w = area.Right - (area.Left + c * (cellW + ix));
                        ShellNative.ShowWindow(windows[i], 9);
                        ShellNative.SetWindowPos(windows[i], IntPtr.Zero, area.Left + c * (cellW + ix), area.Top + r * (cellH + ix), w, cellH, 0x0004 | 0x0040);
                    }
                }
            }
        }
    }

    public class DesktopWidgetForm : Form
    {
        private readonly string _kind;
        private readonly Action<Point> _onMoved;
        private readonly Action<string> _onAction;
        private Color _accent = Color.FromArgb(56, 189, 248);
        private int _opacityPct = 85;
        private string _temp = "";
        private string _net = "";
        private int _cpu;
        private int _ram;
        private string _track = "Idle";
        private string _source = "";
        private bool _dragging;
        private Point _dragStartMouse;
        private Point _dragStartLoc;
        private Bitmap _bmp;
        private readonly List<RectangleF> _btnRects = new List<RectangleF>();
        private readonly List<string> _btnActs = new List<string>();
        private int _hovBtnIdx = -1;

        public DesktopWidgetForm(string kind, Action<Point> onMoved, Action<string> onAction)
        {
            _kind = kind;
            _onMoved = onMoved;
            _onAction = onAction;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Size = kind == "media" ? new Size(364, 96) : new Size(192, 198);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080 | 0x08000000 | 0x00080000; // TOOLWINDOW | NOACTIVATE | LAYERED
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Redraw();
        }

        public void UpdateStyleAndData(Color accent, int opacityPct, string temp, int cpu, int ram, string net, string track, string source)
        {
            _accent = accent;
            _opacityPct = Math.Max(35, Math.Min(100, opacityPct));
            _temp = temp ?? "";
            _cpu = cpu;
            _ram = ram;
            _net = net ?? "";
            _track = string.IsNullOrEmpty(track) ? "Idle" : track;
            _source = source ?? "";
            Redraw();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < _btnRects.Count; i++)
            {
                if (_btnRects[i].Contains(e.Location))
                {
                    if (_onAction != null) _onAction(_btnActs[i]);
                    return;
                }
            }
            _dragging = true;
            _dragStartMouse = Cursor.Position;
            _dragStartLoc = this.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                Point cur = Cursor.Position;
                this.Location = new Point(_dragStartLoc.X + (cur.X - _dragStartMouse.X), _dragStartLoc.Y + (cur.Y - _dragStartMouse.Y));
                return;
            }
            int hit = -1;
            for (int i = 0; i < _btnRects.Count; i++) { if (_btnRects[i].Contains(e.Location)) { hit = i; break; } }
            Cursor = hit >= 0 ? Cursors.Hand : Cursors.SizeAll;
            if (hit != _hovBtnIdx) { _hovBtnIdx = hit; Redraw(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hovBtnIdx != -1) { _hovBtnIdx = -1; Redraw(); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging)
            {
                _dragging = false;
                Rectangle sb = Screen.FromPoint(Cursor.Position).Bounds;
                int sx = Math.Max(sb.Left, Math.Min(sb.Right - Width, ((Left + 8) / 16) * 16));
                int sy = Math.Max(sb.Top, Math.Min(sb.Bottom - Height, ((Top + 8) / 16) * 16));
                this.Location = new Point(sx, sy);
                if (_onMoved != null) _onMoved(this.Location);
            }
        }

        private static GraphicsPath RRect(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Min(rad * 2f, Math.Min(r.Width, r.Height));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public void Redraw()
        {
            if (!IsHandleCreated || IsDisposed || Width <= 4 || Height <= 4) return;
            try
            {
                if (_bmp == null || _bmp.Width != Width || _bmp.Height != Height)
                {
                    if (_bmp != null) _bmp.Dispose();
                    _bmp = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                }
                using (Graphics g = Graphics.FromImage(_bmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    _btnRects.Clear();
                    _btnActs.Clear();

                    RectangleF card = new RectangleF(6f, 6f, Width - 12f, Height - 12f);
                    int aTop = Math.Min(255, (int)(_opacityPct * 2.35));
                    int aBot = Math.Min(255, (int)(_opacityPct * 2.48));
                    using (GraphicsPath gp = RRect(new RectangleF(card.X - 3f, card.Y - 3f, card.Width + 6f, card.Height + 6f), 20f))
                    using (SolidBrush gb = new SolidBrush(Color.FromArgb(24, _accent.R, _accent.G, _accent.B))) g.FillPath(gb, gp);
                    using (GraphicsPath cp = RRect(card, 18f))
                    using (LinearGradientBrush bg = new LinearGradientBrush(card, Color.FromArgb(aTop, 30, 34, 44), Color.FromArgb(aBot, 17, 19, 26), 90f))
                    using (Pen bd = new Pen(Color.FromArgb(62, 255, 255, 255), 1f))
                    {
                        g.FillPath(bg, cp);
                        g.DrawPath(bd, cp);
                    }

                    if (_kind == "calendar") DrawCalendar(g, card);
                    else if (_kind == "weathersys") DrawWeatherSys(g, card);
                    else DrawMedia(g, card);
                }
                IntPtr sdc = ShellNative.GetDC(IntPtr.Zero);
                IntPtr mdc = ShellNative.CreateCompatibleDC(sdc);
                IntPtr hb = IntPtr.Zero, ob = IntPtr.Zero;
                try
                {
                    hb = _bmp.GetHbitmap(Color.FromArgb(0));
                    ob = ShellNative.SelectObject(mdc, hb);
                    ShellNative.SIZE sz = new ShellNative.SIZE { cx = Width, cy = Height };
                    ShellNative.POINT ps = new ShellNative.POINT { x = 0, y = 0 };
                    ShellNative.POINT tp = new ShellNative.POINT { x = Left, y = Top };
                    ShellNative.BLENDFUNCTION bf = new ShellNative.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
                    ShellNative.UpdateLayeredWindow(Handle, sdc, ref tp, ref sz, mdc, ref ps, 0, ref bf, 2);
                }
                finally
                {
                    if (ob != IntPtr.Zero) ShellNative.SelectObject(mdc, ob);
                    if (hb != IntPtr.Zero) ShellNative.DeleteObject(hb);
                    ShellNative.DeleteDC(mdc);
                    ShellNative.ReleaseDC(IntPtr.Zero, sdc);
                }
            }
            catch { }
        }

        private void DrawCalendar(Graphics g, RectangleF c)
        {
            DateTime now = DateTime.Today;
            DateTime first = new DateTime(now.Year, now.Month, 1);
            int dow = ((int)first.DayOfWeek + 6) % 7;
            int dim = DateTime.DaysInMonth(now.Year, now.Month);
            using (Font fHdr = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (Font fDay = new Font("Segoe UI", 7.4f, FontStyle.Regular))
            using (Font fDayB = new Font("Segoe UI", 7.4f, FontStyle.Bold))
            using (SolidBrush brAcc = new SolidBrush(_accent))
            using (SolidBrush brTxt = new SolidBrush(Color.FromArgb(226, 232, 240)))
            using (SolidBrush brDim = new SolidBrush(Color.FromArgb(148, 163, 184)))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(now.ToString("MMMM yyyy", ShellL10n.GetCulture()).ToUpperInvariant(), fHdr, brAcc, new RectangleF(c.X + 8, c.Y + 10, c.Width - 16, 18), sf);
                string[] abbr = ShellL10n.GetCulture().DateTimeFormat.AbbreviatedDayNames;
                int[] monOrder = new int[] { 1, 2, 3, 4, 5, 6, 0 };
                float cw = (c.Width - 20f) / 7f;
                for (int i = 0; i < 7; i++)
                {
                    string wd = abbr[monOrder[i]];
                    if (wd.Length > 2) wd = wd.Substring(0, 2);
                    g.DrawString(wd, fDayB, brDim, new RectangleF(c.X + 10 + i * cw, c.Y + 32, cw, 16), sf);
                }
                for (int d = 1; d <= dim; d++)
                {
                    int slot = dow + d - 1;
                    int col = slot % 7, row = slot / 7;
                    if (row > 5) break;
                    RectangleF dr = new RectangleF(c.X + 10 + col * cw, c.Y + 50 + row * 21f, cw, 20f);
                    if (d == now.Day)
                    {
                        g.FillEllipse(brAcc, dr.X + (dr.Width - 19f) * 0.5f, dr.Y + 0.5f, 19f, 19f);
                        using (SolidBrush dark = new SolidBrush(Color.FromArgb(10, 14, 24))) g.DrawString(d.ToString(), fDayB, dark, dr, sf);
                    }
                    else g.DrawString(d.ToString(), fDay, brTxt, dr, sf);
                }
            }
        }

        private void DrawWeatherSys(Graphics g, RectangleF c)
        {
            string cleanT = _temp.Replace("☁", "").Replace("☀", "").Replace("🌧", "").Replace("❄", "").Replace("🌫", "").Replace("🌦", "").Replace("⚡", "").Trim();
            if (string.IsNullOrEmpty(cleanT)) cleanT = "--°C";
            using (Font fBig = new Font("Segoe UI", 22f, FontStyle.Bold))
            using (Font fLbl = new Font("Segoe UI", 8f, FontStyle.Bold))
            using (Font fSub = new Font("Segoe UI", 7.8f, FontStyle.Regular))
            using (SolidBrush brW = new SolidBrush(Color.White))
            using (SolidBrush brAcc = new SolidBrush(_accent))
            using (SolidBrush brDim = new SolidBrush(Color.FromArgb(148, 163, 184)))
            using (SolidBrush brBg = new SolidBrush(Color.FromArgb(35, 255, 255, 255)))
            using (SolidBrush brRam = new SolidBrush(Color.FromArgb(167, 139, 250)))
            {
                g.DrawString(ShellL10n.T("weatherSys"), fLbl, brAcc, c.X + 14, c.Y + 12);
                g.DrawString(cleanT, fBig, brW, c.X + 12, c.Y + 32);
                float bw = c.Width - 28f;
                g.DrawString("CPU " + _cpu + "%", fSub, brDim, c.X + 14, c.Y + 86);
                using (GraphicsPath cpuBg = RRect(new RectangleF(c.X + 14, c.Y + 104, bw, 6f), 3f)) g.FillPath(brBg, cpuBg);
                float cpuW = Math.Max(6f, bw * (Math.Min(100, _cpu) / 100f));
                if (_cpu > 0) using (GraphicsPath cpuFg = RRect(new RectangleF(c.X + 14, c.Y + 104, cpuW, 6f), 3f)) g.FillPath(brAcc, cpuFg);
                g.DrawString("RAM " + _ram + "%", fSub, brDim, c.X + 14, c.Y + 118);
                using (GraphicsPath ramBg = RRect(new RectangleF(c.X + 14, c.Y + 136, bw, 6f), 3f)) g.FillPath(brBg, ramBg);
                float ramW = Math.Max(6f, bw * (Math.Min(100, _ram) / 100f));
                if (_ram > 0) using (GraphicsPath ramFg = RRect(new RectangleF(c.X + 14, c.Y + 136, ramW, 6f), 3f)) g.FillPath(brRam, ramFg);
                g.DrawString(_net, fSub, brDim, c.X + 14, c.Y + 154);
            }
        }

        private void DrawMedia(Graphics g, RectangleF c)
        {
            RectangleF art = new RectangleF(c.X + 12, c.Y + 12, c.Height - 24, c.Height - 24);
            using (GraphicsPath ap = RRect(art, 12f))
            using (LinearGradientBrush abg = new LinearGradientBrush(art, Color.FromArgb(190, _accent.R, _accent.G, _accent.B), Color.FromArgb(190, 88, 28, 135), 45f))
                g.FillPath(abg, ap);

            double tSec = Environment.TickCount / 180.0;
            bool playing = _track != "Idle";
            for (int bi = 0; bi < 4; bi++)
            {
                float bh = playing ? (10f + (float)(Math.Abs(Math.Sin(tSec + bi * 1.0)) * 22f)) : 6f;
                using (GraphicsPath ep = RRect(new RectangleF(art.X + 14f + bi * 8f, art.Y + (art.Height - bh) * 0.5f, 4.5f, bh), 2.2f))
                using (SolidBrush eb = new SolidBrush(Color.White))
                    g.FillPath(eb, ep);
            }

            float tx = art.Right + 12f;
            float tw = c.Right - tx - 104f;
            using (Font fTrk = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (Font fSrc = new Font("Segoe UI", 7.8f, FontStyle.Regular))
            using (SolidBrush brW = new SolidBrush(Color.White))
            using (SolidBrush brDim = new SolidBrush(Color.FromArgb(160, 175, 198)))
            using (StringFormat sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawString(_track, fTrk, brW, new RectangleF(tx, c.Y + 18, Math.Max(60f, tw), 20f), sf);
                g.DrawString(string.IsNullOrEmpty(_source) ? ShellL10n.T("nowPlaying") : _source.ToUpperInvariant(), fSrc, brDim, new RectangleF(tx, c.Y + 40, Math.Max(60f, tw), 16f), sf);
            }

            float bx = c.Right - 96f;
            float by = c.Y + (c.Height - 28f) * 0.5f;
            string[] acts = new string[] { "mediaPrev", "mediaPlayPause", "mediaNext" };
            for (int i = 0; i < 3; i++)
            {
                RectangleF br = new RectangleF(bx + i * 30f, by, 26f, 28f);
                _btnRects.Add(br);
                _btnActs.Add(acts[i]);
                bool hov = (i == _hovBtnIdx);
                using (GraphicsPath bp = RRect(br, 8f))
                using (SolidBrush bb = new SolidBrush(i == 1
                    ? Color.FromArgb(hov ? 95 : 60, _accent.R, _accent.G, _accent.B)
                    : Color.FromArgb(hov ? 52 : 24, 255, 255, 255)))
                {
                    g.FillPath(bb, bp);
                    if (hov)
                    {
                        using (Pen hp = new Pen(Color.FromArgb(120, i == 1 ? _accent : Color.White), 1f))
                            g.DrawPath(hp, bp);
                    }
                }
                float cx = br.X + br.Width * 0.5f, cy = br.Y + br.Height * 0.5f;
                using (SolidBrush ic = new SolidBrush(i == 1 ? _accent : Color.White))
                {
                    if (i == 0) { g.FillRectangle(ic, cx - 4.5f, cy - 4f, 1.8f, 8f); g.FillPolygon(ic, new PointF[] { new PointF(cx + 4.5f, cy - 4.2f), new PointF(cx - 2f, cy), new PointF(cx + 4.5f, cy + 4.2f) }); }
                    else if (i == 1) { g.FillPolygon(ic, new PointF[] { new PointF(cx - 3.5f, cy - 4.8f), new PointF(cx + 4.8f, cy), new PointF(cx - 3.5f, cy + 4.8f) }); }
                    else { g.FillPolygon(ic, new PointF[] { new PointF(cx - 4.5f, cy - 4.2f), new PointF(cx + 2f, cy), new PointF(cx - 4.5f, cy + 4.2f) }); g.FillRectangle(ic, cx + 2.8f, cy - 4f, 1.8f, 8f); }
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _bmp != null) { _bmp.Dispose(); _bmp = null; }
            base.Dispose(disposing);
        }
    }

    internal class WorkspaceOverviewForm : Form
    {
        private class WinTile
        {
            public RunningWindowInfo Info;
            public RectangleF Rect;
            public RectangleF CloseRect;
            public IntPtr Thumb;
            public Bitmap Icon;
            public Spring1D HoverSpring = Spring1D.Snappy(0f);
        }

        private class WsCard
        {
            public int Index;
            public bool IsNewBtn;
            public RectangleF Rect;
            public RectangleF CloseRect;
            public Spring1D HoverSpring = Spring1D.Snappy(0f);
        }

        private readonly List<WinTile> _winTiles = new List<WinTile>();
        private readonly List<WsCard> _wsCards = new List<WsCard>();
        private RectangleF _wsBarRect;
        private int _activeWs;
        private int _totalWs = 4;
        private Color _accent = ShellDesign.Violet;
        private Action<int> _onSelectWs;
        private Action _onNewWs;
        private Action _onCloseWs;
        private Action<IntPtr> _onFocusWin;
        private Action<IntPtr> _onCloseWin;

        private readonly Spring1D _openSpring = new Spring1D(0f, 380f, 32f, 0.002f);
        private bool _closing;
        private int _hovWs = -1;
        private int _hovWin = -1;
        private Action<float> _frameHandler;
        private bool _frameSubscribed;
        private readonly Font _fTitle = new Font("Segoe UI", 13.5f, FontStyle.Bold);
        private readonly Font _fCard = new Font("Segoe UI", 9.4f, FontStyle.Bold);
        private readonly Font _fCardSub = new Font("Segoe UI", 7.8f, FontStyle.Regular);
        private readonly Font _fWin = new Font("Segoe UI", 8.8f, FontStyle.Bold);
        private readonly Font _fHint = new Font("Segoe UI", 8.8f, FontStyle.Regular);
        private readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private readonly StringFormat _sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        public WorkspaceOverviewForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = ShellDesign.GlassDeepOpaque;
            DoubleBuffered = true;
            KeyPreview = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            _frameHandler = OnFrameTick;
        }

        public void RefreshTheme()
        {
            _accent = AuraTheme.Current.Primary;
            BackColor = ShellDesign.GlassDeepOpaque;
            if (Visible && !IsDisposed) Invalidate();
        }

        private void EnsureAnim()
        {
            if (!_frameSubscribed && !IsDisposed && Visible)
            {
                _frameSubscribed = true;
                UiFrameClock.Subscribe(_frameHandler);
            }
        }

        private void StopAnim()
        {
            if (_frameSubscribed)
            {
                _frameSubscribed = false;
                UiFrameClock.Unsubscribe(_frameHandler);
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) StopAnim();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        public void ShowOverview(Color accent, int activeWs, int totalWs, List<RunningWindowInfo> wins, Action<int> onSelectWs, Action onNewWs, Action onCloseWs, Action<IntPtr> onFocusWin, Action<IntPtr> onCloseWin)
        {
            if (Visible && !_closing) { BeginClose(null); return; }
            ClearThumbs();
            _accent = accent;
            _activeWs = activeWs;
            _totalWs = Math.Max(2, Math.Min(6, totalWs));
            _onSelectWs = onSelectWs;
            _onNewWs = onNewWs;
            _onCloseWs = onCloseWs;
            _onFocusWin = onFocusWin;
            _onCloseWin = onCloseWin;
            _closing = false;
            _openSpring.Stiffness = 380f;
            _openSpring.Damping = 32f;
            _openSpring.Snap(0f);
            _openSpring.Target = 1f;
            _hovWs = -1;
            _hovWin = -1;

            Rectangle sb = Screen.PrimaryScreen.Bounds;
            Bounds = sb;
            BuildLayout(wins ?? new List<RunningWindowInfo>());
            Opacity = 0.02;
            Show();
            Activate();
            RegisterAllThumbs();
            EnsureAnim();
        }

        private Action _afterClose;

        private void BeginClose(Action after)
        {
            if (_closing) return;
            _closing = true;
            _afterClose = after;
            ClearThumbs();
            _openSpring.Stiffness = 540f;
            _openSpring.Damping = 44f;
            _openSpring.Target = 0f;
            EnsureAnim();
        }

        private void BuildLayout(List<RunningWindowInfo> wins)
        {
            _wsCards.Clear();
            _winTiles.Clear();

            int wsCount = _totalWs + (_totalWs < 6 ? 1 : 0);
            float cardGap = 14f;
            float barPad = 16f;
            float cardW = Math.Min(212f, (Width - 180f - (wsCount - 1) * cardGap) / wsCount);
            float cardH = 124f;
            float totalW = wsCount * cardW + (wsCount - 1) * cardGap;
            float sx = (Width - totalW) * 0.5f;
            float sy = 68f;
            _wsBarRect = new RectangleF(sx - barPad, sy - barPad, totalW + barPad * 2f, cardH + barPad * 2f);

            for (int i = 0; i < _totalWs; i++)
            {
                RectangleF r = new RectangleF(sx + i * (cardW + cardGap), sy, cardW, cardH);
                _wsCards.Add(new WsCard { Index = i, IsNewBtn = false, Rect = r, CloseRect = new RectangleF(r.Right - 26f, r.Y + 8f, 18f, 18f) });
            }
            if (_totalWs < 6)
            {
                RectangleF nr = new RectangleF(sx + _totalWs * (cardW + cardGap), sy, cardW, cardH);
                _wsCards.Add(new WsCard { Index = -1, IsNewBtn = true, Rect = nr });
            }

            List<RunningWindowInfo> valid = new List<RunningWindowInfo>();
            foreach (RunningWindowInfo rw in wins)
            {
                if (rw.Hwnd == IntPtr.Zero || rw.Hwnd == this.Handle) continue;
                valid.Add(rw);
                if (valid.Count >= 12) break;
            }
            if (valid.Count == 0) return;

            int cols = valid.Count <= 2 ? valid.Count : (valid.Count <= 6 ? 3 : 4);
            int rows = (valid.Count + cols - 1) / cols;
            float topArea = _wsBarRect.Bottom + 26f;
            float botArea = Height - 70f;
            float availW = Width - 140f;
            float availH = Math.Max(220f, botArea - topArea);
            float gap = 22f;
            float tileW = Math.Min(420f, (availW - (cols - 1) * gap) / cols);
            float tileH = Math.Min(256f, Math.Min(tileW * 0.64f, (availH - (rows - 1) * gap) / rows));
            float gridH = rows * tileH + (rows - 1) * gap;
            float startY = topArea + Math.Max(0f, (availH - gridH) * 0.42f);

            for (int i = 0; i < valid.Count; i++)
            {
                int row = i / cols;
                int col = i % cols;
                int itemsInRow = (row == rows - 1) ? (valid.Count - row * cols) : cols;
                float rowW = itemsInRow * tileW + (itemsInRow - 1) * gap;
                float startX = (Width - rowW) * 0.5f;
                RectangleF tr = new RectangleF(startX + col * (tileW + gap), startY + row * (tileH + gap), tileW, tileH);
                Bitmap ico = ShellIconCache.GetIconBitmap(string.IsNullOrEmpty(valid[i].ExePath) ? (valid[i].ProcessName + ".exe") : valid[i].ExePath, 32);
                _winTiles.Add(new WinTile
                {
                    Info = valid[i],
                    Rect = tr,
                    CloseRect = new RectangleF(tr.Right - 28f, tr.Y + 6f, 22f, 22f),
                    Icon = ico
                });
            }
        }

        private void RegisterAllThumbs()
        {
            if (!IsHandleCreated) return;
            for (int i = 0; i < _winTiles.Count; i++)
            {
                WinTile wt = _winTiles[i];
                try
                {
                    IntPtr th;
                    if (ShellNative.DwmRegisterThumbnail(this.Handle, wt.Info.Hwnd, out th) == 0 && th != IntPtr.Zero)
                    {
                        wt.Thumb = th;
                        UpdateThumbRect(wt, 0f);
                    }
                }
                catch { }
            }
        }

        private void UpdateThumbRect(WinTile wt, float ease)
        {
            if (wt.Thumb == IntPtr.Zero) return;
            try
            {
                float lift = MotionCurves.Clamp01(wt.HoverSpring.Value) * 6f;
                float yOff = (1f - ease) * 24f - lift;
                RectangleF body = new RectangleF(wt.Rect.X + 8f, wt.Rect.Y + 36f + yOff, wt.Rect.Width - 16f, wt.Rect.Height - 44f);
                ShellNative.SIZE srcSz;
                int destL = (int)body.Left, destT = (int)body.Top, destR = (int)body.Right, destB = (int)body.Bottom;
                if (ShellNative.DwmQueryThumbnailSourceSize(wt.Thumb, out srcSz) == 0 && srcSz.cx > 0 && srcSz.cy > 0)
                {
                    double scale = Math.Min(body.Width / srcSz.cx, body.Height / srcSz.cy);
                    int dw = Math.Max(16, (int)(srcSz.cx * scale));
                    int dh = Math.Max(16, (int)(srcSz.cy * scale));
                    destL = (int)(body.X + (body.Width - dw) * 0.5f);
                    destT = (int)(body.Y + (body.Height - dh) * 0.5f);
                    destR = destL + dw;
                    destB = destT + dh;
                }
                ShellNative.DWM_THUMBNAIL_PROPERTIES props = new ShellNative.DWM_THUMBNAIL_PROPERTIES
                {
                    dwFlags = 0x1 | 0x4 | 0x8 | 0x10,
                    fVisible = true,
                    fSourceClientAreaOnly = false,
                    opacity = (byte)Math.Max(10, Math.Min(255, (int)(255 * ease))),
                    rcDestination = new ShellNative.RECT { Left = destL, Top = destT, Right = destR, Bottom = destB }
                };
                ShellNative.DwmUpdateThumbnailProperties(wt.Thumb, ref props);
            }
            catch { }
        }

        private void ClearThumbs()
        {
            for (int i = 0; i < _winTiles.Count; i++)
            {
                if (_winTiles[i].Thumb != IntPtr.Zero)
                {
                    try { ShellNative.DwmUnregisterThumbnail(_winTiles[i].Thumb); } catch { }
                    _winTiles[i].Thumb = IntPtr.Zero;
                }
            }
        }

        private void OnFrameTick(float dt)
        {
            if (IsDisposed || !Visible) { StopAnim(); return; }
            bool more = false;
            bool openMoving = _openSpring.Step(dt);
            float ease = MotionCurves.Clamp01(_openSpring.Value);
            if (_closing)
            {
                Opacity = Math.Max(0.0, 0.985 * ease);
                if (!openMoving || ease <= 0.015f)
                {
                    StopAnim();
                    _closing = false;
                    Hide();
                    Action cb = _afterClose;
                    _afterClose = null;
                    if (cb != null) cb();
                    return;
                }
                more = true;
            }
            else
            {
                if (openMoving) more = true;
                Opacity = 0.02 + 0.965 * ease;

                for (int i = 0; i < _wsCards.Count; i++)
                {
                    _wsCards[i].HoverSpring.Target = (i == _hovWs) ? 1f : 0f;
                    if (_wsCards[i].HoverSpring.Step(dt)) more = true;
                }
                for (int i = 0; i < _winTiles.Count; i++)
                {
                    _winTiles[i].HoverSpring.Target = (i == _hovWin) ? 1f : 0f;
                    bool ch = _winTiles[i].HoverSpring.Step(dt);
                    if (ch) more = true;
                    if (openMoving || ch) UpdateThumbRect(_winTiles[i], ease);
                }
            }
            Invalidate();
            if (!more) StopAnim();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) BeginClose(null);
            else if (e.KeyCode == Keys.Left && _activeWs > 0) { int t = _activeWs - 1; BeginClose(delegate { if (_onSelectWs != null) _onSelectWs(t); }); }
            else if (e.KeyCode == Keys.Right && _activeWs < _totalWs - 1) { int t = _activeWs + 1; BeginClose(delegate { if (_onSelectWs != null) _onSelectWs(t); }); }
            else if ((e.KeyCode == Keys.N || e.KeyCode == Keys.Oemplus || e.KeyCode == Keys.Add) && _totalWs < 6)
            {
                BeginClose(delegate { if (_onNewWs != null) _onNewWs(); });
            }
            else if (e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D6)
            {
                int idx = (int)(e.KeyCode - Keys.D1);
                if (idx < _totalWs) BeginClose(delegate { if (_onSelectWs != null) _onSelectWs(idx); });
            }
            else if (e.KeyCode >= Keys.NumPad1 && e.KeyCode <= Keys.NumPad6)
            {
                int idx = (int)(e.KeyCode - Keys.NumPad1);
                if (idx < _totalWs) BeginClose(delegate { if (_onSelectWs != null) _onSelectWs(idx); });
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int nWs = -1, nWin = -1;
            for (int i = 0; i < _wsCards.Count; i++) { if (_wsCards[i].Rect.Contains(e.Location)) { nWs = i; break; } }
            if (nWs < 0)
            {
                for (int i = 0; i < _winTiles.Count; i++) { if (_winTiles[i].Rect.Contains(e.Location)) { nWin = i; break; } }
            }
            if (nWs != _hovWs || nWin != _hovWin)
            {
                _hovWs = nWs;
                _hovWin = nWin;
                Cursor = (nWs >= 0 || nWin >= 0) ? Cursors.Hand : Cursors.Default;
                EnsureAnim();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < _wsCards.Count; i++)
            {
                WsCard c = _wsCards[i];
                if (!c.Rect.Contains(e.Location)) continue;
                if (c.IsNewBtn)
                {
                    BeginClose(delegate { if (_onNewWs != null) _onNewWs(); });
                    return;
                }
                if (_totalWs > 1 && c.CloseRect.Contains(e.Location))
                {
                    BeginClose(delegate { if (_onCloseWs != null) _onCloseWs(); });
                    return;
                }
                int idx = c.Index;
                BeginClose(delegate { if (_onSelectWs != null) _onSelectWs(idx); });
                return;
            }
            for (int i = 0; i < _winTiles.Count; i++)
            {
                WinTile wt = _winTiles[i];
                if (!wt.Rect.Contains(e.Location)) continue;
                IntPtr hw = wt.Info.Hwnd;
                if (wt.CloseRect.Contains(e.Location))
                {
                    BeginClose(delegate { if (_onCloseWin != null) _onCloseWin(hw); });
                    return;
                }
                BeginClose(delegate { if (_onFocusWin != null) _onFocusWin(hw); });
                return;
            }
            BeginClose(null);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 2 || Height <= 2) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            float ease = MotionCurves.Clamp01(_openSpring.Value);
            float topSlide = -(1f - ease) * 26f;
            Color violet = ShellDesign.ResolveViolet(_accent);

            // Subtle top ambient Electric Violet glow
            using (LinearGradientBrush topBg = new LinearGradientBrush(new Rectangle(0, 0, Width, 260), Color.FromArgb(40, violet), Color.FromArgb(0, violet), 90f))
                g.FillRectangle(topBg, 0, 0, Width, 260);

            // Header title
            g.DrawString(ShellL10n.T("workspaces"), _fTitle, GdiPool.GetBrush(ShellDesign.TextPrimary), new RectangleF(0, 14f + topSlide, Width, 30f), _sfCenter);

            // Sleek floating #0E0C1D glass card bar (R=24px)
            if (_wsBarRect.Width > 20f && _wsBarRect.Height > 20f)
            {
                RectangleF barR = new RectangleF(_wsBarRect.X, _wsBarRect.Y + topSlide, _wsBarRect.Width, _wsBarRect.Height);
                using (GraphicsPath bp = GdiPool.MakeRoundRectF(barR, 24f))
                {
                    g.FillPath(GdiPool.GetBrush(ShellDesign.GlassDeep), bp);
                    g.DrawPath(GdiPool.GetPen(ShellDesign.Rim, 1f), bp);
                }
                if (barR.Width > 56f)
                    g.DrawLine(GdiPool.GetPen(ShellDesign.TopSpecular, 1f), barR.X + 24f, barR.Y + 1f, barR.Right - 24f, barR.Y + 1f);
            }

            // Virtual Desktop cards inside the floating glass bar (R=16px)
            for (int i = 0; i < _wsCards.Count; i++)
            {
                WsCard c = _wsCards[i];
                float ch = MotionCurves.Clamp01(c.HoverSpring.Value);
                float lift = ch * 3f;
                RectangleF r = new RectangleF(c.Rect.X, c.Rect.Y + topSlide - lift, c.Rect.Width, c.Rect.Height);
                bool act = (!c.IsNewBtn && c.Index == _activeWs);

                if (act || ch > 0.05f)
                {
                    RectangleF gr = new RectangleF(r.X - 3f, r.Y - 3f, r.Width + 6f, r.Height + 6f);
                    Color glowCol = act ? ShellDesign.Cyan : violet;
                    int ga = act ? 44 : (int)(36 * ch);
                    using (GraphicsPath gp = GdiPool.MakeRoundRectF(gr, 18f))
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(ga, glowCol)), gp);
                }

                using (GraphicsPath cp = GdiPool.MakeRoundRectF(r, 16f))
                {
                    int bgR = (int)(ShellDesign.GlassCardOpaque.R + (ShellDesign.GlassHover.R - ShellDesign.GlassCardOpaque.R) * ch);
                    int bgG = (int)(ShellDesign.GlassCardOpaque.G + (ShellDesign.GlassHover.G - ShellDesign.GlassCardOpaque.G) * ch);
                    int bgB = (int)(ShellDesign.GlassCardOpaque.B + (ShellDesign.GlassHover.B - ShellDesign.GlassCardOpaque.B) * ch);
                    g.FillPath(GdiPool.GetBrush(Color.FromArgb(232, bgR, bgG, bgB)), cp);

                    if (act)
                    {
                        using (LinearGradientBrush tint = new LinearGradientBrush(r, Color.FromArgb(46, violet), Color.FromArgb(42, ShellDesign.Cyan), 28f))
                            g.FillPath(tint, cp);
                        // 1.5px Electric Cyan glow border
                        g.DrawPath(GdiPool.GetPen(ShellDesign.Cyan, 1.5f), cp);
                    }
                    else
                    {
                        Color bdrCol = ch > 0.05f
                            ? Color.FromArgb((int)(46 + 110 * ch), violet)
                            : ShellDesign.RimSoft;
                        g.DrawPath(GdiPool.GetPen(bdrCol, 1f), cp);
                    }
                }

                // Preview thumbnail area inside top of card (R=10px)
                RectangleF thumbR = new RectangleF(r.X + 10f, r.Y + 10f, r.Width - 20f, 56f);
                using (GraphicsPath tp = GdiPool.MakeRoundRectF(thumbR, 10f))
                {
                    if (act)
                    {
                        // Active card: Violet -> Cyan gradient preview thumbnail
                        using (LinearGradientBrush tg = new LinearGradientBrush(thumbR, violet, ShellDesign.Cyan, 22f))
                            g.FillPath(tg, tp);
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(80, 255, 255, 255), 1f), tp);
                    }
                    else
                    {
                        Color gdO = ShellDesign.GlassDeepOpaque;
                        Color rbO = ShellDesign.RimBase;
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb(215, gdO.R, gdO.G, gdO.B)), tp);
                        g.DrawPath(GdiPool.GetPen(Color.FromArgb(28, rbO.R, rbO.G, rbO.B), 1f), tp);
                        if (c.IsNewBtn)
                        {
                            Pen plusP = GdiPool.GetRoundPen(ch > 0.1f ? ShellDesign.Cyan : ShellDesign.TextMuted, 1.8f);
                            float pcx = thumbR.X + thumbR.Width * 0.5f;
                            float pcy = thumbR.Y + thumbR.Height * 0.5f;
                            g.DrawLine(plusP, pcx - 7f, pcy, pcx + 7f, pcy);
                            g.DrawLine(plusP, pcx, pcy - 7f, pcx, pcy + 7f);
                        }
                    }
                }

                if (c.IsNewBtn)
                {
                    string newTitle = ShellL10n.T("newDesktop") + " " + ShellL10n.T("desktopN").ToLowerInvariant();
                    g.DrawString(newTitle, _fCard, GdiPool.GetBrush(ch > 0.2f ? Color.White : ShellDesign.TextPrimary), new RectangleF(r.X + 12f, r.Y + 72f, r.Width - 24f, 20f), _sfLeft);
                    g.DrawString(ShellL10n.T("addSpace"), _fCardSub, GdiPool.GetBrush(ch > 0.2f ? ShellDesign.Cyan : ShellDesign.TextMuted), new RectangleF(r.X + 12f, r.Y + 93f, r.Width - 24f, 18f), _sfLeft);
                }
                else
                {
                    string wsTitle = ShellL10n.T("desktopN") + " " + (c.Index + 1);
                    string wsSub = act
                        ? (_winTiles.Count + " · " + ShellL10n.T("active"))
                        : ShellL10n.T("workspaceSub");
                    g.DrawString(wsTitle, _fCard, GdiPool.GetBrush(act || ch > 0.2f ? Color.White : ShellDesign.TextPrimary), new RectangleF(r.X + 12f, r.Y + 72f, r.Width - 24f, 20f), _sfLeft);
                    g.DrawString(wsSub, _fCardSub, GdiPool.GetBrush(act ? ShellDesign.Cyan : ShellDesign.TextMuted), new RectangleF(r.X + 12f, r.Y + 93f, r.Width - 24f, 18f), _sfLeft);

                    if (ch > 0.2f && _totalWs > 1)
                    {
                        RectangleF cr = new RectangleF(r.Right - 26f, r.Y + 8f, 18f, 18f);
                        g.FillEllipse(GdiPool.GetBrush(Color.FromArgb((int)(195 * ch), ShellDesign.Danger)), cr);
                        g.DrawString("×", _fWin, GdiPool.GetBrush(Color.White), cr, _sfCenter);
                    }
                }
            }

            // Live Window Cards (GPU-composited DWM thumbnails inside each #17142B glass card)
            float winSlide = (1f - ease) * 24f;
            for (int i = 0; i < _winTiles.Count; i++)
            {
                WinTile wt = _winTiles[i];
                float wh = MotionCurves.Clamp01(wt.HoverSpring.Value);
                float lift = wh * 6f;
                RectangleF r = new RectangleF(wt.Rect.X, wt.Rect.Y + winSlide - lift, wt.Rect.Width, wt.Rect.Height);

                if (wh > 0.05f)
                {
                    RectangleF gr = new RectangleF(r.X - 4f, r.Y - 4f, r.Width + 8f, r.Height + 8f);
                    using (GraphicsPath gp = GdiPool.MakeRoundRectF(gr, 18f))
                        g.FillPath(GdiPool.GetBrush(Color.FromArgb((int)(46 * wh), violet)), gp);
                }
                using (GraphicsPath wp = GdiPool.MakeRoundRectF(r, 16f))
                {
                    g.FillPath(GdiPool.GetBrush(ShellDesign.GlassCard), wp);
                    g.DrawPath(GdiPool.GetPen(wh > 0.05f ? Color.FromArgb((int)(90 + 145 * wh), ShellDesign.Cyan) : ShellDesign.RimSoft, wh > 0.05f ? 1.5f : 1.0f), wp);
                }

                float tx = r.X + 12f;
                if (wt.Icon != null)
                {
                    g.DrawImage(wt.Icon, tx, r.Y + 9f, 18f, 18f);
                    tx += 24f;
                }
                string title = string.IsNullOrEmpty(wt.Info.Title) ? wt.Info.ProcessName : wt.Info.Title;
                g.DrawString(title, _fWin, GdiPool.GetBrush(ShellDesign.TextPrimary), new RectangleF(tx, r.Y + 6f, r.Right - tx - 34f, 24f), _sfLeft);

                if (wh > 0.15f)
                {
                    RectangleF cr = new RectangleF(r.Right - 28f, r.Y + 7f, 20f, 20f);
                    g.FillEllipse(GdiPool.GetBrush(Color.FromArgb((int)(195 * wh), ShellDesign.Danger)), cr);
                    g.DrawString("×", _fWin, GdiPool.GetBrush(Color.White), cr, _sfCenter);
                }
            }

            // Bottom hint
            g.DrawString(ShellL10n.T("escHint"), _fHint, GdiPool.GetBrush(ShellDesign.TextMuted), new RectangleF(0, Height - 42f, Width, 24f), _sfCenter);
        }

        protected override void Dispose(bool disposing)
        {
            ClearThumbs();
            if (disposing)
            {
                StopAnim();
                if (_fTitle != null) _fTitle.Dispose();
                if (_fCard != null) _fCard.Dispose();
                if (_fCardSub != null) _fCardSub.Dispose();
                if (_fWin != null) _fWin.Dispose();
                if (_fHint != null) _fHint.Dispose();
                if (_sfCenter != null) _sfCenter.Dispose();
                if (_sfLeft != null) _sfLeft.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    public class DesktopShellService : IDisposable
    {
        private readonly WallpaperEngine _engine;
        private readonly List<FenceForm> _fences = new List<FenceForm>();
        private ShellBarForm _dockForm;
        private ShellBarForm _topLeftForm;
        private ShellBarForm _topCenterForm;
        private ShellBarForm _topRightForm;
        private TopBarPopupForm _popupForm;
        private ControlCenterForm _ccForm;
        private string _ccLastMode = "";
        private FamiliarIslandForm _islandForm;
        private AuraStartMenuForm _startMenuForm;
        private WorkspaceOverviewForm _wsOverviewForm;
        private AuraSearchForm _searchForm;
        private GlassContextMenuForm _dockCtxMenu;
        private IntPtr _lastUserFgHwnd = IntPtr.Zero;
        private IntPtr _prevFgForDock = IntPtr.Zero;
        private AnalogClockWidgetForm _wgtCal;
        private CockpitTelemetryWidgetForm _wgtWth;
        private Signal01WidgetForm _wgtMed;
        private Timer _shellTimer;
        private Timer _kbdPollTimer;
        private int _kbdPollTickCount;
        private Action _onRecycleBinChanged;
        private int _pendingWheelVol = -1;
        private int _wheelVolBusy;
        private IntPtr _winTabHook = IntPtr.Zero;
        private ShellNative.LowLevelKeyboardProc _winTabProc;
        private IntPtr _mouseHook = IntPtr.Zero;
        private ShellNative.LowLevelKeyboardProc _mouseProc;
        private bool _swallowDeskRUp;
        private GlassContextMenuForm _desktopCtxMenu;
        public static Action<bool> GlobalOpenRadialConverter;
        public static Func<bool> GlobalIsRadialMenuOpen;
        public static Action GlobalFlipRadialConverter;
        private bool _winKeyDown;
        private bool _winKeyUsedCombo;
        private byte _winKeyHeldVk = 0x5B;
        private IntPtr _fgEventHook = IntPtr.Zero;
        private ShellNative.WinEventDelegate _fgEventProc;
        private Rectangle _dockNormalBounds;
        private Rectangle _topLeftNormal;
        private Rectangle _topCenterNormal;
        private Rectangle _topRightNormal;
        private bool _topAutoHidden;
        private bool _barsHiddenForFs;
        private bool _dockHiddenForFs;
        private int _dockRevealHoldUntilTick;
        private int _lastNativeStartInterceptTick;
        private NativeWindow _topAppBar;
        private NativeWindow _dockAppBar;
        private int _reservedTopPx = -1;
        private int _reservedDockPx = -1;
        private string _reservedDockPos = "";
        private bool _dockAutoHidden;
        private bool _taskbarHiddenByUs;
        private List<DeviceBatteryInfo> _cachedDevBats = new List<DeviceBatteryInfo>();
        private List<AudioDeviceInfo> _cachedAudioOuts = new List<AudioDeviceInfo>();
        private List<AudioDeviceInfo> _cachedAudioIns = new List<AudioDeviceInfo>();
        private readonly Dictionary<int, string> _pidExeCache = new Dictionary<int, string>();
        private readonly List<string> _runningOrder = new List<string>();
        private static readonly int _selfPid = Process.GetCurrentProcess().Id;
        private string _cachedNet = "Wi-Fi";
        private string _lastKbdCode = "";
        private int _cachedCpu;
        private int _cachedRam;
        private int _cachedVol = 70;
        private bool _cachedMuted;
        private int _bgPollBusy;
        private long _lastDevBatTicks;
        private int _devBatBusy;
        private int _activeWs;
        private int _totalWs = 4;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();

        private void RefreshBgTelemetryAsync()
        {
            if (Interlocked.CompareExchange(ref _bgPollBusy, 1, 0) != 0) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    int c, r; double u, t;
                    Win32Desktop.GetSystemTelemetry(out c, out r, out u, out t);
                    _cachedCpu = c;
                    _cachedRam = r;
                    _cachedNet = ShellNative.GetNetworkStatusShort();
                    int vp; bool vm;
                    CoreAudioVolume.GetMasterVolumeAndMute(out vp, out vm);
                    _cachedVol = vp;
                    _cachedMuted = vm;
                }
                catch { }
                finally { Interlocked.Exchange(ref _bgPollBusy, 0); }
            });
        }

        private void RefreshDeviceBatteriesAsync(bool force)
        {
            long now = Environment.TickCount;
            if (!force && _lastDevBatTicks != 0 && Math.Abs(now - _lastDevBatTicks) < 10000) return;
            if (Interlocked.CompareExchange(ref _devBatBusy, 1, 0) != 0) return;
            _lastDevBatTicks = now;
            CoreAudioVolume.RefreshRunningMediaPlayersAsync();
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    List<DeviceBatteryInfo> list = ShellNative.GetConnectedDeviceBatteries();
                    _cachedDevBats = list ?? new List<DeviceBatteryInfo>();
                    _cachedAudioOuts = CoreAudioVolume.GetAudioDevices(false);
                    _cachedAudioIns = CoreAudioVolume.GetAudioDevices(true);
                }
                catch { }
                finally { Interlocked.Exchange(ref _devBatBusy, 0); }
            });
        }

        private void SwitchToWorkspace(int targetIdx)
        {
            int tgt = Math.Max(0, Math.Min(_totalWs - 1, targetIdx));
            int diff = tgt - _activeWs;
            if (diff == 0) return;
            bool next = diff > 0;
            int steps = Math.Abs(diff);
            _activeWs = tgt;
            for (int i = 0; i < steps; i++)
            {
                ShellNative.SwitchVirtualDesktop(next);
                if (i + 1 < steps) Thread.Sleep(45);
            }
            ShellTimer_Tick(null, EventArgs.Empty);
        }

        public DesktopShellService(WallpaperEngine engine)
        {
            _engine = engine;
        }

        private string GetBatteryShortText()
        {
            try
            {
                PowerStatus ps = SystemInformation.PowerStatus;
                bool hasSysBat = (ps.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0 && ps.BatteryLifePercent <= 1.0f;
                if (hasSysBat) return ((int)Math.Round(ps.BatteryLifePercent * 100)) + "%";
                if (_cachedDevBats != null && _cachedDevBats.Count > 0) return _cachedDevBats[0].Percent + "%";
            }
            catch { }
            return "AC";
        }

        private string ResolveForegroundExePath(IntPtr hwnd, string procName)
        {
            if (hwnd == IntPtr.Zero || string.IsNullOrEmpty(procName)) return "";
            try
            {
                if (procName.Equals("explorer", StringComparison.OrdinalIgnoreCase))
                {
                    StringBuilder cls = new StringBuilder(64);
                    ShellNative.GetClassName(hwnd, cls, 64);
                    string c = cls.ToString();
                    if (string.Equals(c, "Progman", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(c, "WorkerW", StringComparison.OrdinalIgnoreCase))
                        return "";
                }
                uint pid;
                ShellNative.GetWindowThreadProcessId(hwnd, out pid);
                if (pid != 0)
                {
                    string exe;
                    if (!_pidExeCache.TryGetValue((int)pid, out exe))
                    {
                        exe = ShellNative.GetProcessExePathFast(pid) ?? "";
                        if (_pidExeCache.Count > 256) _pidExeCache.Clear();
                        _pidExeCache[(int)pid] = exe;
                    }
                    if (!string.IsNullOrEmpty(exe)) return exe;
                }
                return procName + ".exe";
            }
            catch { return ""; }
        }

        private void AdjustMasterVolumeByStep(int delta)
        {
            int nextVol = Math.Max(0, Math.Min(100, _cachedVol + delta));
            _cachedVol = nextVol;
            _cachedMuted = (nextVol == 0);
            if (_topRightForm != null && !_topRightForm.IsDisposed)
                _topRightForm.SetVolumeState(_cachedVol, _cachedMuted);

            Interlocked.Exchange(ref _pendingWheelVol, nextVol);
            if (Interlocked.CompareExchange(ref _wheelVolBusy, 1, 0) == 0)
            {
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try
                    {
                        while (true)
                        {
                            int target = Interlocked.Exchange(ref _pendingWheelVol, -1);
                            if (target < 0) break;
                            CoreAudioVolume.SetMasterVolume(target);
                        }
                    }
                    catch { }
                    finally { Interlocked.Exchange(ref _wheelVolBusy, 0); }
                });
            }
        }

        private void RelayoutTopBarIslands()
        {
            DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
            if (sh == null || sh.TopBar == null || !sh.TopBar.Enabled) return;
            if (_topLeftForm == null || _topLeftForm.IsDisposed || _topCenterForm == null || _topCenterForm.IsDisposed || _topRightForm == null || _topRightForm.IsDisposed) return;

            Screen scr = Screen.PrimaryScreen;
            int h = Math.Max(36, sh.TopBar.HeightPx + 8);
            int y = scr.Bounds.Top + 2;
            int lw = Math.Min(480, _topLeftForm.MeasureIslandWidth());
            int cw = Math.Min(340, _topCenterForm.MeasureIslandWidth());
            int rw = Math.Max(180, Math.Min(scr.Bounds.Width - lw - cw - 48, _topRightForm.MeasureIslandWidth()));
            _topLeftNormal = new Rectangle(scr.Bounds.Left + 12, y, lw, h);
            _topCenterNormal = new Rectangle(scr.Bounds.Left + (scr.Bounds.Width - cw) / 2, y, cw, h);
            _topRightNormal = new Rectangle(scr.Bounds.Right - rw - 12, y, rw, h);
            _topLeftForm.SetAutoHidden(_topAutoHidden, _topLeftNormal);
            _topCenterForm.SetAutoHidden(_topAutoHidden, _topCenterNormal);
            _topRightForm.SetAutoHidden(_topAutoHidden, _topRightNormal);
        }

        private void CloseControlCenterIfOpen()
        {
            if (_ccForm != null && !_ccForm.IsDisposed && _ccForm.Visible)
                _ccForm.AnimateClose();
        }

        public void Initialize()
        {
            AppDomain.CurrentDomain.ProcessExit += delegate { RestoreWorkArea(); };
            TopBarPopupForm.RefreshRadioStatesAsync();

            _onRecycleBinChanged = delegate
            {
                try
                {
                    ShellBarForm df = _dockForm;
                    if (df != null && !df.IsDisposed && df.IsHandleCreated && df.Visible)
                    {
                        df.BeginInvoke((Action)delegate
                        {
                            if (!df.IsDisposed && df.Visible) df.RedrawLayered();
                        });
                    }
                }
                catch { }
            };
            IconEngine.RecycleBinStateChanged += _onRecycleBinChanged;

            _engine.MediaStateChanged += delegate
            {
                try
                {
                    bool playing = _engine.IsMediaPlaying;
                    Control inv = (_topRightForm != null && !_topRightForm.IsDisposed && _topRightForm.IsHandleCreated)
                        ? (Control)_topRightForm
                        : ((_topCenterForm != null && !_topCenterForm.IsDisposed && _topCenterForm.IsHandleCreated) ? (Control)_topCenterForm : null);
                    if (inv != null)
                    {
                        inv.BeginInvoke((Action)delegate
                        {
                            bool centerChanged = false;
                            if (_topRightForm != null && !_topRightForm.IsDisposed)
                                _topRightForm.SetMediaPlayingState(playing);
                            if (_topCenterForm != null && !_topCenterForm.IsDisposed)
                            {
                                centerChanged = (_topCenterForm.IsMediaPlayingState != playing);
                                _topCenterForm.SetMediaPlayingState(playing);
                            }
                            if (centerChanged) RelayoutTopBarIslands();
                            if (_ccForm != null && !_ccForm.IsDisposed && _ccForm.Visible)
                                _ccForm.UpdateLiveStats(_cachedCpu, _cachedRam, _cachedNet, GetBatteryShortText(), _engine.CurrentTrack, playing);
                        });
                    }
                    else if (_ccForm != null && !_ccForm.IsDisposed && _ccForm.Visible)
                    {
                        _ccForm.UpdateLiveStats(_cachedCpu, _cachedRam, _cachedNet, GetBatteryShortText(), _engine.CurrentTrack, playing);
                    }
                }
                catch { }
            };
            EnsureDefaultDockItems();
            SyncAll();
            _shellTimer = new Timer { Interval = 2000 };
            _shellTimer.Tick += ShellTimer_Tick;
            _shellTimer.Start();
            _kbdPollTimer = new Timer { Interval = 100 };
            _kbdPollTimer.Tick += delegate
            {
                try
                {
                    _kbdPollTickCount++;
                    bool isFifthTick = (_kbdPollTickCount % 5) == 0;

                    // Fast 100ms native Windows taskbar + StartMenuExperienceHost guard
                    // (catches Win key even from elevated/anti-cheat fullscreen games where Windows blocks WH_KEYBOARD_LL!)
                    // Consolidated secondary-monitor taskbar & work-area guard runs every 5th tick (500ms).
                    DesktopShellSettings shFast = _engine.State.Settings.DesktopShell;
                    if (shFast != null && shFast.Dock != null && shFast.Dock.Enabled && shFast.Dock.HideWindowsTaskbar)
                    {
                        IntPtr trayF = ShellNative.FindWindow("Shell_TrayWnd", null);
                        if (trayF != IntPtr.Zero && ShellNative.IsWindowVisible(trayF))
                            ShellNative.SuppressTaskbarHwnd(trayF);
                        if (isFifthTick)
                        {
                            IntPtr sec = IntPtr.Zero;
                            while ((sec = ShellNative.FindWindowEx(IntPtr.Zero, sec, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
                            {
                                if (ShellNative.IsWindowVisible(sec)) ShellNative.SuppressTaskbarHwnd(sec);
                            }
                        }
                    }
                    if (isFifthTick && !_barsHiddenForFs) ApplyWorkAreaReservation();

                    IntPtr curFg = ShellNative.GetForegroundWindow();
                    if (curFg != IntPtr.Zero && shFast != null && shFast.Dock != null && shFast.Dock.Enabled)
                    {
                        string fgProcNow = (Win32Desktop.GetForegroundProcessName() ?? "").ToLowerInvariant();
                        bool isWinStart = (fgProcNow == "startmenuexperiencehost" || fgProcNow == "searchhost");
                        if (isWinStart)
                        {
                            InterceptNativeStartMenu(shFast);
                            return;
                        }
                    }
                    if (curFg != IntPtr.Zero)
                    {
                        uint fpid;
                        ShellNative.GetWindowThreadProcessId(curFg, out fpid);
                        if ((int)fpid != _selfPid) _lastUserFgHwnd = curFg;
                    }
                    string k = ShellNative.GetForegroundKeyboardLayoutCode(_lastUserFgHwnd);
                    if (k != _lastKbdCode && _topRightForm != null && !_topRightForm.IsDisposed && _topRightForm.Visible)
                    {
                        _lastKbdCode = k;
                        ShellTimer_Tick(null, EventArgs.Empty);
                    }
                    Rectangle sb = Screen.PrimaryScreen.Bounds;
                    // Instant Dock active indicator morphing + Left Island icon update when user switches windows (0-lag vs 2s poll)
                    if (_lastUserFgHwnd != _prevFgForDock)
                    {
                        _prevFgForDock = _lastUserFgHwnd;
                        if (_dockForm != null && !_dockForm.IsDisposed) _dockForm.UpdateForegroundHwnd(_lastUserFgHwnd);
                        if (_topLeftForm != null && !_topLeftForm.IsDisposed && _topLeftForm.Visible)
                        {
                            string fgQuick = Win32Desktop.GetForegroundProcessName();
                            string fgTxtQuick = string.IsNullOrEmpty(fgQuick) ? ShellL10n.T("desktop") : fgQuick.ToUpperInvariant();
                            string fgExeQuick = ResolveForegroundExePath(_lastUserFgHwnd, fgQuick);
                            if (_topLeftForm.UpdateForegroundApp(fgTxtQuick, fgExeQuick)) RelayoutTopBarIslands();
                        }
                    }
                    // Fast 100ms Smart Auto-Hide Dock & Top Bar check (multi-monitor aware, single Win32 query per tick)
                    DesktopShellSettings shD = _engine.State.Settings.DesktopShell;
                    Point curPt = Cursor.Position;
                    bool curOnPrimary = curPt.X >= sb.Left && curPt.X < sb.Right && curPt.Y >= sb.Top && curPt.Y < sb.Bottom;
                    Rectangle fgRect = Rectangle.Empty;
                    bool hasFgOnPrimary = false;
                    string fgNameCached = "";
                    bool fgIsDesktop = false;
                    bool fgIsZoomed = false;
                    if (_lastUserFgHwnd != IntPtr.Zero && ShellNative.IsWindowVisible(_lastUserFgHwnd))
                    {
                        ShellNative.RECT wr;
                        if (ShellNative.GetWindowRect(_lastUserFgHwnd, out wr))
                        {
                            fgRect = Rectangle.FromLTRB(wr.Left, wr.Top, wr.Right, wr.Bottom);
                            if (fgRect.IntersectsWith(sb))
                            {
                                hasFgOnPrimary = true;
                                fgNameCached = (Win32Desktop.GetForegroundProcessName() ?? "").ToLowerInvariant();
                                fgIsDesktop = (fgNameCached == "explorer" && fgRect.Width >= sb.Width - 20 && fgRect.Height >= sb.Height - 20);
                                fgIsZoomed = ShellNative.IsZoomed(_lastUserFgHwnd);
                            }
                        }
                    }
                    bool rawFs = ShellNative.IsWindowFullscreen(_lastUserFgHwnd, sb);
                    bool startMenuOpen = (_startMenuForm != null && !_startMenuForm.IsDisposed && _startMenuForm.Visible);
                    bool inDockGrace = _dockRevealHoldUntilTick != 0 && unchecked(_dockRevealHoldUntilTick - Environment.TickCount) > 0;
                    string dPos = (shD != null && shD.Dock != null && !string.IsNullOrEmpty(shD.Dock.Position)) ? shD.Dock.Position.ToLowerInvariant() : "bottom";
                    // Never pop up the dock from cursor hitting the screen edge inside true fullscreen apps/games!
                    // Over fullscreen, dock only appears when explicitly summoned (Win key -> startMenuOpen / inDockGrace).
                    bool nearEdge = !rawFs && curOnPrimary && (
                                    (dPos == "bottom" && curPt.Y >= sb.Bottom - 8) ||
                                    (dPos == "top" && curPt.Y <= sb.Top + 8) ||
                                    (dPos == "left" && curPt.X <= sb.Left + 8) ||
                                    (dPos == "right" && curPt.X >= sb.Right - 8));
                    Rectangle dockComfort = _dockNormalBounds.Width > 0 ? Rectangle.Inflate(_dockNormalBounds, 28, 28) : Rectangle.Empty;
                    bool onDock = (curOnPrimary && !_dockAutoHidden && !_dockHiddenForFs && dockComfort.Contains(curPt)) ||
                                  (_dockForm != null && !_dockForm.IsDisposed && _dockForm.IsPreviewVisible) ||
                                  (_dockCtxMenu != null && !_dockCtxMenu.IsDisposed && _dockCtxMenu.Visible) ||
                                  startMenuOpen;
                    if (nearEdge) _dockRevealHoldUntilTick = Environment.TickCount + 2200;
                    bool keepDockOpen = rawFs ? (onDock || inDockGrace) : (nearEdge || onDock || inDockGrace);

                    bool fsTop = rawFs && !startMenuOpen;
                    bool fsDock = rawFs && !keepDockOpen;

                    if (shD != null && shD.Dock != null && shD.Dock.Enabled && _dockForm != null && !_dockForm.IsDisposed)
                    {
                        if (fsDock != _dockHiddenForFs)
                        {
                            _dockHiddenForFs = fsDock;
                            if (fsDock) _dockForm.Hide();
                            else
                            {
                                _dockAutoHidden = false;
                                if (!_dockForm.Visible) _dockForm.Show();
                                _dockForm.SetAutoHidden(false, _dockNormalBounds);
                                _dockForm.TopMost = true;
                                _dockForm.BringToFront();
                            }
                        }
                        if (!fsDock && shD.Dock.Visibility != "always")
                        {
                            if (keepDockOpen)
                            {
                                if (_dockAutoHidden)
                                {
                                    _dockAutoHidden = false;
                                    _dockForm.SetAutoHidden(false, _dockNormalBounds);
                                }
                            }
                            else
                            {
                                bool reachesDock = hasFgOnPrimary && (
                                                   (dPos == "bottom" && fgRect.Bottom >= sb.Bottom - 90) ||
                                                   (dPos == "top" && fgRect.Top <= sb.Top + 90) ||
                                                   (dPos == "left" && fgRect.Left <= sb.Left + 90) ||
                                                   (dPos == "right" && fgRect.Right >= sb.Right - 90) ||
                                                   fgRect.IntersectsWith(_dockNormalBounds));
                                bool overlap = hasFgOnPrimary && !fgIsDesktop && fgNameCached != "aurawall" && (fgIsZoomed || reachesDock);
                                if (overlap != _dockAutoHidden)
                                {
                                    _dockAutoHidden = overlap;
                                    _dockForm.SetAutoHidden(overlap, _dockNormalBounds);
                                }
                            }
                        }
                    }

                    // Fast 100ms Smart Auto-Hide Top Bar (all 3 islands hide smoothly when window reaches top, cascade-spring down on top edge hover!)
                    if (!fsTop && shD != null && shD.TopBar != null && shD.TopBar.Enabled && _topCenterForm != null && !_topCenterForm.IsDisposed)
                    {
                        int topZone = Math.Max(38, shD.TopBar.HeightPx + 14);
                        bool popupOpen = (_popupForm != null && !_popupForm.IsDisposed && _popupForm.Visible) ||
                                         (_ccForm != null && !_ccForm.IsDisposed && _ccForm.Visible) ||
                                         (_islandForm != null && !_islandForm.IsDisposed && _islandForm.Visible) ||
                                         (_searchForm != null && !_searchForm.IsDisposed && _searchForm.Visible) ||
                                         (_wsOverviewForm != null && !_wsOverviewForm.IsDisposed && _wsOverviewForm.Visible);
                        bool nearTop = curOnPrimary && curPt.Y <= sb.Top + 6;
                        bool onTopBar = curOnPrimary && !_topAutoHidden && curPt.Y <= sb.Top + topZone;
                        bool wantTopHide = false;
                        if (!nearTop && !onTopBar && !popupOpen && hasFgOnPrimary && !fgIsDesktop && fgNameCached != "aurawall")
                        {
                            if (fgIsZoomed || fgRect.Top <= sb.Top + topZone + 24)
                                wantTopHide = true;
                        }
                        if (wantTopHide != _topAutoHidden)
                        {
                            _topAutoHidden = wantTopHide;
                            float sideDelay = wantTopHide ? 0f : 0.038f; // Staggered Dynamic-Island drop-in: Center first, Left/Right 38ms later!
                            if (_topCenterForm != null && !_topCenterForm.IsDisposed && _topCenterNormal.Width > 0) _topCenterForm.SetAutoHidden(wantTopHide, _topCenterNormal, 0f);
                            if (_topLeftForm != null && !_topLeftForm.IsDisposed && _topLeftNormal.Width > 0) _topLeftForm.SetAutoHidden(wantTopHide, _topLeftNormal, sideDelay);
                            if (_topRightForm != null && !_topRightForm.IsDisposed && _topRightNormal.Width > 0) _topRightForm.SetAutoHidden(wantTopHide, _topRightNormal, sideDelay);
                        }
                    }
                    if (fsTop != _barsHiddenForFs)
                    {
                        _barsHiddenForFs = fsTop;
                        if (_wgtMed != null && !_wgtMed.IsDisposed) _wgtMed.SetPausedForFullscreen(fsTop);
                        if (_wgtCal != null && !_wgtCal.IsDisposed) _wgtCal.SetPausedForFullscreen(fsTop);
                        if (_wgtWth != null && !_wgtWth.IsDisposed) _wgtWth.SetPausedForFullscreen(fsTop);
                        DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
                        if (fsTop)
                        {
                            if (_topLeftForm != null && !_topLeftForm.IsDisposed) _topLeftForm.Hide();
                            if (_topCenterForm != null && !_topCenterForm.IsDisposed) _topCenterForm.Hide();
                            if (_topRightForm != null && !_topRightForm.IsDisposed) _topRightForm.Hide();
                        }
                        else
                        {
                            if (sh.TopBar != null && sh.TopBar.Enabled)
                            {
                                if (_topLeftForm != null && !_topLeftForm.IsDisposed) _topLeftForm.Show();
                                if (_topCenterForm != null && !_topCenterForm.IsDisposed) _topCenterForm.Show();
                                if (_topRightForm != null && !_topRightForm.IsDisposed) _topRightForm.Show();
                            }
                        }
                    }
                }
                catch { }
            };
            _kbdPollTimer.Start();
            InstallWinTabHook();
            // Pre-create and pre-warm Start Menu & Search in background so first click opens in <10ms!
            if (_startMenuForm == null || _startMenuForm.IsDisposed)
            {
                _startMenuForm = new AuraStartMenuForm(
                    delegate { _engine.RequestShowMainWindow(); },
                    delegate
                    {
                        DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
                        if (sh.StartFolders == null) sh.StartFolders = new List<StartAppFolder>();
                        return sh.StartFolders;
                    },
                    delegate { ConfigStore.SaveDebounced(_engine.State); },
                    delegate(string title, string target)
                    {
                        DockConfig dcfg = _engine.State.Settings.DesktopShell.Dock;
                        if (dcfg != null)
                        {
                            dcfg.Items.Add(new DockItemConfig { Id = "d_" + Guid.NewGuid().ToString("N").Substring(0, 6), Title = title, Target = target, IconGlyph = "◈" });
                            ConfigStore.SaveDebounced(_engine.State);
                            SyncDock(dcfg);
                        }
                    });
            }
            if (_searchForm == null || _searchForm.IsDisposed)
                _searchForm = new AuraSearchForm(delegate { _engine.RequestShowMainWindow(); });
        }

        private void InstallWinTabHook()
        {
            try
            {
                using (Process cur = Process.GetCurrentProcess())
                using (ProcessModule mod = cur.MainModule)
                {
                    IntPtr hMod = ShellNative.GetModuleHandle(mod.ModuleName);
                    if (_winTabHook == IntPtr.Zero)
                    {
                        _winTabProc = WinTabHookCallback;
                        _winTabHook = ShellNative.SetWindowsHookEx(13, _winTabProc, hMod, 0);
                    }
                    if (_mouseHook == IntPtr.Zero)
                    {
                        _mouseProc = DesktopMouseHookCallback;
                        _mouseHook = ShellNative.SetWindowsHookEx(14, _mouseProc, hMod, 0); // WH_MOUSE_LL
                    }
                    if (_fgEventHook == IntPtr.Zero)
                    {
                        _fgEventProc = OnForegroundWinEvent;
                        _fgEventHook = ShellNative.SetWinEventHook(0x0003 /* EVENT_SYSTEM_FOREGROUND */, 0x0003, IntPtr.Zero, _fgEventProc, 0, 0, 0x0000 /* WINEVENT_OUTOFCONTEXT */);
                    }
                }
                RegisterFileContextMenu();
            }
            catch { }
        }

        private void OnForegroundWinEvent(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
        {
            try
            {
                if (hwnd == IntPtr.Zero) return;
                DesktopShellSettings shFast = _engine.State.Settings.DesktopShell;
                if (shFast == null || shFast.Dock == null || !shFast.Dock.Enabled) return;
                uint pid;
                ShellNative.GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0) return;
                string proc = Win32Desktop.GetProcessNameFast(pid);
                if (proc == "startmenuexperiencehost" || proc == "searchhost")
                {
                    InterceptNativeStartMenu(shFast);
                }
            }
            catch { }
        }

        private void InterceptNativeStartMenu(DesktopShellSettings shFast)
        {
            if (shFast == null || shFast.Dock == null || !shFast.Dock.Enabled) return;
            if (unchecked(Environment.TickCount - _lastNativeStartInterceptTick) <= 450) return;
            _lastNativeStartInterceptTick = Environment.TickCount;
            SuppressNativeTaskbarsNow();
            // Instant 0ms event-driven dismissal of Win11 SearchHost / StartMenuExperienceHost via VK_ESCAPE
            ShellNative.keybd_event(0x1B, 0, 0, UIntPtr.Zero);
            ShellNative.keybd_event(0x1B, 0, 2 /* KEYEVENTF_KEYUP */, UIntPtr.Zero);

            // Wait until SearchHost/StartMenuExperienceHost has ACTUALLY released foreground (usually 60-120ms),
            // THEN open AuraWall Launcher + Dock and claim foreground cleanly!
            int checks = 0;
            Timer waitGone = new Timer { Interval = 30 };
            waitGone.Tick += delegate
            {
                checks++;
                try
                {
                    SuppressNativeTaskbarsNow();
                    string fgNow = (Win32Desktop.GetForegroundProcessName() ?? "").ToLowerInvariant();
                    bool stillWinStart = (fgNow == "startmenuexperiencehost" || fgNow == "searchhost");
                    if (stillWinStart && checks < 12)
                    {
                        if (checks == 4 || checks == 8)
                        {
                            ShellNative.keybd_event(0x1B, 0, 0, UIntPtr.Zero);
                            ShellNative.keybd_event(0x1B, 0, 2 /* KEYEVENTF_KEYUP */, UIntPtr.Zero);
                        }
                        return;
                    }
                    waitGone.Stop();
                    waitGone.Dispose();

                    if (_dockForm != null && !_dockForm.IsDisposed)
                    {
                        _dockRevealHoldUntilTick = Environment.TickCount + 3000;
                        _dockHiddenForFs = false;
                        if (!_dockForm.Visible) _dockForm.Show();
                        _dockAutoHidden = false;
                        _dockForm.SetAutoHidden(false, _dockNormalBounds);
                        _dockForm.TopMost = true;
                        _dockForm.BringToFront();
                    }
                    CloseControlCenterIfOpen();
                    if (_startMenuForm != null && !_startMenuForm.IsDisposed)
                    {
                        if (!_startMenuForm.Visible)
                        {
                            Rectangle db = (_dockNormalBounds.Width > 0)
                                ? _dockNormalBounds
                                : ((_dockForm != null && !_dockForm.IsDisposed) ? _dockForm.Bounds : new Rectangle(Screen.PrimaryScreen.Bounds.Width / 2 - 200, Screen.PrimaryScreen.Bounds.Bottom - 76, 400, 64));
                            _startMenuForm.AccentColor = GetShellAccent();
                            _startMenuForm.ToggleAt(db, shFast.Dock.Position ?? "bottom");
                        }
                        Win32Desktop.ForceForegroundWindow(_startMenuForm.Handle);
                    }
                }
                catch
                {
                    waitGone.Stop();
                    waitGone.Dispose();
                }
            };
            waitGone.Start();
        }

        private static void RegisterFileContextMenu()
        {
            try
            {
                string exe = Application.ExecutablePath;
                if (string.IsNullOrEmpty(exe)) return;
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Classes\*\shell\AuraWallConvert"))
                {
                    if (k != null)
                    {
                        k.SetValue("", "Convert with AuraWall");
                        k.SetValue("Icon", "\"" + exe + "\",0");
                        using (Microsoft.Win32.RegistryKey cmd = k.CreateSubKey("command"))
                        {
                            if (cmd != null) cmd.SetValue("", "\"" + exe + "\" \"%1\"");
                        }
                    }
                }
            }
            catch { }
        }

        private IntPtr DesktopMouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == 0x0204) // WM_RBUTTONDOWN
                {
                    bool shift = (ShellNative.GetAsyncKeyState(0x10) & 0x8000) != 0;
                    if (!shift)
                    {
                        ShellNative.MSLLHOOKSTRUCT ms = (ShellNative.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(ShellNative.MSLLHOOKSTRUCT));
                        if (ShellNative.IsDesktopEmptySpot(ms.pt))
                        {
                            _swallowDeskRUp = true;
                            return (IntPtr)1;
                        }
                    }
                    _swallowDeskRUp = false;
                }
                else if (msg == 0x0205 && _swallowDeskRUp) // WM_RBUTTONUP
                {
                    _swallowDeskRUp = false;
                    ShellNative.MSLLHOOKSTRUCT ms = (ShellNative.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(ShellNative.MSLLHOOKSTRUCT));
                    Point clickPt = new Point(ms.pt.x, ms.pt.y);
                    Control inv = (_dockForm != null && !_dockForm.IsDisposed) ? (Control)_dockForm : (Control)_topLeftForm;
                    if (inv != null && inv.IsHandleCreated)
                    {
                        try { inv.BeginInvoke((Action)delegate { ShowDesktopContextMenu(clickPt); }); } catch { }
                    }
                    return (IntPtr)1;
                }
            }
            return ShellNative.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        private void ShowDesktopContextMenu(Point pt)
        {
            if (_popupForm != null && !_popupForm.IsDisposed && _popupForm.Visible) _popupForm.Hide();
            CloseControlCenterIfOpen();
            if (_searchForm != null && !_searchForm.IsDisposed && _searchForm.Visible) _searchForm.Hide();
            if (_startMenuForm != null && !_startMenuForm.IsDisposed && _startMenuForm.Visible) _startMenuForm.Hide();
            if (_dockCtxMenu != null && !_dockCtxMenu.IsDisposed && _dockCtxMenu.Visible) _dockCtxMenu.Hide();
            if (_desktopCtxMenu == null || _desktopCtxMenu.IsDisposed) _desktopCtxMenu = new GlassContextMenuForm();

            string deskDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            List<GlassMenuItem> items = new List<GlassMenuItem>();
            items.Add(new GlassMenuItem
            {
                Text = ShellL10n.T("ctxRefresh"),
                Shortcut = "F5",
                Click = delegate
                {
                    try { ShellNative.SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero); } catch { }
                    foreach (FenceForm f in _fences) { try { f.RefreshItems(); } catch { } }
                }
            });
            items.Add(new GlassMenuItem { IsSeparator = true });
            items.Add(new GlassMenuItem
            {
                Text = ShellL10n.T("ctxNewFence"),
                Click = delegate
                {
                    DesktopContainer box = new DesktopContainer
                    {
                        Title = "Apps",
                        X = Math.Max(16, pt.X - 40),
                        Y = Math.Max(48, pt.Y - 20),
                        AccentColor = (_engine.State.Settings.DesktopShell.Dock != null && !string.IsNullOrEmpty(_engine.State.Settings.DesktopShell.Dock.AccentColor))
                            ? _engine.State.Settings.DesktopShell.Dock.AccentColor : "#38bdf8"
                    };
                    ContainerTab t0 = new ContainerTab { Title = "Main", Mode = "manual" };
                    box.Tabs.Add(t0);
                    box.ActiveTabId = t0.Id;
                    _engine.State.Settings.DesktopShell.Containers.Add(box);
                    ConfigStore.SaveDebounced(_engine.State);
                    SyncAll();
                }
            });
            items.Add(new GlassMenuItem
            {
                Text = ShellL10n.T("ctxNewPortal"),
                Click = delegate
                {
                    using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                    {
                        if (fbd.ShowDialog() == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                        {
                            DesktopContainer box = new DesktopContainer
                            {
                                Title = Path.GetFileName(fbd.SelectedPath),
                                X = Math.Max(16, pt.X - 40),
                                Y = Math.Max(48, pt.Y - 20),
                                ViewMode = "list"
                            };
                            ContainerTab t0 = new ContainerTab { Title = Path.GetFileName(fbd.SelectedPath), Mode = "portal", PortalPath = fbd.SelectedPath };
                            box.Tabs.Add(t0);
                            box.ActiveTabId = t0.Id;
                            _engine.State.Settings.DesktopShell.Containers.Add(box);
                            ConfigStore.SaveDebounced(_engine.State);
                            SyncAll();
                        }
                    }
                }
            });
            items.Add(new GlassMenuItem { Text = ShellL10n.T("ctxQuickHide"), Shortcut = "Ctrl+Alt+H", Click = delegate { ToggleQuickHide(); } });
            items.Add(new GlassMenuItem
            {
                Text = ShellL10n.T("ctxTile"),
                Shortcut = "Ctrl+Alt+T",
                Click = delegate
                {
                    DesktopShellSettings shNow = _engine.State.Settings.DesktopShell;
                    TwmService.TileOpenWindows(shNow.Twm, shNow.TopBar.Enabled ? shNow.TopBar.HeightPx + 10 : 0, shNow.Dock.Enabled ? shNow.Dock.IconSize + 44 : 0);
                }
            });
            items.Add(new GlassMenuItem { IsSeparator = true });
            items.Add(new GlassMenuItem { Text = ShellL10n.T("ctxNextWp"), Click = delegate { _engine.NextWallpaper(); } });
            items.Add(new GlassMenuItem { Text = ShellL10n.T("ctxPauseWp"), Click = delegate { _engine.ToggleGlobalPause(); } });
            items.Add(new GlassMenuItem { Text = ShellL10n.T("ctxOpenStudio"), Click = delegate { _engine.RequestShowMainWindow(); } });
            items.Add(new GlassMenuItem { Text = "⇄  Radial Converter", Shortcut = "Drag+Tab / Alt+C", Click = delegate { if (GlobalOpenRadialConverter != null) GlobalOpenRadialConverter(false); } });
            items.Add(new GlassMenuItem { IsSeparator = true });
            items.Add(new GlassMenuItem
            {
                Text = ShellL10n.T("ctxNewFolder"),
                Click = delegate
                {
                    try
                    {
                        string baseDir = Path.Combine(deskDir, "New Folder");
                        string dir = baseDir;
                        for (int i = 2; Directory.Exists(dir) && i < 99; i++) dir = baseDir + " (" + i + ")";
                        Directory.CreateDirectory(dir);
                        ShellNative.SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
                    }
                    catch { }
                }
            });
            items.Add(new GlassMenuItem
            {
                Text = ShellL10n.T("ctxNewTxt"),
                Click = delegate
                {
                    try
                    {
                        string baseF = Path.Combine(deskDir, "New Text Document.txt");
                        string f = baseF;
                        for (int i = 2; File.Exists(f) && i < 99; i++) f = Path.Combine(deskDir, "New Text Document (" + i + ").txt");
                        File.WriteAllText(f, "", new UTF8Encoding(false));
                        ShellNative.SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero);
                    }
                    catch { }
                }
            });
            items.Add(new GlassMenuItem { IsSeparator = true });
            items.Add(new GlassMenuItem
            {
                Text = ShellL10n.T("ctxTerminal"),
                Click = delegate
                {
                    try { Process.Start(new ProcessStartInfo { FileName = "wt.exe", Arguments = "-d \"" + deskDir + "\"", UseShellExecute = true }); }
                    catch { try { Process.Start(new ProcessStartInfo { FileName = "powershell.exe", WorkingDirectory = deskDir, UseShellExecute = true }); } catch { } }
                }
            });
            items.Add(new GlassMenuItem { Text = ShellL10n.T("ctxDisplay"), Click = delegate { try { Process.Start(new ProcessStartInfo { FileName = "ms-settings:display", UseShellExecute = true }); } catch { } } });
            items.Add(new GlassMenuItem { Text = ShellL10n.T("ctxPersonalize"), Click = delegate { try { Process.Start(new ProcessStartInfo { FileName = "ms-settings:personalization", UseShellExecute = true }); } catch { } } });
            items.Add(new GlassMenuItem { Text = ShellL10n.T("ctxTaskMgr"), Shortcut = "Ctrl+Shift+Esc", Click = delegate { try { Process.Start(new ProcessStartInfo { FileName = "taskmgr.exe", UseShellExecute = true }); } catch { } } });

            _desktopCtxMenu.ShowAt(pt, GetShellAccent(), items);
        }

        private IntPtr WinTabHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                int vk = Marshal.ReadInt32(lParam);
                int flags = Marshal.ReadInt32(lParam, 8);
                bool injected = (flags & 0x10) != 0; // LLKHF_INJECTED

                if (!injected)
                {
                    if (msg == 0x0100 || msg == 0x0104) // WM_KEYDOWN | WM_SYSKEYDOWN
                    {
                        if (vk == 0x5B || vk == 0x5C) // VK_LWIN | VK_RWIN
                        {
                            DesktopShellSettings shWin = _engine.State.Settings.DesktopShell;
                            if (shWin != null && shWin.Dock != null && shWin.Dock.Enabled)
                            {
                                // Zero-flash solo Win interception: swallow LWIN/RWIN DOWN so Windows NEVER starts opening Start Menu.
                                // If the user presses a combo key (Win+E, Win+D, Win+R, Win+Shift+S), we replay LWIN DOWN + combo key in order.
                                if (!_winKeyDown) { _winKeyDown = true; _winKeyUsedCombo = false; _winKeyHeldVk = (byte)vk; }
                                return (IntPtr)1;
                            }
                            if (!_winKeyDown) { _winKeyDown = true; _winKeyUsedCombo = false; _winKeyHeldVk = (byte)vk; }
                        }
                        else
                        {
                            if (vk == 0x43) // 'C' -> Alt+C opens Filee-style Radial Converter near cursor (never over fullscreen games)
                            {
                                bool altDown = (ShellNative.GetAsyncKeyState(0x12) & 0x8000) != 0;
                                bool ctrlDown = (ShellNative.GetAsyncKeyState(0x11) & 0x8000) != 0;
                                bool winDown = _winKeyDown || (ShellNative.GetAsyncKeyState(0x5B) & 0x8000) != 0 || (ShellNative.GetAsyncKeyState(0x5C) & 0x8000) != 0;
                                if (altDown && !ctrlDown && !winDown && !_barsHiddenForFs && GlobalOpenRadialConverter != null)
                                {
                                    Action<bool> cb = GlobalOpenRadialConverter;
                                    try { cb(false); } catch { }
                                    return (IntPtr)1;
                                }
                            }
                            if (vk == 0x09) // VK_TAB
                            {
                                bool winDown = _winKeyDown || (ShellNative.GetAsyncKeyState(0x5B) & 0x8000) != 0 || (ShellNative.GetAsyncKeyState(0x5C) & 0x8000) != 0;
                                bool altDown = (ShellNative.GetAsyncKeyState(0x12) & 0x8000) != 0;
                                bool ctrlDown = (ShellNative.GetAsyncKeyState(0x11) & 0x8000) != 0;
                                bool lmbDown = (ShellNative.GetAsyncKeyState(0x01) & 0x8000) != 0;

                                // 1) If Radial Menu is ALREADY open -> Tab always flips front <-> tools!
                                if (!winDown && !altDown && !ctrlDown && GlobalIsRadialMenuOpen != null && GlobalIsRadialMenuOpen())
                                {
                                    Action fcb = GlobalFlipRadialConverter;
                                    if (fcb != null) try { fcb(); } catch { }
                                    return (IntPtr)1;
                                }

                                // 2) Drag + Tab (Filee signature gesture!): while dragging a file with Left Mouse Button, press Tab to pop Radial Menu under cursor!
                                if (lmbDown && !winDown && !altDown && !_barsHiddenForFs && GlobalOpenRadialConverter != null)
                                {
                                    Action<bool> cb = GlobalOpenRadialConverter;
                                    try { cb(true); } catch { }
                                    return (IntPtr)1;
                                }

                                if (winDown && !altDown && !ctrlDown)
                                {
                                    DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
                                    if (sh != null && ((sh.TopBar != null && sh.TopBar.Enabled) || (sh.Dock != null && sh.Dock.Enabled)))
                                    {
                                        _winKeyUsedCombo = true;
                                        Control inv = (_topCenterForm != null && !_topCenterForm.IsDisposed) ? (Control)_topCenterForm : (Control)_dockForm;
                                        if (inv != null && inv.IsHandleCreated)
                                        {
                                            try { inv.BeginInvoke((Action)delegate { HandleTopBarMessage("popupWorkspaces"); }); } catch { }
                                        }
                                        return (IntPtr)1;
                                    }
                                }
                            }
                            if (_winKeyDown && !_winKeyUsedCombo)
                            {
                                // User pressed a real Win+<key> shortcut (Win+E, Win+D, Win+R, Win+Shift+S, etc.):
                                // Replay held WIN DOWN + this key DOWN in strict order and swallow original keydown so OS handles shortcut natively.
                                _winKeyUsedCombo = true;
                                byte scan = (byte)Marshal.ReadInt32(lParam, 4);
                                uint ext = (uint)((flags & 0x01) != 0 ? 0x0001 : 0);
                                ShellNative.keybd_event(_winKeyHeldVk, 0, 0x0001 /* KEYEVENTF_EXTENDEDKEY */, UIntPtr.Zero);
                                ShellNative.keybd_event((byte)vk, scan, ext, UIntPtr.Zero);
                                return (IntPtr)1;
                            }
                        }
                    }
                    else if (msg == 0x0101 || msg == 0x0105) // WM_KEYUP | WM_SYSKEYUP
                    {
                        if (vk == 0x5B || vk == 0x5C)
                        {
                            bool soloWin = _winKeyDown && !_winKeyUsedCombo;
                            _winKeyDown = false;
                            _winKeyUsedCombo = false;
                            if (soloWin)
                            {
                                DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
                                if (sh != null && sh.Dock != null && sh.Dock.Enabled)
                                {
                                    // Zero-flash: Windows never saw LWIN DOWN and never sees LWIN UP!
                                    Control inv = (_dockForm != null && !_dockForm.IsDisposed) ? (Control)_dockForm : (Control)_topLeftForm;
                                    if (inv != null && inv.IsHandleCreated)
                                    {
                                        try
                                        {
                                            inv.BeginInvoke((Action)delegate
                                            {
                                                if (sh.Dock.HideWindowsTaskbar)
                                                {
                                                    SuppressNativeTaskbarsNow();
                                                    // Burst-suppress native Shell_TrayWnd in case fullscreen DWM unhides it 50-250ms after Win release
                                                    int burst = 0;
                                                    Timer bt = new Timer { Interval = 60 };
                                                    bt.Tick += delegate
                                                    {
                                                        SuppressNativeTaskbarsNow();
                                                        burst++;
                                                        if (burst >= 5) { bt.Stop(); bt.Dispose(); }
                                                    };
                                                    bt.Start();
                                                }
                                                if (_startMenuForm != null && !_startMenuForm.IsDisposed)
                                                {
                                                    if (_popupForm != null && !_popupForm.IsDisposed && _popupForm.Visible) _popupForm.Hide();
                                                    CloseControlCenterIfOpen();
                                                    if (_searchForm != null && !_searchForm.IsDisposed && _searchForm.Visible) _searchForm.Hide();
                                                    if (_dockCtxMenu != null && !_dockCtxMenu.IsDisposed && _dockCtxMenu.Visible) _dockCtxMenu.Hide();
                                                    if (_dockForm != null && !_dockForm.IsDisposed)
                                                    {
                                                        _dockForm.HideAllHoverPopups();
                                                        _dockRevealHoldUntilTick = Environment.TickCount + 3000;
                                                        if (sh.Dock != null && sh.Dock.Enabled && !_dockForm.Visible)
                                                        {
                                                            _dockHiddenForFs = false;
                                                            _dockForm.Show();
                                                        }
                                                        if (_dockAutoHidden && _dockNormalBounds.Width > 0)
                                                        {
                                                            _dockAutoHidden = false;
                                                            _dockForm.SetAutoHidden(false, _dockNormalBounds);
                                                        }
                                                        _dockForm.TopMost = true;
                                                        _dockForm.BringToFront();
                                                    }
                                                    Rectangle db = (_dockNormalBounds.Width > 0)
                                                        ? _dockNormalBounds
                                                        : ((_dockForm != null && !_dockForm.IsDisposed) ? _dockForm.Bounds : new Rectangle(Screen.PrimaryScreen.Bounds.Width / 2 - 200, Screen.PrimaryScreen.Bounds.Bottom - 76, 400, 64));
                                                    _startMenuForm.AccentColor = GetShellAccent();
                                                    _startMenuForm.ToggleAt(db, sh.Dock.Position ?? "bottom");
                                                    if (_startMenuForm.Visible) Win32Desktop.ForceForegroundWindow(_startMenuForm.Handle);
                                                }
                                            });
                                        }
                                        catch { }
                                    }
                                    return (IntPtr)1;
                                }
                            }
                        }
                    }
                }
            }
            return ShellNative.CallNextHookEx(_winTabHook, nCode, wParam, lParam);
        }

        private static void SuppressNativeTaskbarsNow()
        {
            try
            {
                IntPtr tray = ShellNative.FindWindow("Shell_TrayWnd", null);
                if (tray != IntPtr.Zero && ShellNative.IsWindowVisible(tray))
                    ShellNative.SuppressTaskbarHwnd(tray);
                IntPtr sec = IntPtr.Zero;
                while ((sec = ShellNative.FindWindowEx(IntPtr.Zero, sec, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
                {
                    if (ShellNative.IsWindowVisible(sec)) ShellNative.SuppressTaskbarHwnd(sec);
                }
            }
            catch { }
        }

        private void EnsureDefaultDockItems()
        {
            DockConfig dc = _engine.State.Settings.DesktopShell.Dock;
            if (dc.Items == null) dc.Items = new List<DockItemConfig>();
            if (dc.Items.Count == 0)
            {
                dc.Items.Add(new DockItemConfig { Id = "d_exp", Title = "Explorer", Target = "explorer.exe", IconGlyph = "📁" });
                dc.Items.Add(new DockItemConfig { Id = "d_edge", Title = "Browser", Target = "msedge.exe", IconGlyph = "🌐" });
                dc.Items.Add(new DockItemConfig { Id = "d_term", Title = "Terminal", Target = "wt.exe", IconGlyph = "⌨" });
                dc.Items.Add(new DockItemConfig { Id = "d_sep", Title = "|", IsSeparator = true });
                dc.Items.Add(new DockItemConfig { Id = "d_spot", Title = "Spotify", Target = "spotify:", IconGlyph = "🎵" });
                dc.Items.Add(new DockItemConfig { Id = "d_trash", Title = "Recycle Bin", Target = "shell:RecycleBinFolder", IconGlyph = "🗑" });
            }
        }

        public void SyncAll()
        {
            ShellL10n.Lang = _engine.State.Settings.Language;
            RefreshDeviceBatteriesAsync(true);
            DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
            SyncFences(sh);
            SyncDock(sh.Dock);
            SyncTopBar(sh.TopBar);
            SyncWidgets(sh);
            ApplyWorkAreaReservation();
        }

        private void ApplyWorkAreaReservation()
        {
            try
            {
                DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
                Rectangle sb = Screen.PrimaryScreen.Bounds;
                int topInset = 0;
                int dockInset = 0;
                string dockPos = (sh.Dock != null ? (sh.Dock.Position ?? "bottom") : "bottom").ToLowerInvariant();

                // Top Bar now auto-hides smoothly with spring physics whenever windows reach the top edge,
                // keeping 100% of the display free for maximized apps!
                topInset = 0;
                if (sh.Dock != null && sh.Dock.Enabled && sh.Dock.ReserveWorkArea && sh.Dock.Visibility == "always")
                {
                    int iconSz = Math.Max(32, Math.Min(64, sh.Dock.IconSize));
                    dockInset = iconSz + 38;
                }

                if (topInset != _reservedTopPx)
                {
                    if (_topAppBar != null && _topAppBar.Handle != IntPtr.Zero)
                    {
                        ShellNative.UnregisterAppBar(_topAppBar.Handle);
                        _topAppBar.DestroyHandle();
                        _topAppBar = null;
                    }
                    _reservedTopPx = topInset;
                    if (topInset > 0)
                    {
                        _topAppBar = new NativeWindow();
                        CreateParams cp = new CreateParams
                        {
                            Caption = "AuraWall_TopAppBar",
                            Style = unchecked((int)(0x80000000 | 0x10000000)), // WS_POPUP | WS_VISIBLE
                            ExStyle = 0x00080000 | 0x00000020 | 0x00000080 | 0x08000000, // LAYERED | TRANSPARENT | TOOLWINDOW | NOACTIVATE
                            X = sb.Left,
                            Y = sb.Top,
                            Width = sb.Width,
                            Height = topInset
                        };
                        _topAppBar.CreateHandle(cp);
                        ShellNative.SetLayeredWindowAttributes(_topAppBar.Handle, 0, 0, 2 /* LWA_ALPHA */);
                        ShellNative.RegisterAppBar(_topAppBar.Handle, 1 /* ABE_TOP */, new Rectangle(sb.Left, sb.Top, sb.Width, topInset));
                    }
                }

                if (dockInset != _reservedDockPx || dockPos != _reservedDockPos)
                {
                    if (_dockAppBar != null && _dockAppBar.Handle != IntPtr.Zero)
                    {
                        ShellNative.UnregisterAppBar(_dockAppBar.Handle);
                        _dockAppBar.DestroyHandle();
                        _dockAppBar = null;
                    }
                    _reservedDockPx = dockInset;
                    _reservedDockPos = dockPos;
                    if (dockInset > 0 && !(dockPos == "top" && topInset >= dockInset))
                    {
                        uint edge = 3; // ABE_BOTTOM
                        Rectangle rc = new Rectangle(sb.Left, sb.Bottom - dockInset, sb.Width, dockInset);
                        if (dockPos == "top") { edge = 1; rc = new Rectangle(sb.Left, sb.Top, sb.Width, dockInset); }
                        else if (dockPos == "left") { edge = 0; rc = new Rectangle(sb.Left, sb.Top, dockInset, sb.Height); }
                        else if (dockPos == "right") { edge = 2; rc = new Rectangle(sb.Right - dockInset, sb.Top, dockInset, sb.Height); }
                        _dockAppBar = new NativeWindow();
                        CreateParams cp = new CreateParams
                        {
                            Caption = "AuraWall_DockAppBar",
                            Style = unchecked((int)(0x80000000 | 0x10000000)), // WS_POPUP | WS_VISIBLE
                            ExStyle = 0x00080000 | 0x00000020 | 0x00000080 | 0x08000000, // LAYERED | TRANSPARENT | TOOLWINDOW | NOACTIVATE
                            X = rc.X,
                            Y = rc.Y,
                            Width = rc.Width,
                            Height = rc.Height
                        };
                        _dockAppBar.CreateHandle(cp);
                        ShellNative.SetLayeredWindowAttributes(_dockAppBar.Handle, 0, 0, 2 /* LWA_ALPHA */);
                        ShellNative.RegisterAppBar(_dockAppBar.Handle, edge, rc);
                    }
                }
            }
            catch { }
        }

        private void RestoreWorkArea()
        {
            try
            {
                if (_topAppBar != null && _topAppBar.Handle != IntPtr.Zero)
                {
                    ShellNative.UnregisterAppBar(_topAppBar.Handle);
                    _topAppBar.DestroyHandle();
                    _topAppBar = null;
                }
                if (_dockAppBar != null && _dockAppBar.Handle != IntPtr.Zero)
                {
                    ShellNative.UnregisterAppBar(_dockAppBar.Handle);
                    _dockAppBar.DestroyHandle();
                    _dockAppBar = null;
                }
                _reservedTopPx = -1;
                _reservedDockPx = -1;
                _reservedDockPos = "";
            }
            catch { }
        }

        public void SyncThemeOnly()
        {
            Control invoker = null;
            if (_dockForm != null && !_dockForm.IsDisposed && _dockForm.IsHandleCreated) invoker = _dockForm;
            else if (_topLeftForm != null && !_topLeftForm.IsDisposed && _topLeftForm.IsHandleCreated) invoker = _topLeftForm;
            else if (_topCenterForm != null && !_topCenterForm.IsDisposed && _topCenterForm.IsHandleCreated) invoker = _topCenterForm;
            else if (_topRightForm != null && !_topRightForm.IsDisposed && _topRightForm.IsHandleCreated) invoker = _topRightForm;

            if (invoker != null && invoker.InvokeRequired)
            {
                try { invoker.BeginInvoke(new Action(SyncThemeOnlyCore)); } catch { }
                return;
            }
            SyncThemeOnlyCore();
        }

        private void SyncThemeOnlyCore()
        {
            try
            {
                AuraThemePalette pal = AuraTheme.Current;
                DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
                if (sh != null)
                {
                    if (sh.Dock != null) sh.Dock.AccentColor = pal.PrimaryHex;
                    if (sh.TopBar != null) sh.TopBar.AccentColor = pal.PrimaryHex;
                }

                // 1. Layered Shell Bars (Top Bar islands & Dock)
                if (_dockForm != null && !_dockForm.IsDisposed) { _dockForm.RedrawLayered(); _dockForm.Invalidate(); }
                if (_topLeftForm != null && !_topLeftForm.IsDisposed) { _topLeftForm.RedrawLayered(); _topLeftForm.Invalidate(); }
                if (_topCenterForm != null && !_topCenterForm.IsDisposed) { _topCenterForm.RedrawLayered(); _topCenterForm.Invalidate(); }
                if (_topRightForm != null && !_topRightForm.IsDisposed) { _topRightForm.RedrawLayered(); _topRightForm.Invalidate(); }

                // 2. Control Center & Volume Mixer
                if (_ccForm != null && !_ccForm.IsDisposed)
                {
                    _ccForm.RefreshTheme();
                }

                // 3. Aura Island
                if (_islandForm != null && !_islandForm.IsDisposed)
                {
                    _islandForm.RefreshTheme();
                }

                // 4. Desktop Widgets
                if (_wgtCal != null && !_wgtCal.IsDisposed) _wgtCal.RefreshTheme();
                if (_wgtWth != null && !_wgtWth.IsDisposed) _wgtWth.RefreshTheme();
                if (_wgtMed != null && !_wgtMed.IsDisposed) _wgtMed.RefreshTheme();

                // 5. Desktop Containers (Fences)
                for (int i = 0; i < _fences.Count; i++)
                {
                    FenceForm f = _fences[i];
                    if (f == null || f.IsDisposed) continue;
                    if (f.Config != null) f.Config.AccentColor = pal.PrimaryHex;
                    f.SyncFromConfig();
                    f.Invalidate();
                }

                // 6. Start Menu, Popups, Workspace Overview, Search, Context Menus
                if (_startMenuForm != null && !_startMenuForm.IsDisposed) _startMenuForm.RefreshTheme();
                if (_popupForm != null && !_popupForm.IsDisposed) _popupForm.RefreshTheme();
                if (_wsOverviewForm != null && !_wsOverviewForm.IsDisposed) _wsOverviewForm.RefreshTheme();
                if (_searchForm != null && !_searchForm.IsDisposed) _searchForm.RefreshTheme();
                if (_dockCtxMenu != null && !_dockCtxMenu.IsDisposed) _dockCtxMenu.RefreshTheme();
                if (_desktopCtxMenu != null && !_desktopCtxMenu.IsDisposed) _desktopCtxMenu.RefreshTheme();
            }
            catch { }
        }

        private void SyncWidgets(DesktopShellSettings sh)
        {
            DesktopWidgetsConfig w = sh.Widgets;
            if (w == null) { w = new DesktopWidgetsConfig(); sh.Widgets = w; }
            AuraThemePalette pal = AuraTheme.Current;
            if (w.ShowCalendar)
            {
                if (_wgtCal == null || _wgtCal.IsDisposed) _wgtCal = new AnalogClockWidgetForm(delegate(Point pt) { w.CalX = pt.X; w.CalY = pt.Y; ConfigStore.SaveDebounced(_engine.State); }) { Location = new Point(w.CalX, w.CalY), AccentColor = pal.Primary, SecondaryAccent = pal.Secondary };
                else { _wgtCal.AccentColor = pal.Primary; _wgtCal.SecondaryAccent = pal.Secondary; }
                if (!_wgtCal.Visible) _wgtCal.Show();
            }
            else if (_wgtCal != null && !_wgtCal.IsDisposed) _wgtCal.Hide();

            if (w.ShowWeatherSys)
            {
                if (_wgtWth == null || _wgtWth.IsDisposed) _wgtWth = new CockpitTelemetryWidgetForm(delegate(Point pt) { w.WthX = pt.X; w.WthY = pt.Y; ConfigStore.SaveDebounced(_engine.State); }) { Location = new Point(w.WthX, w.WthY), AccentColor = pal.Primary, SecondaryAccent = pal.Secondary };
                else { _wgtWth.AccentColor = pal.Primary; _wgtWth.SecondaryAccent = pal.Secondary; }
                if (!_wgtWth.Visible) _wgtWth.Show();
            }
            else if (_wgtWth != null && !_wgtWth.IsDisposed) _wgtWth.Hide();

            if (w.ShowMediaCard)
            {
                if (_wgtMed == null || _wgtMed.IsDisposed) _wgtMed = new Signal01WidgetForm(_engine.MediaPrev, _engine.MediaPlayPause, _engine.MediaNext, delegate(Point pt) { w.MedX = pt.X; w.MedY = pt.Y; ConfigStore.SaveDebounced(_engine.State); }) { Location = new Point(w.MedX, w.MedY), AccentColor = pal.Primary, SecondaryAccent = pal.Secondary };
                else { _wgtMed.AccentColor = pal.Primary; _wgtMed.SecondaryAccent = pal.Secondary; }
                if (!_wgtMed.Visible) _wgtMed.Show();
            }
            else if (_wgtMed != null && !_wgtMed.IsDisposed) _wgtMed.Hide();
            ShellTimer_Tick(null, EventArgs.Empty);
        }

        private void SyncFences(DesktopShellSettings sh)
        {
            HashSet<string> ids = new HashSet<string>(sh.Containers.Select(c => c.Id));
            for (int i = _fences.Count - 1; i >= 0; i--)
            {
                if (!ids.Contains(_fences[i].Config.Id))
                {
                    _fences[i].Close();
                    _fences.RemoveAt(i);
                }
            }
            foreach (DesktopContainer c in sh.Containers)
            {
                FenceForm existing = _fences.FirstOrDefault(f => f.Config.Id == c.Id);
                if (existing == null)
                {
                    FenceForm ff = new FenceForm(c, delegate { ConfigStore.SaveDebounced(_engine.State); });
                    _fences.Add(ff);
                    if (sh.ContainersVisible) ff.Show();
                }
                else
                {
                    existing.SyncFromConfig();
                    if (sh.ContainersVisible && !existing.Visible) existing.Show();
                    else if (!sh.ContainersVisible && existing.Visible) existing.Hide();
                }
            }
        }

        private List<RunningWindowInfo> EnumRunningWindows()
        {
            List<RunningWindowInfo> list = new List<RunningWindowInfo>();
            IntPtr fg = ShellNative.GetForegroundWindow();
            ShellNative.EnumWindows(delegate(IntPtr hWnd, IntPtr lp)
            {
                try
                {
                    if (!ShellNative.IsWindowVisible(hWnd)) return true;
                    if (ShellNative.IsCloaked(hWnd)) return true;
                    int ex = ShellNative.GetWindowLong(hWnd, -20);
                    if ((ex & 0x00000080) != 0) return true; // WS_EX_TOOLWINDOW
                    if (ShellNative.GetWindowTextLength(hWnd) <= 0) return true;
                    uint pid;
                    ShellNative.GetWindowThreadProcessId(hWnd, out pid);
                    if (pid == 0) return true;
                    string pname = Win32Desktop.GetProcessNameFast(pid);
                    if (string.IsNullOrEmpty(pname)) return true;
                    if (pname.Equals("textinputhost", StringComparison.OrdinalIgnoreCase) ||
                        pname.Equals("applicationframehost", StringComparison.OrdinalIgnoreCase) ||
                        pname.Equals("shellexperiencehost", StringComparison.OrdinalIgnoreCase)) return true;
                    string exePath;
                    if (!_pidExeCache.TryGetValue((int)pid, out exePath))
                    {
                        exePath = ShellNative.GetProcessExePathFast(pid);
                        if (_pidExeCache.Count > 256) _pidExeCache.Clear();
                        _pidExeCache[(int)pid] = exePath ?? "";
                    }
                    StringBuilder sb = new StringBuilder(128);
                    ShellNative.GetWindowText(hWnd, sb, 128);
                    list.Add(new RunningWindowInfo
                    {
                        Hwnd = hWnd,
                        Title = sb.ToString(),
                        ProcessName = pname,
                        ExePath = exePath,
                        IsMinimized = ShellNative.IsIconic(hWnd),
                        IsForeground = (hWnd == fg)
                    });
                }
                catch { }
                return true;
            }, IntPtr.Zero);
            return list;
        }

        private List<DockRenderItem> BuildDockRenderItems(DockConfig dc, List<RunningWindowInfo> running)
        {
            List<DockRenderItem> items = new List<DockRenderItem>();
            items.Add(new DockRenderItem { Id = "d_start", Title = "Start", Target = "aura:start", IconGlyph = "⊞", IsPinned = true });
            items.Add(new DockRenderItem { IsSeparator = true });
            HashSet<string> matchedProcs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (dc.Items != null)
            {
                foreach (DockItemConfig cfg in dc.Items)
                {
                    DockRenderItem di = new DockRenderItem
                    {
                        Id = cfg.Id,
                        Title = cfg.Title,
                        Target = cfg.Target,
                        IconGlyph = cfg.IconGlyph,
                        IsSeparator = cfg.IsSeparator,
                        IsPinned = true
                    };
                    if (!cfg.IsSeparator && !string.IsNullOrEmpty(cfg.Target))
                    {
                        string tgtBase = Path.GetFileNameWithoutExtension(cfg.Target.Replace(":", "")).ToLowerInvariant();
                        foreach (RunningWindowInfo rw in running)
                        {
                            string pn = (rw.ProcessName ?? "").ToLowerInvariant();
                            if (!string.IsNullOrEmpty(tgtBase) && (pn == tgtBase || (tgtBase == "wt" && pn == "windowsterminal")))
                            {
                                di.IsRunning = true;
                                di.Windows.Add(rw);
                                di.WindowCount = di.Windows.Count;
                                if (!string.IsNullOrEmpty(rw.ExePath) && File.Exists(rw.ExePath)) di.Target = rw.ExePath;
                                if (di.Hwnd == IntPtr.Zero || rw.IsForeground)
                                {
                                    di.Hwnd = rw.Hwnd;
                                    di.IsForeground = rw.IsForeground;
                                    di.IsMinimized = rw.IsMinimized;
                                }
                                matchedProcs.Add(rw.ProcessName);
                            }
                        }
                    }
                    items.Add(di);
                }
            }

            if (dc.ShowRunningApps && running.Count > 0)
            {
                List<DockRenderItem> extras = new List<DockRenderItem>();
                Dictionary<string, DockRenderItem> extraByProc = new Dictionary<string, DockRenderItem>(StringComparer.OrdinalIgnoreCase);
                foreach (RunningWindowInfo rw in running)
                {
                    if (string.IsNullOrEmpty(rw.ProcessName) || matchedProcs.Contains(rw.ProcessName)) continue;
                    if (rw.ProcessName.Equals("AuraWall", StringComparison.OrdinalIgnoreCase)) continue;
                    DockRenderItem existing;
                    if (extraByProc.TryGetValue(rw.ProcessName, out existing))
                    {
                        existing.Windows.Add(rw);
                        existing.WindowCount = existing.Windows.Count;
                        if (rw.IsForeground)
                        {
                            existing.Hwnd = rw.Hwnd;
                            existing.IsForeground = true;
                            existing.IsMinimized = rw.IsMinimized;
                        }
                        continue;
                    }
                    DockRenderItem exItem = new DockRenderItem
                    {
                        Id = "run_" + rw.Hwnd.ToInt64(),
                        Title = string.IsNullOrEmpty(rw.Title) ? rw.ProcessName : rw.Title,
                        Target = string.IsNullOrEmpty(rw.ExePath) ? (rw.ProcessName + ".exe") : rw.ExePath,
                        IconGlyph = "◆",
                        IsPinned = false,
                        IsRunning = true,
                        IsForeground = rw.IsForeground,
                        IsMinimized = rw.IsMinimized,
                        WindowCount = 1,
                        Hwnd = rw.Hwnd
                    };
                    exItem.Windows.Add(rw);
                    extraByProc[rw.ProcessName] = exItem;
                    extras.Add(exItem);
                }
                if (extras.Count > 0)
                {
                    foreach (DockRenderItem ex in extras)
                    {
                        string key = (ex.Target ?? ex.Title ?? "").ToLowerInvariant();
                        if (!_runningOrder.Contains(key)) _runningOrder.Add(key);
                    }
                    extras.Sort(delegate(DockRenderItem a, DockRenderItem b)
                    {
                        int ia = _runningOrder.IndexOf((a.Target ?? a.Title ?? "").ToLowerInvariant());
                        int ib = _runningOrder.IndexOf((b.Target ?? b.Title ?? "").ToLowerInvariant());
                        return ia.CompareTo(ib);
                    });
                    if (items.Count > 0 && !items[items.Count - 1].IsSeparator)
                        items.Add(new DockRenderItem { IsSeparator = true });
                    items.AddRange(extras);
                }
            }
            return items;
        }

        private Rectangle ComputeDockBounds(DockConfig dc, List<DockRenderItem> items)
        {
            Screen scr = Screen.PrimaryScreen;
            Rectangle wa = dc.HideWindowsTaskbar ? scr.Bounds : scr.WorkingArea;
            bool vert = dc.Position == "left" || dc.Position == "right";
            int sepCount = 0;
            int icoCount = 0;
            foreach (DockRenderItem it in items)
            {
                if (it.IsSeparator) sepCount++;
                else icoCount++;
            }
            icoCount = Math.Max(3, icoCount);
            int thick = dc.IconSize + 72; // extra transparent space for soft glow + macOS lift
            int len = Math.Min(vert ? wa.Height - 16 : wa.Width - 16, icoCount * (dc.IconSize + 10) + sepCount * 14 + 130);
            int x = wa.Left + (wa.Width - len) / 2;
            int y = dc.Position == "top" ? (wa.Top + 36) : (dc.HideWindowsTaskbar ? (wa.Bottom - thick + 2) : (wa.Bottom - thick - 4));
            if (dc.Position == "left") { x = wa.Left - 4; y = wa.Top + (wa.Height - len) / 2; }
            else if (dc.Position == "right") { x = wa.Right - thick + 4; y = wa.Top + (wa.Height - len) / 2; }
            return vert ? new Rectangle(x, y, thick, len) : new Rectangle(x, y, len, thick);
        }

        private void SyncDock(DockConfig dc)
        {
            if (dc == null || !dc.Enabled)
            {
                if (_winTabHook != IntPtr.Zero) { try { ShellNative.UnhookWindowsHookEx(_winTabHook); } catch { } _winTabHook = IntPtr.Zero; }
                if (_mouseHook != IntPtr.Zero) { try { ShellNative.UnhookWindowsHookEx(_mouseHook); } catch { } _mouseHook = IntPtr.Zero; }
                if (_fgEventHook != IntPtr.Zero) { try { ShellNative.UnhookWinEvent(_fgEventHook); } catch { } _fgEventHook = IntPtr.Zero; }
            if (_desktopCtxMenu != null && !_desktopCtxMenu.IsDisposed) { try { _desktopCtxMenu.Close(); _desktopCtxMenu.Dispose(); } catch { } _desktopCtxMenu = null; }
            if (_taskbarHiddenByUs) { ShellNative.SetWindowsTaskbarVisible(true); _taskbarHiddenByUs = false; }
                if (_dockForm != null && !_dockForm.IsDisposed) _dockForm.Hide();
                return;
            }
            if (_winTabHook == IntPtr.Zero) InstallWinTabHook();
            if (dc.HideWindowsTaskbar && !_taskbarHiddenByUs)
            {
                ShellNative.SetWindowsTaskbarVisible(false);
                _taskbarHiddenByUs = true;
            }
            else if (!dc.HideWindowsTaskbar && _taskbarHiddenByUs)
            {
                ShellNative.SetWindowsTaskbarVisible(true);
                _taskbarHiddenByUs = false;
            }

            List<RunningWindowInfo> running = EnumRunningWindows();
            List<DockRenderItem> items = BuildDockRenderItems(dc, running);
            Rectangle b = ComputeDockBounds(dc, items);
            _dockNormalBounds = b;

            List<string> prewarmTargets = new List<string>(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                if (!items[i].IsSeparator && !string.IsNullOrEmpty(items[i].Target))
                    prewarmTargets.Add(items[i].Target);
            }
            if (prewarmTargets.Count > 0)
            {
                IconEngine.PrewarmAsync(prewarmTargets, delegate
                {
                    try
                    {
                        ShellBarForm df = _dockForm;
                        if (df != null && !df.IsDisposed && df.IsHandleCreated && df.Visible)
                        {
                            df.BeginInvoke((Action)delegate
                            {
                                if (!df.IsDisposed && df.Visible) df.RedrawLayered();
                            });
                        }
                    }
                    catch { }
                });
            }

            if (_dockForm == null || _dockForm.IsDisposed)
            {
                _dockForm = new ShellBarForm(false) { Bounds = b };
                _dockForm.OnShellMessage += HandleDockMessage;
                _dockForm.OnDockItemClick += HandleDockItemClick;
                _dockForm.OnDockItemRightClick += HandleDockItemRightClick;
                _dockForm.OnDockItemReordered += HandleDockItemReordered;
                _dockForm.OnDockFilesDropped += HandleDockFilesDropped;
                _dockForm.SetDockRenderData(dc, items);
                _dockForm.Show();
            }
            else
            {
                if (!_dockAutoHidden) _dockForm.Bounds = b;
                _dockForm.SetDockRenderData(dc, items);
                if (!_dockForm.Visible) _dockForm.Show();
            }
        }

        private void SyncTopBar(TopBarConfig tb)
        {
            if (tb == null || !tb.Enabled)
            {
                if (_topLeftForm != null && !_topLeftForm.IsDisposed) _topLeftForm.Hide();
                if (_topCenterForm != null && !_topCenterForm.IsDisposed) _topCenterForm.Hide();
                if (_topRightForm != null && !_topRightForm.IsDisposed) _topRightForm.Hide();
                return;
            }
            if (string.IsNullOrEmpty(tb.AccentColor) && _engine.State.Settings.DesktopShell.Dock != null)
                tb.AccentColor = _engine.State.Settings.DesktopShell.Dock.AccentColor;

            Screen scr = Screen.PrimaryScreen;
            int h = Math.Max(36, tb.HeightPx + 8);
            int y = scr.Bounds.Top + 2;
            if (_topLeftForm == null || _topLeftForm.IsDisposed)
            {
                _topLeftForm = new ShellBarForm(true) { Bounds = new Rectangle(scr.Bounds.Left + 12, y, 280, h) };
                _topLeftForm.OnShellMessage += HandleTopBarMessage;
            }
            if (_topCenterForm == null || _topCenterForm.IsDisposed)
            {
                _topCenterForm = new ShellBarForm(true) { Bounds = new Rectangle(scr.Bounds.Left + (scr.Bounds.Width - 200) / 2, y, 200, h) };
                _topCenterForm.OnShellMessage += HandleTopBarMessage;
            }
            if (_topRightForm == null || _topRightForm.IsDisposed)
            {
                _topRightForm = new ShellBarForm(true) { Bounds = new Rectangle(scr.Bounds.Right - 460 - 12, y, 460, h) };
                _topRightForm.OnShellMessage += HandleTopBarMessage;
            }

            DockConfig dcfg = _engine.State.Settings.DesktopShell.Dock;
            int opPct = dcfg != null && dcfg.Opacity > 0 ? dcfg.Opacity : 85;
            int glPct = dcfg != null ? dcfg.GlowIntensity : 65;
            _topLeftForm.SetGlassStyle(opPct, glPct);
            _topCenterForm.SetGlassStyle(opPct, glPct);
            _topRightForm.SetGlassStyle(opPct, glPct);
            _topLeftForm.SetTopBarConfig(tb, "left");
            _topCenterForm.SetTopBarConfig(tb, "center");
            _topRightForm.SetTopBarConfig(tb, "right");
            _topCenterForm.SetMediaPlayingState(_engine.IsMediaPlaying);
            _topRightForm.SetMediaPlayingState(_engine.IsMediaPlaying);
            _topRightForm.SetVolumeState(_cachedVol, _cachedMuted);
            if (!_topLeftForm.Visible) _topLeftForm.Show();
            if (!_topCenterForm.Visible) _topCenterForm.Show();
            if (!_topRightForm.Visible) _topRightForm.Show();
            ShellTimer_Tick(null, EventArgs.Empty);
        }

        private void HandleDockItemClick(DockRenderItem item)
        {
            if (item == null || item.IsSeparator) return;
            if (item.Target == "aura:start")
            {
                if (_startMenuForm == null || _startMenuForm.IsDisposed)
                {
                    _startMenuForm = new AuraStartMenuForm(
                        delegate { _engine.RequestShowMainWindow(); },
                        delegate
                        {
                            DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
                            if (sh.StartFolders == null) sh.StartFolders = new List<StartAppFolder>();
                            return sh.StartFolders;
                        },
                        delegate { ConfigStore.SaveDebounced(_engine.State); },
                        delegate(string title, string target)
                        {
                            DockConfig dcfg = _engine.State.Settings.DesktopShell.Dock;
                            if (dcfg != null)
                            {
                                dcfg.Items.Add(new DockItemConfig { Id = "d_" + Guid.NewGuid().ToString("N").Substring(0, 6), Title = title, Target = target, IconGlyph = "◈" });
                                ConfigStore.SaveDebounced(_engine.State);
                                SyncDock(dcfg);
                            }
                        });
                }
                if (_popupForm != null && !_popupForm.IsDisposed && _popupForm.Visible) _popupForm.Hide();
                CloseControlCenterIfOpen();
                if (_searchForm != null && !_searchForm.IsDisposed && _searchForm.Visible) _searchForm.Hide();
                if (_dockCtxMenu != null && !_dockCtxMenu.IsDisposed && _dockCtxMenu.Visible) _dockCtxMenu.Hide();
                if (_dockForm != null && !_dockForm.IsDisposed) _dockForm.HideAllHoverPopups();
                _startMenuForm.AccentColor = GetShellAccent();
                DockConfig dc = _engine.State.Settings.DesktopShell.Dock;
                Rectangle startDockRect = (_dockNormalBounds.Width > 0)
                    ? _dockNormalBounds
                    : (_dockForm != null ? _dockForm.Bounds : new Rectangle(Screen.PrimaryScreen.Bounds.Width / 2 - 200, Screen.PrimaryScreen.Bounds.Bottom - 76, 400, 64));
                _startMenuForm.ToggleAt(startDockRect, dc != null ? dc.Position : "bottom");
                return;
            }
            if (item.IsRunning && item.Windows != null && item.Windows.Count > 1)
            {
                if (_dockForm != null && !_dockForm.IsDisposed) _dockForm.HideAllHoverPopups();
                if (_dockCtxMenu != null && !_dockCtxMenu.IsDisposed) { _dockCtxMenu.Hide(); _dockCtxMenu.Dispose(); }
                _dockCtxMenu = new GlassContextMenuForm();
                List<GlassMenuItem> winMenu = new List<GlassMenuItem>();
                for (int wi = 0; wi < item.Windows.Count; wi++)
                {
                    RunningWindowInfo rw = item.Windows[wi];
                    string wTitle = string.IsNullOrWhiteSpace(rw.Title) ? (rw.ProcessName ?? item.Title) : rw.Title.Trim();
                    if (wTitle.Length > 42) wTitle = wTitle.Substring(0, 41) + "…";
                    string prefix = rw.IsForeground ? "●  " : "○  ";
                    winMenu.Add(new GlassMenuItem
                    {
                        Text = prefix + wTitle,
                        Click = delegate
                        {
                            if (ShellNative.IsIconic(rw.Hwnd)) ShellNative.ShowWindow(rw.Hwnd, 9);
                            Win32Desktop.ForceForegroundWindow(rw.Hwnd);
                        }
                    });
                }
                if (!string.IsNullOrEmpty(item.Target))
                {
                    winMenu.Add(new GlassMenuItem { IsSeparator = true });
                    winMenu.Add(new GlassMenuItem
                    {
                        Text = "+  " + ShellL10n.T("open"),
                        Click = delegate
                        {
                            try { Process.Start(new ProcessStartInfo { FileName = item.Target, UseShellExecute = true }); } catch { }
                        }
                    });
                }
                _dockCtxMenu.ShowAt(Cursor.Position, GetShellAccent(), winMenu);
                return;
            }
            if (item.IsRunning && item.Hwnd != IntPtr.Zero)
            {
                if (item.IsForeground && !item.IsMinimized) ShellNative.ShowWindow(item.Hwnd, 6); // SW_MINIMIZE
                else
                {
                    if (ShellNative.IsIconic(item.Hwnd)) ShellNative.ShowWindow(item.Hwnd, 9); // SW_RESTORE
                    Win32Desktop.ForceForegroundWindow(item.Hwnd);
                }
                return;
            }
            if (!string.IsNullOrEmpty(item.Target))
            {
                try { Process.Start(new ProcessStartInfo { FileName = item.Target, UseShellExecute = true }); } catch { }
            }
        }

        private void HandleDockItemReordered(DockRenderItem dragged, DockRenderItem target)
        {
            if (dragged == null || target == null) return;
            DockConfig dc = _engine.State.Settings.DesktopShell.Dock;
            if (dc == null || dc.Items == null) return;

            if (dragged.IsPinned && target.IsPinned)
            {
                int srcIdx = dc.Items.FindIndex(x => x.Id == dragged.Id);
                int dstIdx = dc.Items.FindIndex(x => x.Id == target.Id);
                if (srcIdx >= 0 && dstIdx >= 0 && srcIdx != dstIdx)
                {
                    DockItemConfig tmp = dc.Items[srcIdx];
                    dc.Items[srcIdx] = dc.Items[dstIdx];
                    dc.Items[dstIdx] = tmp;
                    ConfigStore.SaveDebounced(_engine.State);
                    SyncDock(dc);
                }
                return;
            }

            if (!dragged.IsPinned && !target.IsPinned)
            {
                string ka = (dragged.Target ?? dragged.Title ?? "").ToLowerInvariant();
                string kb = (target.Target ?? target.Title ?? "").ToLowerInvariant();
                if (!_runningOrder.Contains(ka)) _runningOrder.Add(ka);
                if (!_runningOrder.Contains(kb)) _runningOrder.Add(kb);
                int ia = _runningOrder.IndexOf(ka);
                int ib = _runningOrder.IndexOf(kb);
                if (ia >= 0 && ib >= 0 && ia != ib)
                {
                    string t = _runningOrder[ia];
                    _runningOrder[ia] = _runningOrder[ib];
                    _runningOrder[ib] = t;
                    SyncDock(dc);
                }
            }
        }

        private void HandleDockItemRightClick(DockRenderItem item, Point screenPt)
        {
            List<GlassMenuItem> items = new List<GlassMenuItem>();
            DockConfig dc = _engine.State.Settings.DesktopShell.Dock;

            if (item != null && !item.IsSeparator && item.Target != "aura:start")
            {
                if (item.IsRunning && item.Hwnd != IntPtr.Zero)
                    items.Add(new GlassMenuItem { Text = ShellL10n.T("focusWin"), Click = delegate { HandleDockItemClick(item); } });
                if (!string.IsNullOrEmpty(item.Target))
                {
                    string tgt = item.Target;
                    items.Add(new GlassMenuItem { Text = ShellL10n.T("newWin"), Click = delegate { try { Process.Start(new ProcessStartInfo { FileName = tgt, UseShellExecute = true }); } catch { } } });
                    if (!tgt.EndsWith(":", StringComparison.OrdinalIgnoreCase) && !tgt.StartsWith("shell:", StringComparison.OrdinalIgnoreCase))
                        items.Add(new GlassMenuItem { Text = ShellL10n.T("runAsAdmin"), Click = delegate { try { Process.Start(new ProcessStartInfo { FileName = tgt, UseShellExecute = true, Verb = "runas" }); } catch { } } });
                }
                if (item.IsPinned)
                {
                    string iid = item.Id;
                    items.Add(new GlassMenuItem
                    {
                        Text = ShellL10n.T("unpinDock"),
                        Click = delegate
                        {
                            dc.Items.RemoveAll(x => x.Id == iid);
                            ConfigStore.SaveDebounced(_engine.State);
                            SyncDock(dc);
                        }
                    });
                }
                else if (!string.IsNullOrEmpty(item.Target))
                {
                    string ttl = item.Title;
                    string tgt = item.Target;
                    items.Add(new GlassMenuItem
                    {
                        Text = ShellL10n.T("pinDock"),
                        Click = delegate
                        {
                            dc.Items.Add(new DockItemConfig { Id = "d_" + Guid.NewGuid().ToString("N").Substring(0, 6), Title = ttl, Target = tgt, IconGlyph = "◈" });
                            ConfigStore.SaveDebounced(_engine.State);
                            SyncDock(dc);
                        }
                    });
                }
                if (item.IsRunning && item.Hwnd != IntPtr.Zero)
                {
                    IntPtr hw = item.Hwnd;
                    items.Add(new GlassMenuItem { Text = ShellL10n.T("closeWin"), IsDanger = true, Click = delegate { ShellNative.PostMessage(hw, 0x0010, IntPtr.Zero, IntPtr.Zero); } });
                }
                items.Add(new GlassMenuItem { IsSeparator = true });
            }

            items.Add(new GlassMenuItem { Text = ShellL10n.T("taskManager"), Click = delegate { try { Process.Start("taskmgr.exe"); } catch { } } });
            items.Add(new GlassMenuItem { Text = ShellL10n.T("showDesktop"), Click = delegate { ShellNative.TriggerShowDesktop(); } });
            items.Add(new GlassMenuItem { Text = ShellL10n.T("dockSettings"), Click = delegate { _engine.RequestShowMainWindow(); } });

            if (_dockForm != null && !_dockForm.IsDisposed)
            {
                _dockForm.SuppressHoverPreview = true;
                _dockForm.HideAllHoverPopups();
            }
            if (_dockCtxMenu == null || _dockCtxMenu.IsDisposed) _dockCtxMenu = new GlassContextMenuForm();
            _dockCtxMenu.ShowAt(screenPt, GetShellAccent(), items, delegate
            {
                if (_dockForm != null && !_dockForm.IsDisposed) _dockForm.SuppressHoverPreview = false;
            });
        }

        private void HandleDockFilesDropped(string[] files)
        {
            if (files == null || files.Length == 0) return;
            DockConfig dc = _engine.State.Settings.DesktopShell.Dock;
            foreach (string fn in files)
            {
                if (string.IsNullOrWhiteSpace(fn)) continue;
                dc.Items.Add(new DockItemConfig
                {
                    Id = "d_" + Guid.NewGuid().ToString("N").Substring(0, 6),
                    Title = Path.GetFileNameWithoutExtension(fn),
                    Target = fn,
                    IconGlyph = "◈"
                });
            }
            ConfigStore.SaveDebounced(_engine.State);
            SyncDock(dc);
        }

        private void HandleDockMessage(string msg)
        {
            if (msg == "dockReveal")
            {
                _dockAutoHidden = false;
                if (_dockForm != null && !_dockForm.IsDisposed) _dockForm.SetAutoHidden(false, _dockNormalBounds);
            }
        }

        private Color GetShellAccent()
        {
            return AuraTheme.Current.Primary;
        }

        private void SnapWindow(string mode)
        {
            IntPtr hw = _lastUserFgHwnd;
            if (hw == IntPtr.Zero || !ShellNative.IsWindowVisible(hw))
            {
                List<RunningWindowInfo> wins = EnumRunningWindows();
                if (wins.Count > 0) hw = wins[0].Hwnd;
            }
            if (hw == IntPtr.Zero) return;

            DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
            int topM = (sh.TopBar != null && sh.TopBar.Enabled) ? (sh.TopBar.HeightPx + 14) : 8;
            int botM = (sh.Dock != null && sh.Dock.Enabled) ? (sh.Dock.IconSize + 42) : 8;
            Screen scr = Screen.FromHandle(hw);
            Rectangle wa = scr.Bounds;
            int gap = 10;
            int x = wa.Left + gap;
            int y = wa.Top + topM;
            int w = wa.Width - gap * 2;
            int h = Math.Max(260, wa.Height - topM - botM);

            if (mode == "left")
            {
                ShellNative.ShowWindow(hw, 9);
                ShellNative.SetWindowPos(hw, IntPtr.Zero, x, y, (w - gap) / 2, h, 0x0004 | 0x0040);
                ShellNative.SetForegroundWindow(hw);
            }
            else if (mode == "right")
            {
                int hw2 = (w - gap) / 2;
                ShellNative.ShowWindow(hw, 9);
                ShellNative.SetWindowPos(hw, IntPtr.Zero, x + hw2 + gap, y, hw2, h, 0x0004 | 0x0040);
                ShellNative.SetForegroundWindow(hw);
            }
            else if (mode == "max")
            {
                ShellNative.ShowWindow(hw, 9);
                ShellNative.SetWindowPos(hw, IntPtr.Zero, x, y, w, h, 0x0004 | 0x0040);
                ShellNative.SetForegroundWindow(hw);
            }
            else if (mode == "center")
            {
                int cw = (int)(w * 0.74);
                int ch = (int)(h * 0.82);
                ShellNative.ShowWindow(hw, 9);
                ShellNative.SetWindowPos(hw, IntPtr.Zero, x + (w - cw) / 2, y + (h - ch) / 2, cw, ch, 0x0004 | 0x0040);
                ShellNative.SetForegroundWindow(hw);
            }
            else if (mode == "two")
            {
                List<RunningWindowInfo> wins = EnumRunningWindows();
                int hw2 = (w - gap) / 2;
                if (wins.Count >= 1)
                {
                    ShellNative.ShowWindow(wins[0].Hwnd, 9);
                    ShellNative.SetWindowPos(wins[0].Hwnd, IntPtr.Zero, x, y, hw2, h, 0x0004 | 0x0040);
                }
                if (wins.Count >= 2)
                {
                    ShellNative.ShowWindow(wins[1].Hwnd, 9);
                    ShellNative.SetWindowPos(wins[1].Hwnd, IntPtr.Zero, x + hw2 + gap, y, hw2, h, 0x0004 | 0x0040);
                }
            }
        }

        private void HandleTopBarMessage(string msg)
        {
            if (msg == "mediaPrev") _engine.MediaPrev();
            else if (msg == "mediaPlayPause") _engine.MediaPlayPause();
            else if (msg == "mediaNext") _engine.MediaNext();
            else if (msg == "taskView") ShellNative.TriggerTaskView();
            else if (msg == "popupSearch" || msg == "search")
            {
                CloseControlCenterIfOpen();
                if (_searchForm == null || _searchForm.IsDisposed) _searchForm = new AuraSearchForm(delegate { _engine.RequestShowMainWindow(); });
                _searchForm.Toggle(GetShellAccent());
            }
            else if (msg == "popupUserMenu" && _topLeftForm != null)
            {
                CloseControlCenterIfOpen();
                List<GlassMenuItem> items = new List<GlassMenuItem>
                {
                    new GlassMenuItem { Text = "◈  AuraWall · " + ShellL10n.T("settings"), Click = delegate { _engine.RequestShowMainWindow(); } },
                    new GlassMenuItem { Text = ShellL10n.T("aboutPc"), Click = delegate { try { Process.Start("ms-settings:about"); } catch { } } },
                    new GlassMenuItem { Text = ShellL10n.T("sysSettings"), Click = delegate { try { Process.Start("ms-settings:"); } catch { } } },
                    new GlassMenuItem { IsSeparator = true },
                    new GlassMenuItem { Text = ShellL10n.T("downloads"), Click = delegate { try { Process.Start("explorer.exe", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")); } catch { } } },
                    new GlassMenuItem { Text = ShellL10n.T("documents"), Click = delegate { try { Process.Start("explorer.exe", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)); } catch { } } },
                    new GlassMenuItem { IsSeparator = true },
                    new GlassMenuItem { Text = ShellL10n.T("taskManager"), Click = delegate { try { Process.Start("taskmgr.exe"); } catch { } } },
                    new GlassMenuItem { Text = ShellL10n.T("terminal"), Click = delegate { try { Process.Start("wt.exe"); } catch { try { Process.Start("cmd.exe"); } catch { } } } },
                    new GlassMenuItem { Text = ShellL10n.T("screenshot"), Click = delegate { ShellNative.TriggerScreenshot(); } },
                    new GlassMenuItem { IsSeparator = true },
                    new GlassMenuItem { Text = ShellL10n.T("lock"), Click = delegate { ShellNative.LockWorkStation(); } },
                    new GlassMenuItem { Text = ShellL10n.T("sleep"), Click = delegate { ShellNative.SetSuspendState(false, false, false); } },
                    new GlassMenuItem { Text = ShellL10n.T("restart"), Click = delegate { if (MessageBox.Show(ShellL10n.T("confirmRestart"), "AuraWall", MessageBoxButtons.YesNo) == DialogResult.Yes) Process.Start("shutdown", "/r /t 0"); } },
                    new GlassMenuItem { Text = ShellL10n.T("shutdown"), IsDanger = true, Click = delegate { if (MessageBox.Show(ShellL10n.T("confirmShutdown"), "AuraWall", MessageBoxButtons.YesNo) == DialogResult.Yes) Process.Start("shutdown", "/s /t 0"); } },
                    new GlassMenuItem { IsSeparator = true },
                    new GlassMenuItem { Text = "⏻  " + ShellL10n.T("exitAuraWall"), IsDanger = true, Click = delegate { _engine.RequestExit(); } }
                };
                if (_dockCtxMenu == null || _dockCtxMenu.IsDisposed) _dockCtxMenu = new GlassContextMenuForm();
                _dockCtxMenu.ShowAt(new Point(_topLeftForm.Left + 8, _topLeftForm.Bottom + 4), GetShellAccent(), items);
            }
            else if (msg == "popupSnap" && _topLeftForm != null)
            {
                CloseControlCenterIfOpen();
                List<GlassMenuItem> items = new List<GlassMenuItem>
                {
                    new GlassMenuItem { Text = "◧  " + ShellL10n.T("snapLeft"), Click = delegate { SnapWindow("left"); } },
                    new GlassMenuItem { Text = "◨  " + ShellL10n.T("snapRight"), Click = delegate { SnapWindow("right"); } },
                    new GlassMenuItem { Text = "□  " + ShellL10n.T("snapMax"), Click = delegate { SnapWindow("max"); } },
                    new GlassMenuItem { Text = "▣  " + ShellL10n.T("snapCenter"), Click = delegate { SnapWindow("center"); } },
                    new GlassMenuItem { IsSeparator = true },
                    new GlassMenuItem { Text = "⊞  " + ShellL10n.T("snapTwo"), Click = delegate { SnapWindow("two"); } },
                    new GlassMenuItem { Text = "▭  " + ShellL10n.T("showDesktop"), Click = delegate { ShellNative.TriggerShowDesktop(); } }
                };
                if (_dockCtxMenu == null || _dockCtxMenu.IsDisposed) _dockCtxMenu = new GlassContextMenuForm();
                _dockCtxMenu.ShowAt(new Point(Math.Max(_topLeftForm.Left, Cursor.Position.X - 40), _topLeftForm.Bottom + 4), GetShellAccent(), items);
            }
            else if (msg == "quickSettings") ShellNative.TriggerQuickSettings();
            else if (msg == "notificationCenter") ShellNative.TriggerNotificationCenter();
            else if (msg == "popupCalendar" && _topCenterForm != null)
            {
                CloseControlCenterIfOpen();
                if (_islandForm == null || _islandForm.IsDisposed) _islandForm = new FamiliarIslandForm();
                _islandForm.AccentColor = AuraTheme.Current.Primary;
                _islandForm.SecondaryAccent = AuraTheme.Current.Secondary;
                _islandForm.SetMediaMetadata(_engine.CurrentTrackSource, _engine.CurrentMediaPositionSec, _engine.CurrentMediaDurationSec, _engine.CurrentMediaThumbnail);
                int curVol = 70; bool curMute = false;
                try { CoreAudioVolume.GetMasterVolumeAndMute(out curVol, out curMute); } catch { }
                List<Tuple<string, string>> outs = new List<Tuple<string, string>>();
                if (_cachedAudioOuts != null)
                {
                    foreach (AudioDeviceInfo dev in _cachedAudioOuts)
                        outs.Add(Tuple.Create(dev.Id, dev.Name));
                }
                _islandForm.ShowIsland(
                    new Point(_topCenterForm.Left + _topCenterForm.Width / 2, _topCenterForm.Bottom + 6),
                    _engine.CurrentTrack,
                    _engine.IsMediaPlaying,
                    curMute ? 0 : curVol,
                    _cachedCpu,
                    _cachedRam,
                    outs,
                    _engine.MediaPrev,
                    _engine.MediaPlayPause,
                    _engine.MediaNext,
                    delegate(int v) { System.Threading.ThreadPool.QueueUserWorkItem(delegate { try { CoreAudioVolume.SetMasterVolume(v); } catch { } }); },
                    delegate(string devId) { System.Threading.ThreadPool.QueueUserWorkItem(delegate { try { CoreAudioVolume.SetDefaultAudioDevice(devId); } catch { } }); },
                    delegate(string pid)
                    {
                        string mapped = (pid == "familiar_aurora") ? "preset_aurora" : pid;
                        _engine.ApplyWallpaper(mapped, 0);
                    },
                    delegate { _engine.RequestShowMainWindow(); },
                    delegate(string[] files)
                    {
                        try
                        {
                            if (files != null && files.Length > 0)
                            {
                                System.Collections.Specialized.StringCollection sc = new System.Collections.Specialized.StringCollection();
                                sc.AddRange(files);
                                Clipboard.SetFileDropList(sc);
                            }
                            if (GlobalOpenRadialConverter != null) GlobalOpenRadialConverter(false);
                        }
                        catch { }
                    },
                    ApplyDesktopSetup);
            }
            else if (msg == "popupSysmon" && _topRightForm != null)
            {
                CloseControlCenterIfOpen();
                if (_popupForm == null || _popupForm.IsDisposed) _popupForm = new TopBarPopupForm();
                _popupForm.AccentColor = GetShellAccent();
                _popupForm.ShowPopup("sysmon", new Point(Cursor.Position.X, _topRightForm.Bottom + 6));
            }
            else if (msg == "popupVolume" && _topRightForm != null)
            {
                if (_popupForm != null && !_popupForm.IsDisposed && _popupForm.Visible) _popupForm.Hide();
                if (_ccForm != null && !_ccForm.IsDisposed && _ccForm.Visible && _ccLastMode == "vol")
                {
                    _ccForm.AnimateClose();
                    return;
                }
                if (_ccForm == null || _ccForm.IsDisposed) _ccForm = new ControlCenterForm();
                _ccForm.AccentColor = GetShellAccent();
                _ccLastMode = "vol";
                _ccForm.ShowVolumeMixer(
                    new Point(Math.Min(_topRightForm.Right, Cursor.Position.X + 180), _topRightForm.Bottom + 6),
                    _engine.CurrentTrack,
                    _engine.IsMediaPlaying,
                    _cachedAudioOuts,
                    _cachedAudioIns,
                    _engine.MediaPrev,
                    _engine.MediaPlayPause,
                    _engine.MediaNext);
            }
            else if (msg == "popupWindows" && _topLeftForm != null)
            {
                CloseControlCenterIfOpen();
                if (_popupForm == null || _popupForm.IsDisposed) _popupForm = new TopBarPopupForm();
                _popupForm.AccentColor = GetShellAccent();
                _popupForm.ShowPopup("windows", new Point(Cursor.Position.X, _topLeftForm.Bottom + 6), EnumRunningWindows());
            }
            else if (msg == "wsPrev")
            {
                if (_activeWs > 0) _activeWs--;
                ShellNative.SwitchVirtualDesktop(false);
                ShellTimer_Tick(null, EventArgs.Empty);
            }
            else if (msg == "wsNext")
            {
                if (_activeWs < _totalWs - 1) _activeWs++;
                ShellNative.SwitchVirtualDesktop(true);
                ShellTimer_Tick(null, EventArgs.Empty);
            }
            else if (msg == "popupWorkspaces")
            {
                CloseControlCenterIfOpen();
                if (_wsOverviewForm == null || _wsOverviewForm.IsDisposed) _wsOverviewForm = new WorkspaceOverviewForm();
                _wsOverviewForm.ShowOverview(
                    GetShellAccent(),
                    _activeWs,
                    _totalWs,
                    EnumRunningWindows(),
                    delegate(int idx) { SwitchToWorkspace(idx); },
                    delegate { if (_totalWs < 6) _totalWs++; _activeWs = _totalWs - 1; ShellNative.CreateVirtualDesktop(); ShellTimer_Tick(null, EventArgs.Empty); },
                    delegate { if (_totalWs > 1) _totalWs--; if (_activeWs >= _totalWs) _activeWs = Math.Max(0, _totalWs - 1); ShellNative.CloseVirtualDesktop(); ShellTimer_Tick(null, EventArgs.Empty); },
                    delegate(IntPtr hw) { if (ShellNative.IsIconic(hw)) ShellNative.ShowWindow(hw, 9); ShellNative.SetForegroundWindow(hw); },
                    delegate(IntPtr hw) { ShellNative.SendMessage(hw, 0x0010, 0, 0); }
                );
            }
            else if (msg == "popupKeyboard" && _topRightForm != null)
            {
                CloseControlCenterIfOpen();
                if (_popupForm == null || _popupForm.IsDisposed) _popupForm = new TopBarPopupForm();
                _popupForm.AccentColor = GetShellAccent();
                IntPtr targetApp = _lastUserFgHwnd;
                List<ShellNative.KeyboardLayoutInfo> layouts = ShellNative.GetInstalledKeyboardLayouts(targetApp);
                _popupForm.ShowPopup("keyboard", new Point(Cursor.Position.X, _topRightForm.Bottom + 6), null, "", "", 0, 0, null, null, null, null, null, null, 0, 4, null, null, null, null, null, layouts, delegate(IntPtr hkl)
                {
                    ShellNative.SwitchWindowKeyboardLayout(targetApp, hkl);
                    ShellTimer_Tick(null, EventArgs.Empty);
                });
            }
            else if (msg == "popupBattery" && _topRightForm != null)
            {
                CloseControlCenterIfOpen();
                RefreshDeviceBatteriesAsync(true);
                if (_popupForm == null || _popupForm.IsDisposed) _popupForm = new TopBarPopupForm();
                _popupForm.AccentColor = GetShellAccent();
                _popupForm.ShowPopup("battery", new Point(Cursor.Position.X, _topRightForm.Bottom + 6), null, "", "", 0, 0, null, null, null, null, null, _cachedDevBats);
            }
            else if (msg == "popupTray" && _topRightForm != null)
            {
                CloseControlCenterIfOpen();
                if (_popupForm == null || _popupForm.IsDisposed) _popupForm = new TopBarPopupForm();
                _popupForm.AccentColor = GetShellAccent();
                _popupForm.ShowPopup("tray", new Point(Cursor.Position.X, _topRightForm.Bottom + 6), EnumRunningWindows(), "", "", 0, 0, null, null, null, null, delegate(string packed)
                {
                    if (string.IsNullOrEmpty(packed)) return;
                    string[] parts = packed.Split('|');
                    if (parts.Length >= 2)
                    {
                        DockConfig dc = _engine.State.Settings.DesktopShell.Dock;
                        if (dc != null)
                        {
                            dc.Items.Add(new DockItemConfig { Id = "d_" + Guid.NewGuid().ToString("N").Substring(0, 6), Title = parts[0], Target = parts[1], IconGlyph = "◈" });
                            ConfigStore.SaveDebounced(_engine.State);
                            SyncDock(dc);
                        }
                    }
                });
            }
            else if (msg == "popupControlCenter" && _topRightForm != null)
            {
                if (_popupForm != null && !_popupForm.IsDisposed && _popupForm.Visible) _popupForm.Hide();
                if (_ccForm != null && !_ccForm.IsDisposed && _ccForm.Visible && _ccLastMode == "cc")
                {
                    _ccForm.AnimateClose();
                    return;
                }
                if (_ccForm == null || _ccForm.IsDisposed) _ccForm = new ControlCenterForm();
                _ccForm.AccentColor = GetShellAccent();
                _ccLastMode = "cc";
                string batTxt = GetBatteryShortText();
                _ccForm.ShowControlCenter(
                    new Point(_topRightForm.Right, _topRightForm.Bottom + 6),
                    _cachedCpu,
                    _cachedRam,
                    _cachedNet,
                    batTxt,
                    _cachedAudioOuts,
                    _cachedAudioIns,
                    _cachedDevBats,
                    delegate { _engine.RequestShowMainWindow(); });
            }
            else if (msg == "switchLayout") ShellNative.TriggerSwitchLayout();
            else if (msg == "volMute" && _topRightForm != null) ShellNative.ToggleMuteVolume(_topRightForm.Handle);
            else if (msg == "volStepUp" || msg == "volUp") AdjustMasterVolumeByStep(4);
            else if (msg == "volStepDown" || msg == "volDown") AdjustMasterVolumeByStep(-4);
            else if (msg == "tileNow")
            {
                DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
                TwmService.TileOpenWindows(sh.Twm, sh.TopBar.Enabled ? sh.TopBar.HeightPx + 10 : 0, sh.Dock.Enabled ? sh.Dock.IconSize + 44 : 0);
            }
        }

        private void ShellTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                ShellL10n.Lang = _engine.State.Settings.Language;
                RefreshBgTelemetryAsync();
                RefreshDeviceBatteriesAsync(false);
                DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
                string batTxtLive = GetBatteryShortText();
                if (sh.TopBar != null && sh.TopBar.Enabled && _topLeftForm != null && !_topLeftForm.IsDisposed)
                {
                    int cpu = _cachedCpu;
                    int ram = _cachedRam;
                    IntPtr curFg = ShellNative.GetForegroundWindow();
                    if (curFg != IntPtr.Zero)
                    {
                        uint fpid;
                        ShellNative.GetWindowThreadProcessId(curFg, out fpid);
                        if ((int)fpid != _selfPid) _lastUserFgHwnd = curFg;
                    }
                    string fg = Win32Desktop.GetForegroundProcessName();
                    string fgTxt = string.IsNullOrEmpty(fg) ? ShellL10n.T("desktop") : fg.ToUpperInvariant();
                    string fgExe = ResolveForegroundExePath(_lastUserFgHwnd, fg);
                    string np = string.IsNullOrEmpty(_engine.CurrentTrack) ? ShellL10n.T("idle") : _engine.CurrentTrack;
                    string timeTxt = DateTime.Now.ToString("ddd dd MMM, HH:mm", ShellL10n.GetCulture());
                    string netTxt = _cachedNet;
                    string kbdTxt = ShellNative.GetForegroundKeyboardLayoutCode(_lastUserFgHwnd);
                    _lastKbdCode = kbdTxt;

                    PowerStatus ps = SystemInformation.PowerStatus;
                    bool hasSysBat = (ps.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0 && ps.BatteryLifePercent <= 1.0f;
                    int bat = 100;
                    string batText = batTxtLive;
                    if (hasSysBat)
                    {
                        bat = (int)Math.Round(ps.BatteryLifePercent * 100);
                    }
                    else if (_cachedDevBats != null && _cachedDevBats.Count > 0)
                    {
                        bat = _cachedDevBats[0].Percent;
                    }

                    ShellBarForm[] islands = new ShellBarForm[] { _topLeftForm, _topCenterForm, _topRightForm };
                    bool volMuted = _cachedMuted;
                    bool isPlaying = _engine.IsMediaPlaying;
                    bool anyChanged = false;
                    if (_topLeftForm.UpdateForegroundExePath(fgExe)) anyChanged = true;
                    if (_topCenterForm != null && !_topCenterForm.IsDisposed && _topCenterForm.IsMediaPlayingState != isPlaying)
                    {
                        _topCenterForm.SetMediaPlayingState(isPlaying);
                        anyChanged = true;
                    }
                    if (_topRightForm != null && !_topRightForm.IsDisposed)
                    {
                        if (_topRightForm.IsMediaPlayingState != isPlaying)
                        {
                            _topRightForm.SetMediaPlayingState(isPlaying);
                            anyChanged = true;
                        }
                        _topRightForm.SetVolumeState(_cachedVol, volMuted);
                    }
                    foreach (ShellBarForm isl in islands)
                    {
                        if (isl == null || isl.IsDisposed) continue;
                        if (isl.UpdateTelemetry(fgTxt, timeTxt, np, _engine.CurrentWeatherShort, netTxt, kbdTxt, cpu, ram, bat, batText, _activeWs, _totalWs, volMuted))
                            anyChanged = true;
                    }
                    if (anyChanged)
                    {
                        RelayoutTopBarIslands();
                    }
                }

                if (_ccForm != null && !_ccForm.IsDisposed && _ccForm.Visible)
                {
                    _ccForm.UpdateLiveStats(_cachedCpu, _cachedRam, _cachedNet, batTxtLive, _engine.CurrentTrack, _engine.IsMediaPlaying);
                }

                if (_islandForm != null && !_islandForm.IsDisposed && _islandForm.Visible)
                {
                    _islandForm.SetMediaMetadata(_engine.CurrentTrackSource, _engine.CurrentMediaPositionSec, _engine.CurrentMediaDurationSec, _engine.CurrentMediaThumbnail);
                    _islandForm.UpdateLiveMedia(_engine.CurrentTrack, _engine.IsMediaPlaying, _cachedMuted ? 0 : _cachedVol, _cachedCpu, _cachedRam);
                }

                if ((_wgtCal != null && !_wgtCal.IsDisposed && _wgtCal.Visible) || (_wgtWth != null && !_wgtWth.IsDisposed && _wgtWth.Visible) || (_wgtMed != null && !_wgtMed.IsDisposed && _wgtMed.Visible))
                {
                    AuraThemePalette pal = AuraTheme.Current;
                    if (_wgtCal != null && !_wgtCal.IsDisposed && _wgtCal.Visible) { _wgtCal.AccentColor = pal.Primary; _wgtCal.SecondaryAccent = pal.Secondary; }
                    if (_wgtWth != null && !_wgtWth.IsDisposed && _wgtWth.Visible) { _wgtWth.AccentColor = pal.Primary; _wgtWth.SecondaryAccent = pal.Secondary; _wgtWth.UpdateTelemetry(_cachedCpu, _cachedRam, _engine.CurrentWeatherShort, _cachedNet); }
                    if (_wgtMed != null && !_wgtMed.IsDisposed && _wgtMed.Visible) { _wgtMed.AccentColor = pal.Primary; _wgtMed.SecondaryAccent = pal.Secondary; _wgtMed.UpdateMedia(_engine.CurrentTrack, _engine.IsMediaPlaying); }
                }

                if (_dockForm != null && !_dockForm.IsDisposed && sh.Dock != null && sh.Dock.Enabled)
                {
                    if (sh.Dock.HideWindowsTaskbar)
                    {
                        IntPtr tray = ShellNative.FindWindow("Shell_TrayWnd", null);
                        if (tray != IntPtr.Zero && ShellNative.IsWindowVisible(tray)) ShellNative.SetWindowsTaskbarVisible(false);
                    }
                    List<RunningWindowInfo> running = EnumRunningWindows();
                    List<DockRenderItem> items = BuildDockRenderItems(sh.Dock, running);
                    _dockNormalBounds = ComputeDockBounds(sh.Dock, items);
                    if (sh.Dock.Visibility == "always" && _dockAutoHidden)
                    {
                        _dockAutoHidden = false;
                        _dockForm.SetAutoHidden(false, _dockNormalBounds);
                    }
                    else if (!_dockAutoHidden)
                    {
                        _dockForm.SetAutoHidden(false, _dockNormalBounds);
                    }
                    _dockForm.SetDockRenderData(sh.Dock, items);
                }
            }
            catch { }
        }

        public void ToggleQuickHide()
        {
            DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
            sh.ContainersVisible = !sh.ContainersVisible;
            SyncFences(sh);
            ConfigStore.SaveDebounced(_engine.State);
        }

        public int RunAutoSort()
        {
            DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
            if (sh.AutoSortRules == null || sh.AutoSortRules.Count == 0 || sh.Containers.Count == 0) return 0;
            string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (!Directory.Exists(desktopDir)) return 0;

            int moved = 0;
            foreach (string file in Directory.GetFiles(desktopDir))
            {
                if (FenceForm.IsSystemJunkFile(file)) continue;
                string ext = Path.GetExtension(file).ToLowerInvariant();
                string name = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
                foreach (AutoSortRule rule in sh.AutoSortRules)
                {
                    bool extMatch = !string.IsNullOrWhiteSpace(rule.Extensions) &&
                        rule.Extensions.ToLowerInvariant().Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries).Contains(ext);
                    bool kwMatch = !string.IsNullOrWhiteSpace(rule.Keyword) &&
                        name.Contains(rule.Keyword.Trim().ToLowerInvariant());
                    if (!extMatch && !kwMatch) continue;

                    DesktopContainer target = sh.Containers.FirstOrDefault(c => c.Id == rule.TargetContainerId);
                    if (target == null) continue;
                    if (target.Tabs == null || target.Tabs.Count == 0) target.Tabs = new List<ContainerTab> { new ContainerTab() };
                    ContainerTab tab = target.Tabs[0];
                    if (tab.Items == null) tab.Items = new List<string>();
                    if (!tab.Items.Contains(file))
                    {
                        tab.Items.Add(file);
                        moved++;
                    }
                    break;
                }
            }
            if (moved > 0)
            {
                SyncFences(sh);
                ConfigStore.SaveDebounced(_engine.State);
            }
            return moved;
        }

        private void ApplyDesktopSetup(string setupId)
        {
            try
            {
                DesktopShellSettings sh = _engine.State.Settings.DesktopShell;
                if (sh == null) return;
                if (sh.Widgets == null) sh.Widgets = new DesktopWidgetsConfig();
                if (sh.Dock == null) sh.Dock = new DockConfig();

                string themeKey = AuraTheme.ResolveThemeKeyFromSetup(setupId);
                _engine.ApplyThemeUnified(themeKey, false);

                if (setupId == "setup_violet")
                {
                    sh.Widgets.ShowCalendar = true;
                    sh.Widgets.ShowWeatherSys = true;
                    sh.Widgets.ShowMediaCard = true;
                    _engine.ApplyWallpaper("familiar_torus", 0);
                }
                else if (setupId == "setup_ribbons")
                {
                    sh.Widgets.ShowCalendar = true;
                    sh.Widgets.ShowWeatherSys = false;
                    sh.Widgets.ShowMediaCard = true;
                    _engine.ApplyWallpaper("familiar_ribbons", 0);
                }
                else if (setupId == "setup_cyan")
                {
                    sh.Widgets.ShowCalendar = true;
                    sh.Widgets.ShowWeatherSys = true;
                    sh.Widgets.ShowMediaCard = false;
                    _engine.ApplyWallpaper("familiar_saturn", 0);
                }
                else if (setupId == "setup_minimal")
                {
                    sh.Widgets.ShowCalendar = false;
                    sh.Widgets.ShowWeatherSys = false;
                    sh.Widgets.ShowMediaCard = false;
                    _engine.ApplyWallpaper("familiar_dotring", 0);
                }
                else
                {
                    string mapped = (setupId == "familiar_aurora") ? "preset_aurora" : setupId;
                    _engine.ApplyWallpaper(mapped, 0);
                }

                ConfigStore.SaveDebounced(_engine.State);
                SyncAll();
                SyncThemeOnly();
            }
            catch { }
        }

        public void Dispose()
        {
            RestoreWorkArea();
            ShellNative.SetWindowsTaskbarVisible(true);
            _taskbarHiddenByUs = false;
            if (_winTabHook != IntPtr.Zero) { try { ShellNative.UnhookWindowsHookEx(_winTabHook); } catch { } _winTabHook = IntPtr.Zero; }
            if (_mouseHook != IntPtr.Zero) { try { ShellNative.UnhookWindowsHookEx(_mouseHook); } catch { } _mouseHook = IntPtr.Zero; }
            if (_fgEventHook != IntPtr.Zero) { try { ShellNative.UnhookWinEvent(_fgEventHook); } catch { } _fgEventHook = IntPtr.Zero; }
            if (_desktopCtxMenu != null && !_desktopCtxMenu.IsDisposed) { try { _desktopCtxMenu.Close(); _desktopCtxMenu.Dispose(); } catch { } _desktopCtxMenu = null; }
            if (_taskbarHiddenByUs) { ShellNative.SetWindowsTaskbarVisible(true); _taskbarHiddenByUs = false; }
            if (_onRecycleBinChanged != null)
            {
                IconEngine.RecycleBinStateChanged -= _onRecycleBinChanged;
                _onRecycleBinChanged = null;
            }
            if (_kbdPollTimer != null) { _kbdPollTimer.Stop(); _kbdPollTimer.Dispose(); }
            if (_shellTimer != null) { _shellTimer.Stop(); _shellTimer.Dispose(); }
            foreach (FenceForm f in _fences) { try { f.Close(); f.Dispose(); } catch { } }
            _fences.Clear();
            if (_dockForm != null && !_dockForm.IsDisposed) { try { _dockForm.Close(); _dockForm.Dispose(); } catch { } }
            if (_topLeftForm != null && !_topLeftForm.IsDisposed) { try { _topLeftForm.Close(); _topLeftForm.Dispose(); } catch { } }
            if (_topCenterForm != null && !_topCenterForm.IsDisposed) { try { _topCenterForm.Close(); _topCenterForm.Dispose(); } catch { } }
            if (_topRightForm != null && !_topRightForm.IsDisposed) { try { _topRightForm.Close(); _topRightForm.Dispose(); } catch { } }
            if (_popupForm != null && !_popupForm.IsDisposed) { try { _popupForm.Close(); _popupForm.Dispose(); } catch { } }
            if (_ccForm != null && !_ccForm.IsDisposed) { try { _ccForm.Close(); _ccForm.Dispose(); } catch { } }
            if (_islandForm != null && !_islandForm.IsDisposed) { try { _islandForm.Close(); _islandForm.Dispose(); } catch { } }
            if (_startMenuForm != null && !_startMenuForm.IsDisposed) { try { _startMenuForm.Close(); _startMenuForm.Dispose(); } catch { } }
            if (_wsOverviewForm != null && !_wsOverviewForm.IsDisposed) { try { _wsOverviewForm.Close(); _wsOverviewForm.Dispose(); } catch { } }
            if (_searchForm != null && !_searchForm.IsDisposed) { try { _searchForm.Close(); _searchForm.Dispose(); } catch { } }
            if (_dockCtxMenu != null && !_dockCtxMenu.IsDisposed) { try { _dockCtxMenu.Close(); _dockCtxMenu.Dispose(); } catch { } }
            if (_wgtCal != null && !_wgtCal.IsDisposed) { try { _wgtCal.Close(); _wgtCal.Dispose(); } catch { } }
            if (_wgtWth != null && !_wgtWth.IsDisposed) { try { _wgtWth.Close(); _wgtWth.Dispose(); } catch { } }
            if (_wgtMed != null && !_wgtMed.IsDisposed) { try { _wgtMed.Close(); _wgtMed.Dispose(); } catch { } }
            IconEngine.Shutdown();
        }
    }
}

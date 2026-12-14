(function () {
  var appState = null;
  var monitors = [];
  var fileSizes = {};
  var previewUrls = {};
  var selectedWpId = null;
  var activeCategory = 'Все';
  var editingSceneId = '';
  var currentAmbientUrl = '';
  var uiHidden = false;
  var toastTimer = null;
  var pendingRemoteUrl = '';
  var bootDismissed = false;
  var ambientAllowed = false;
  var pendingAmbientWp = null;

  var I18N = {
    uk: {
      navTitle: 'НАВІГАЦІЯ', navLibrary: 'Бібліотека', navCatalog: 'Сайти шпалер', navClock: 'Годинник (HUD)',
      navEditor: 'Редактор сцен', navPlaylists: 'Плейлисти', navSettings: 'Налаштування',
      peekBtn: 'Перегляд', importBtn: '+ Імпорт', btnApply: 'Застосувати шпалери',
      btnDelete: 'Видалити з бібліотеки', lblSceneParams: 'ПАРАМЕТРИ СЦЕНИ',
      secPerf: 'Продуктивність та Автоматизація', lblFullscreen: 'При повноекранному додатку / грі',
      optFsPause: 'Ставити на паузу (економія GPU/CPU)', optFsMute: 'Тільки вимикати звук', optFsNone: 'Нічого не робити',
      lblFps: 'Обмеження FPS для шейдерів/сцен', lblPauseMax: 'Також ставити на паузу при розгорнутому вікні',
      lblPauseBattery: 'Автопауза від батареї (та при блокуванні екрана)',
      secAudio: 'Аудіо (WASAPI Loopback) та Монітори', lblAudioEnable: 'Захоплювати системний звук для аудіо-шпалер',
      lblAudioSens: 'Чутливість аудіо', lblSpanMonitors: 'Єдині шпалери (клонувати на всі монітори)',
      secSystem: 'Система та Мова', lblLanguage: 'Мова інтерфейсу / Language',
      lblAutostart: 'Запускати AuraWall автоматично разом із Windows',
      lblMinimized: 'Запускати згорнутим у системний трей', btnSaveSettings: 'Застосувати налаштування',
      secUpdater: 'Оновлення програми', updHint: 'Натисніть «Перевірити оновлення» або оновіться в 1 клік.',
      lblUpdateSource: 'Папка проєкту (для локального оновлення)', lblUpdateUrl: 'URL маніфесту (update.json або GitHub Releases)',
      btnCheckUpd: '🔍 Перевірити оновлення', btnLocalUpd: '⚡ Оновити та перезапустити (1 клік)', btnRemoteUpd: '⬇ Завантажити та встановити',
      catTitle: 'Встановлення шпалер із сайтів в 1 клік', catDesc: 'Відкрийте будь-який сайт у вбудованому браузері AuraWall і натисніть Download — файл автоматично встановиться на робочий стіл.', catOpenBtn: '🌐 Відкрити сайт',
      clkTitle: 'Налаштування годинника поверх будь-яких шпалер', clkEnable: 'Увімкнути годинник поверх активних шпалер (відео, шейдери, фото)',
      plTitle: 'Автоматичне слайд-шоу (Плейлист)', plEnable: 'Увімкнути автозміну шпалер за таймером', plNameLbl: 'Назва плейлиста', plIntervalLbl: 'Інтервал зміни', plShuffleLbl: 'Випадковий порядок', plItemsLbl: 'Шпалери у плейлисті', plSaveBtn: 'Зберегти плейлист',
      searchPh: 'Пошук шпалер, шейдерів, відео...', statusActive: 'Движок активний', statusPaused: 'На паузі', allMonitors: 'Усі монітори',
      lblUiTheme: 'Єдина тема акценту', lblTransition: 'Анімація появи шпалер',
      optTrCin: '✦ Кінематографічна', optTrIris: '◎ Радіальне розкриття', optTrSweep: '➔ Світлова хвиля', optTrFade: '◌ Мʼяке розчинення', optTrNone: '✕ Без анімації',
      lblGlobalHotkeys: 'Глобальні гарячі клавіші: Ctrl+Alt+P пауза · M звук · N далі · R випадкові',
      btnExportBackup: 'Експорт копії', btnImportBackup: 'Відновити', btnImportFolder: 'Імпорт папки',
      btnPruneMissing: 'Прибрати биті', btnClearCache: 'Очистити кеш', btnShortcuts: 'Створити ярлики', btnOpenDataDir: 'Папка даних',
      lblAutoUpdate: 'Автоматично завантажувати та встановлювати оновлення з GitHub при запуску',
      toastTheme: 'Тему оновлено', toastTransition: 'Анімацію переходу оновлено',
      toastSaved: 'Мову та налаштування застосовано', toastApplied: 'Шпалери застосовано'
    },
    ru: {
      navTitle: 'НАВИГАЦИЯ', navLibrary: 'Библиотека', navCatalog: 'Сайты обоев', navClock: 'Часы (HUD)',
      navEditor: 'Редактор сцен', navPlaylists: 'Плейлисты', navSettings: 'Настройки',
      peekBtn: 'Просмотр', importBtn: '+ Импорт', btnApply: 'Применить обои',
      btnDelete: 'Удалить из библиотеки', lblSceneParams: 'ПАРАМЕТРЫ СЦЕНЫ',
      secPerf: 'Производительность и Автоматизация', lblFullscreen: 'При полноэкранном приложении / игре',
      optFsPause: 'Ставить на паузу (экономия GPU/CPU)', optFsMute: 'Только отключать звук', optFsNone: 'Ничего не делать',
      lblFps: 'Ограничение FPS для шейдеров/сцен', lblPauseMax: 'Также ставить на паузу при развёрнутом окне',
      lblPauseBattery: 'Автопауза от батареи (и при блокировке экрана)',
      secAudio: 'Аудио (WASAPI Loopback) и Мониторы', lblAudioEnable: 'Захватывать системный звук для аудио-обоев',
      lblAudioSens: 'Чувствительность аудио', lblSpanMonitors: 'Единые обои (клонировать на все мониторы)',
      secSystem: 'Система и Язык', lblLanguage: 'Язык интерфейса / Language',
      lblAutostart: 'Запускать AuraWall автоматически вместе с Windows',
      lblMinimized: 'Запускать свёрнутым в системный трей', btnSaveSettings: 'Применить настройки',
      secUpdater: 'Обновление приложения', updHint: 'Нажмите «Проверить обновления» или обновите в 1 клик.',
      lblUpdateSource: 'Папка проекта (для локального обновления)', lblUpdateUrl: 'URL манифеста (update.json или GitHub Releases)',
      btnCheckUpd: '🔍 Проверить обновления', btnLocalUpd: '⚡ Обновить и перезапустить (1 клик)', btnRemoteUpd: '⬇ Скачать и установить',
      catTitle: 'Установка обоев с сайтов в 1 клик', catDesc: 'Откройте любой сайт во встроенном браузере AuraWall и нажмите Download — файл автоматически установится на рабочий стол.', catOpenBtn: '🌐 Открыть сайт',
      clkTitle: 'Настройка часов поверх любых обоев', clkEnable: 'Включить часы поверх активных обоев (видео, шейдеры, фото)',
      plTitle: 'Автоматическое слайд-шоу (Плейлист)', plEnable: 'Включить автосмену обоев по таймеру', plNameLbl: 'Название плейлиста', plIntervalLbl: 'Интервал смены', plShuffleLbl: 'Случайный порядок', plItemsLbl: 'Обои в плейлисте', plSaveBtn: 'Сохранить плейлист',
      searchPh: 'Поиск обоев, шейдеров, видео...', statusActive: 'Движок активен', statusPaused: 'На паузе', allMonitors: 'Все мониторы',
      lblUiTheme: 'Единая тема акцента', lblTransition: 'Анимация появления обоев',
      optTrCin: '✦ Кинематографичная', optTrIris: '◎ Радиальное раскрытие', optTrSweep: '➔ Световая волна', optTrFade: '◌ Мягкое растворение', optTrNone: '✕ Без анимации',
      lblGlobalHotkeys: 'Глобальные горячие клавиши: Ctrl+Alt+P пауза · M звук · N далее · R случайные',
      btnExportBackup: 'Экспорт копии', btnImportBackup: 'Восстановить', btnImportFolder: 'Импорт папки',
      btnPruneMissing: 'Убрать битые', btnClearCache: 'Очистить кэш', btnShortcuts: 'Создать ярлыки', btnOpenDataDir: 'Папка данных',
      lblAutoUpdate: 'Автоматически скачивать и устанавливать обновления с GitHub при запуске',
      toastTheme: 'Тема обновлена', toastTransition: 'Анимация перехода обновлена',
      toastSaved: 'Настройки применены', toastApplied: 'Обои применены'
    },
    en: {
      navTitle: 'NAVIGATION', navLibrary: 'Library', navCatalog: 'Wallpaper Sites', navClock: 'Clock (HUD)',
      navEditor: 'Scene Editor', navPlaylists: 'Playlists', navSettings: 'Settings',
      peekBtn: 'Peek', importBtn: '+ Import', btnApply: 'Apply Wallpaper',
      btnDelete: 'Remove from Library', lblSceneParams: 'SCENE PARAMETERS',
      secPerf: 'Performance & Automation', lblFullscreen: 'When fullscreen app / game runs',
      optFsPause: 'Pause wallpaper (save GPU/CPU)', optFsMute: 'Mute audio only', optFsNone: 'Keep running',
      lblFps: 'FPS Limit for shaders/scenes', lblPauseMax: 'Also pause when a window is maximized',
      lblPauseBattery: 'Auto-pause on battery power (and screen lock)',
      secAudio: 'Audio (WASAPI Loopback) & Displays', lblAudioEnable: 'Capture system audio for reactive wallpapers',
      lblAudioSens: 'Audio Sensitivity', lblSpanMonitors: 'Clone same wallpaper to all monitors',
      secSystem: 'System & Language', lblLanguage: 'Interface Language',
      lblAutostart: 'Start AuraWall automatically with Windows',
      lblMinimized: 'Start minimized to system tray', btnSaveSettings: 'Apply Settings',
      secUpdater: 'App Updates', updHint: 'Click Check Updates or rebuild in 1 click.',
      lblUpdateSource: 'Project folder (1-click local update)', lblUpdateUrl: 'Manifest URL (update.json or GitHub Releases)',
      btnCheckUpd: '🔍 Check Updates', btnLocalUpd: '⚡ Update & Restart (1 click)', btnRemoteUpd: '⬇ Download & Install',
      catTitle: 'Install Wallpapers from Websites in 1 Click', catDesc: 'Open any site in AuraWall browser and click Download — the file auto-installs onto your desktop.', catOpenBtn: '🌐 Open Site',
      clkTitle: 'Global Clock Overlay Studio', clkEnable: 'Enable clock overlay on top of any wallpaper',
      plTitle: 'Automatic Slideshow (Playlist)', plEnable: 'Enable timed wallpaper switching', plNameLbl: 'Playlist Name', plIntervalLbl: 'Switch Interval', plShuffleLbl: 'Shuffle order', plItemsLbl: 'Wallpapers in playlist', plSaveBtn: 'Save Playlist',
      searchPh: 'Search wallpapers, shaders, videos...', statusActive: 'Engine Active', statusPaused: 'Paused', allMonitors: 'All Monitors',
      lblUiTheme: 'Accent Theme', lblTransition: 'Wallpaper Entrance Animation',
      optTrCin: '✦ Cinematic (Blur + Beam)', optTrIris: '◎ Radial Iris Pulse', optTrSweep: '➔ Glacial Light Sweep', optTrFade: '◌ Smooth Fade', optTrNone: '✕ None (Instant)',
      lblGlobalHotkeys: 'Global Hotkeys: Ctrl+Alt+P pause · M mute · N next · R random',
      btnExportBackup: 'Export Backup', btnImportBackup: 'Restore', btnImportFolder: 'Import Folder',
      btnPruneMissing: 'Prune Missing', btnClearCache: 'Clear Cache', btnShortcuts: 'Create Shortcuts', btnOpenDataDir: 'Data Folder',
      lblAutoUpdate: 'Automatically download & install GitHub updates on startup',
      toastTheme: 'Theme updated', toastTransition: 'Transition animation updated',
      toastSaved: 'Settings applied', toastApplied: 'Wallpaper applied'
    },
    pl: {
      navTitle: 'NAWIGACJA', navLibrary: 'Biblioteka', navCatalog: 'Strony z tapetami', navClock: 'Zegar (HUD)',
      navEditor: 'Edytor scen', navPlaylists: 'Playlisty', navSettings: 'Ustawienia',
      peekBtn: 'Podgląd', importBtn: '+ Importuj', btnApply: 'Zastosuj tapetę',
      btnDelete: 'Usuń z biblioteki', lblSceneParams: 'PARAMETRY SCENY',
      secPerf: 'Wydajność i Automatyzacja', lblFullscreen: 'Gdy aplikacja / gra na pełnym ekranie',
      optFsPause: 'Wstrzymaj (oszczędność GPU/CPU)', optFsMute: 'Tylko wycisz dźwięk', optFsNone: 'Nic nie rób',
      lblFps: 'Limit FPS dla shaderów/scen', lblPauseMax: 'Wstrzymaj także przy zmaksymalizowanym oknie',
      lblPauseBattery: 'Autopauza na baterii i blokadzie ekranu',
      secAudio: 'Audio (WASAPI) i Monitory', lblAudioEnable: 'Przechwytuj dźwięk systemowy',
      lblAudioSens: 'Czułość audio', lblSpanMonitors: 'Klonuj tapetę na wszystkie monitory',
      secSystem: 'System i Język', lblLanguage: 'Język interfejsu',
      lblAutostart: 'Uruchamiaj AuraWall z Windows', lblMinimized: 'Uruchamiaj w zasobniku', btnSaveSettings: 'Zastosuj ustawienia',
      secUpdater: 'Aktualizacje', updHint: 'Sprawdź aktualizacje lub zaktualizuj 1 kliknięciem.',
      lblUpdateSource: 'Folder projektu', lblUpdateUrl: 'URL manifestu',
      btnCheckUpd: '🔍 Sprawdź aktualizacje', btnLocalUpd: '⚡ Zaktualizuj i uruchom ponownie', btnRemoteUpd: '⬇ Pobierz i zainstaluj',
      catTitle: 'Instalacja tapet ze stron w 1 kliknięciu', catDesc: 'Otwórz dowolną stronę w przeglądarce AuraWall i kliknij Download.', catOpenBtn: '🌐 Otwórz stronę',
      clkTitle: 'Ustawienia zegara na tapecie', clkEnable: 'Włącz zegar na wszystkich tapetach',
      plTitle: 'Automatyczny pokaz slajdów', plEnable: 'Włącz zmianę tapet wg czasu', plNameLbl: 'Nazwa playlisty', plIntervalLbl: 'Interwał', plShuffleLbl: 'Losowo', plItemsLbl: 'Tapety w playliście', plSaveBtn: 'Zapisz playlistę',
      searchPh: 'Szukaj tapet, shaderów, wideo...', statusActive: 'Silnik aktywny', statusPaused: 'Wstrzymano', allMonitors: 'Wszystkie monitory',
      lblUiTheme: 'Motyw akcentu', lblTransition: 'Animacja pojawiania tapety',
      optTrCin: '✦ Kinowa', optTrIris: '◎ Promieniste otwarcie', optTrSweep: '➔ Fala światła', optTrFade: '◌ Płynne zanikanie', optTrNone: '✕ Bez animacji',
      lblGlobalHotkeys: 'Globalne skróty: Ctrl+Alt+P pauza · M dźwięk · N dalej · R losowo',
      btnExportBackup: '💾 Eksport kopii', btnImportBackup: '📥 Przywróć', btnImportFolder: '📂 Importuj folder',
      btnPruneMissing: '✂ Usuń uszkodzone', btnClearCache: '🧹 Wyczyść cache', btnOpenDataDir: '📁 Folder danych',
      toastTheme: 'Motyw zaktualizowany', toastTransition: 'Animacja przejścia zaktualizowana',
      toastSaved: 'Ustawienia zapisane', toastApplied: 'Tapeta zastosowana'
    },
    de: {
      navTitle: 'NAVIGATION', navLibrary: 'Bibliothek', navCatalog: 'Wallpaper-Seiten', navClock: 'Uhr (HUD)',
      navEditor: 'Szenen-Editor', navPlaylists: 'Playlists', navSettings: 'Einstellungen',
      peekBtn: 'Vorschau', importBtn: '+ Import', btnApply: 'Anwenden',
      btnDelete: 'Entfernen', lblSceneParams: 'SZENEN-PARAMETER',
      secPerf: 'Leistung & Automatisierung', lblFullscreen: 'Bei Vollbild-App / Spiel',
      optFsPause: 'Pausieren (GPU/CPU sparen)', optFsMute: 'Nur stummschalten', optFsNone: 'Weiterlaufen',
      lblFps: 'FPS-Limit für Shader/Szenen', lblPauseMax: 'Auch bei maximiertem Fenster pausieren',
      lblPauseBattery: 'Autopause im Akkubetrieb & Sperrbildschirm',
      secAudio: 'Audio (WASAPI) & Monitore', lblAudioEnable: 'System-Audio für reaktive Wallpaper erfassen',
      lblAudioSens: 'Audio-Empfindlichkeit', lblSpanMonitors: 'Wallpaper auf alle Monitore klonen',
      secSystem: 'System & Sprache', lblLanguage: 'Sprache / Language',
      lblAutostart: 'AuraWall mit Windows starten', lblMinimized: 'Minimiert im Tray starten', btnSaveSettings: 'Einstellungen speichern',
      secUpdater: 'App-Updates', updHint: 'Nach Updates suchen oder per 1-Klick aktualisieren.',
      lblUpdateSource: 'Projektordner', lblUpdateUrl: 'Manifest-URL',
      btnCheckUpd: '🔍 Nach Updates suchen', btnLocalUpd: '⚡ Aktualisieren & Neustarten', btnRemoteUpd: '⬇ Herunterladen',
      catTitle: 'Wallpaper direkt von Websites installieren', catDesc: 'Öffne eine Seite im AuraWall-Browser und klicke auf Download.', catOpenBtn: '🌐 Seite öffnen',
      clkTitle: 'Uhr-Overlay Studio', clkEnable: 'Uhr über jedem Wallpaper anzeigen',
      plTitle: 'Automatische Diashow', plEnable: 'Zeitgesteuerten Wechsel aktivieren', plNameLbl: 'Playlist-Name', plIntervalLbl: 'Intervall', plShuffleLbl: 'Zufällig', plItemsLbl: 'Wallpaper', plSaveBtn: 'Playlist speichern',
      searchPh: 'Wallpaper, Shader, Videos suchen...', statusActive: 'Engine aktiv', statusPaused: 'Pausiert', allMonitors: 'Alle Monitore',
      lblUiTheme: 'Akzent-Theme', lblTransition: 'Wallpaper-Übergang',
      optTrCin: '✦ Kinematisch', optTrIris: '◎ Iris-Öffnung', optTrSweep: '➔ Lichtwelle', optTrFade: '◌ Sanftes Einblenden', optTrNone: '✕ Keine Animation',
      lblGlobalHotkeys: 'Globale Hotkeys: Ctrl+Alt+P Pause · M Ton · N Weiter · R Zufall',
      btnExportBackup: '💾 Backup exportieren', btnImportBackup: '📥 Wiederherstellen', btnImportFolder: '📂 Ordner importieren',
      btnPruneMissing: '✂ Defekte entfernen', btnClearCache: '🧹 Cache leeren', btnOpenDataDir: '📁 Datenordner',
      toastTheme: 'Theme aktualisiert', toastTransition: 'Übergangsanimation aktualisiert',
      toastSaved: 'Einstellungen gespeichert', toastApplied: 'Wallpaper angewendet'
    },
    fr: {
      navTitle: 'NAVIGATION', navLibrary: 'Bibliothèque', navCatalog: 'Sites de fonds', navClock: 'Horloge (HUD)',
      navEditor: 'Éditeur', navPlaylists: 'Playlists', navSettings: 'Paramètres',
      peekBtn: 'Aperçu', importBtn: '+ Importer', btnApply: 'Appliquer',
      btnDelete: 'Supprimer', lblSceneParams: 'PARAMÈTRES',
      secPerf: 'Performance & Automatisation', lblFullscreen: 'En plein écran / jeu',
      optFsPause: 'Mettre en pause (GPU/CPU)', optFsMute: 'Couper le son uniquement', optFsNone: 'Ne rien faire',
      lblFps: 'Limite FPS', lblPauseMax: 'Pause si une fenêtre est agrandie',
      lblPauseBattery: 'Pause sur batterie et écran verrouillé',
      secAudio: 'Audio (WASAPI) & Écrans', lblAudioEnable: 'Capturer le son système',
      lblAudioSens: 'Sensibilité audio', lblSpanMonitors: 'Cloner sur tous les écrans',
      secSystem: 'Système & Langue', lblLanguage: 'Langue de l’interface',
      lblAutostart: 'Lancer avec Windows', lblMinimized: 'Démarrer réduit dans la barre', btnSaveSettings: 'Enregistrer',
      secUpdater: 'Mises à jour', updHint: 'Vérifiez les mises à jour ou mettez à jour en 1 clic.',
      lblUpdateSource: 'Dossier projet', lblUpdateUrl: 'URL du manifeste',
      btnCheckUpd: '🔍 Vérifier', btnLocalUpd: '⚡ Mettre à jour & Redémarrer', btnRemoteUpd: '⬇ Télécharger',
      catTitle: 'Installer des fonds depuis le web', catDesc: 'Ouvrez un site dans AuraWall et cliquez sur Download.', catOpenBtn: '🌐 Ouvrir',
      clkTitle: 'Studio Horloge', clkEnable: 'Afficher l’horloge sur tous les fonds',
      plTitle: 'Diaporama automatique', plEnable: 'Activer le changement automatique', plNameLbl: 'Nom', plIntervalLbl: 'Intervalle', plShuffleLbl: 'Aléatoire', plItemsLbl: 'Fonds inclus', plSaveBtn: 'Enregistrer',
      searchPh: 'Rechercher...', statusActive: 'Moteur actif', statusPaused: 'En pause', allMonitors: 'Tous les écrans',
      lblUiTheme: 'Thème d’accent', lblTransition: 'Animation d’apparition',
      optTrCin: '✦ Cinématique', optTrIris: '◎ Ouverture radiale', optTrSweep: '➔ Onde lumineuse', optTrFade: '◌ Fondu doux', optTrNone: '✕ Sans animation',
      lblGlobalHotkeys: 'Raccourcis globaux : Ctrl+Alt+P pause · M son · N suivant · R aléatoire',
      btnExportBackup: '💾 Exporter', btnImportBackup: '📥 Restaurer', btnImportFolder: '📂 Importer dossier',
      btnPruneMissing: '✂ Nettoyer', btnClearCache: '🧹 Vider le cache', btnOpenDataDir: '📁 Dossier données',
      toastTheme: 'Thème mis à jour', toastTransition: 'Animation mise à jour',
      toastSaved: 'Paramètres enregistrés', toastApplied: 'Fond appliqué'
    },
    es: {
      navTitle: 'NAVEGACIÓN', navLibrary: 'Biblioteca', navCatalog: 'Sitios web', navClock: 'Reloj (HUD)',
      navEditor: 'Editor', navPlaylists: 'Listas', navSettings: 'Ajustes',
      peekBtn: 'Vista previa', importBtn: '+ Importar', btnApply: 'Aplicar fondo',
      btnDelete: 'Eliminar', lblSceneParams: 'PARÁMETROS',
      secPerf: 'Rendimiento y Automatización', lblFullscreen: 'En pantalla completa / juego',
      optFsPause: 'Pausar (ahorrar GPU/CPU)', optFsMute: 'Solo silenciar', optFsNone: 'No hacer nada',
      lblFps: 'Límite de FPS', lblPauseMax: 'Pausar con ventana maximizada',
      lblPauseBattery: 'Autopausa con batería y bloqueo',
      secAudio: 'Audio (WASAPI) y Monitores', lblAudioEnable: 'Capturar audio del sistema',
      lblAudioSens: 'Sensibilidad de audio', lblSpanMonitors: 'Clonar en todos los monitores',
      secSystem: 'Sistema e Idioma', lblLanguage: 'Idioma de la interfaz',
      lblAutostart: 'Iniciar con Windows', lblMinimized: 'Iniciar minimizado', btnSaveSettings: 'Guardar ajustes',
      secUpdater: 'Actualizaciones', updHint: 'Comprueba o actualiza en 1 clic.',
      lblUpdateSource: 'Carpeta del proyecto', lblUpdateUrl: 'URL de manifiesto',
      btnCheckUpd: '🔍 Buscar actualizaciones', btnLocalUpd: '⚡ Actualizar y reiniciar', btnRemoteUpd: '⬇ Descargar',
      catTitle: 'Instalar fondos desde sitios web', catDesc: 'Abre cualquier sitio en AuraWall y pulsa Download.', catOpenBtn: '🌐 Abrir sitio',
      clkTitle: 'Estudio de Reloj', clkEnable: 'Activar reloj sobre cualquier fondo',
      plTitle: 'Presentación automática', plEnable: 'Activar cambio por temporizador', plNameLbl: 'Nombre', plIntervalLbl: 'Intervalo', plShuffleLbl: 'Aleatorio', plItemsLbl: 'Fondos', plSaveBtn: 'Guardar lista',
      searchPh: 'Buscar fondos, shaders, videos...', statusActive: 'Motor activo', statusPaused: 'En pausa', allMonitors: 'Todos los monitores',
      lblUiTheme: 'Tema de acento', lblTransition: 'Animación de aparición',
      optTrCin: '✦ Cinematográfica', optTrIris: '◎ Apertura radial', optTrSweep: '➔ Onda de luz', optTrFade: '◌ Fundido suave', optTrNone: '✕ Sin animación',
      lblGlobalHotkeys: 'Atajos globales: Ctrl+Alt+P pausa · M sonido · N siguiente · R aleatorio',
      btnExportBackup: '💾 Exportar copia', btnImportBackup: '📥 Restaurar', btnImportFolder: '📂 Importar carpeta',
      btnPruneMissing: '✂ Quitar rotos', btnClearCache: '🧹 Limpiar caché', btnOpenDataDir: '📁 Carpeta datos',
      toastTheme: 'Tema actualizado', toastTransition: 'Animación actualizada',
      toastSaved: 'Ajustes guardados', toastApplied: 'Fondo aplicado'
    },
    it: {
      navTitle: 'NAVIGAZIONE', navLibrary: 'Libreria', navCatalog: 'Siti sfondi', navClock: 'Orologio (HUD)',
      navEditor: 'Editor', navPlaylists: 'Playlist', navSettings: 'Impostazioni',
      peekBtn: 'Anteprima', importBtn: '+ Importa', btnApply: 'Applica sfondo',
      btnDelete: 'Elimina', lblSceneParams: 'PARAMETRI SCENA',
      secPerf: 'Prestazioni e Automazione', lblFullscreen: 'Con app/gioco a schermo intero',
      optFsPause: 'Metti in pausa (GPU/CPU)', optFsMute: 'Solo muto', optFsNone: 'Nessuna azione',
      lblFps: 'Limite FPS', lblPauseMax: 'Pausa con finestra ingrandita',
      lblPauseBattery: 'Pausa a batteria e blocco schermo',
      secAudio: 'Audio (WASAPI) e Monitor', lblAudioEnable: 'Cattura audio di sistema',
      lblAudioSens: 'Sensibilità audio', lblSpanMonitors: 'Clona su tutti i monitor',
      secSystem: 'Sistema e Lingua', lblLanguage: 'Lingua interfaccia',
      lblAutostart: 'Avvia con Windows', lblMinimized: 'Avvia nella tray', btnSaveSettings: 'Salva impostazioni',
      secUpdater: 'Aggiornamenti', updHint: 'Controlla o aggiorna in 1 clic.',
      lblUpdateSource: 'Cartella progetto', lblUpdateUrl: 'URL manifest',
      btnCheckUpd: '🔍 Controlla aggiornamenti', btnLocalUpd: '⚡ Aggiorna e riavvia', btnRemoteUpd: '⬇ Scarica',
      catTitle: 'Installa sfondi da siti web', catDesc: 'Apri qualsiasi sito nel browser AuraWall e clicca Download.', catOpenBtn: '🌐 Apri sito',
      clkTitle: 'Studio Orologio', clkEnable: 'Mostra orologio su qualsiasi sfondo',
      plTitle: 'Slideshow automatico', plEnable: 'Attiva cambio a timer', plNameLbl: 'Nome', plIntervalLbl: 'Intervallo', plShuffleLbl: 'Casuale', plItemsLbl: 'Sfondi', plSaveBtn: 'Salva playlist',
      searchPh: 'Cerca sfondi, shader, video...', statusActive: 'Motore attivo', statusPaused: 'In pausa', allMonitors: 'Tutti i monitor',
      lblUiTheme: 'Tema accento', lblTransition: 'Animazione comparsa sfondo',
      optTrCin: '✦ Cinematografica', optTrIris: '◎ Apertura radiale', optTrSweep: '➔ Onda luminosa', optTrFade: '◌ Dissolvenza', optTrNone: '✕ Nessuna animazione',
      lblGlobalHotkeys: 'Scorciatoie globali: Ctrl+Alt+P pausa · M audio · N avanti · R casuale',
      btnExportBackup: '💾 Esporta backup', btnImportBackup: '📥 Ripristina', btnImportFolder: '📂 Importa cartella',
      btnPruneMissing: '✂ Rimuovi mancanti', btnClearCache: '🧹 Svuota cache', btnOpenDataDir: '📁 Cartella dati',
      toastTheme: 'Tema aggiornato', toastTransition: 'Animazione aggiornata',
      toastSaved: 'Impostazioni salvate', toastApplied: 'Sfondo applicato'
    },
    ja: {
      navTitle: 'ナビゲーション', navLibrary: 'ライブラリ', navCatalog: '壁紙サイト', navClock: '時計 (HUD)',
      navEditor: 'シーン編集', navPlaylists: 'プレイリスト', navSettings: '設定',
      peekBtn: 'プレビュー', importBtn: '+ 追加', btnApply: '壁紙を適用',
      btnDelete: '削除', lblSceneParams: 'シーン設定',
      secPerf: 'パフォーマンスと自動化', lblFullscreen: 'フルスクリーンアプリ実行時',
      optFsPause: '一時停止 (GPU/CPU節約)', optFsMute: 'ミュートのみ', optFsNone: '何もしない',
      lblFps: 'FPS上限', lblPauseMax: '最大化ウィンドウでも一時停止',
      lblPauseBattery: 'バッテリー駆動時とロック時に一時停止',
      secAudio: 'オーディオ (WASAPI) とモニター', lblAudioEnable: 'システム音声をキャプチャ',
      lblAudioSens: 'オーディオ感度', lblSpanMonitors: '全モニターに複製',
      secSystem: 'システムと言語', lblLanguage: '表示言語 / Language',
      lblAutostart: 'Windows起動時に自動起動', lblMinimized: 'トレイに最小化して起動', btnSaveSettings: '設定を保存',
      secUpdater: 'アップデート', updHint: '更新を確認するか1クリックで更新。',
      lblUpdateSource: 'プロジェクトフォルダ', lblUpdateUrl: 'マニフェストURL',
      btnCheckUpd: '🔍 更新を確認', btnLocalUpd: '⚡ 1クリック更新＆再起動', btnRemoteUpd: '⬇ ダウンロード',
      catTitle: 'Webサイトから壁紙を1クリック導入', catDesc: '内蔵ブラウザでDownloadを押すだけで自動適用されます。', catOpenBtn: '🌐 サイトを開く',
      clkTitle: '時計オーバーレイ設定', clkEnable: 'すべての壁紙の上に時計を表示',
      plTitle: '自動スライドショー', plEnable: 'タイマー切替を有効化', plNameLbl: '名前', plIntervalLbl: '間隔', plShuffleLbl: 'シャッフル', plItemsLbl: '壁紙一覧', plSaveBtn: '保存',
      searchPh: '壁紙・シェーダーを検索...', statusActive: 'エンジン稼働中', statusPaused: '一時停止', allMonitors: 'すべてのモニター',
      lblUiTheme: 'アクセントテーマ', lblTransition: '壁紙の切り替えアニメーション',
      optTrCin: '✦ シネマティック', optTrIris: '◎ アイリス展開', optTrSweep: '➔ ライトスウィープ', optTrFade: '◌ スムーズフェード', optTrNone: '✕ アニメーションなし',
      lblGlobalHotkeys: 'ホットキー: Ctrl+Alt+P 一時停止 · M 消音 · N 次へ · R ランダム',
      btnExportBackup: '💾 バックアップ', btnImportBackup: '📥 復元', btnImportFolder: '📂 フォルダ追加',
      btnPruneMissing: '✂ 欠損削除', btnClearCache: '🧹 キャッシュ削除', btnOpenDataDir: '📁 データフォルダ',
      toastTheme: 'テーマを更新しました', toastTransition: 'アニメーションを更新しました',
      toastSaved: '設定を保存しました', toastApplied: '壁紙を適用しました'
    },
    ko: {
      navTitle: '탐색', navLibrary: '라이브러리', navCatalog: '배경 사이트', navClock: '시계 (HUD)',
      navEditor: '씬 에디터', navPlaylists: '재생목록', navSettings: '설정',
      peekBtn: '미리보기', importBtn: '+ 가져오기', btnApply: '배경화면 적용',
      btnDelete: '삭제', lblSceneParams: '씬 파라미터',
      secPerf: '성능 및 자동화', lblFullscreen: '전체 화면 앱/게임 실행 시',
      optFsPause: '일시 중지 (GPU/CPU 절약)', optFsMute: '음소거만', optFsNone: '유지',
      lblFps: 'FPS 제한', lblPauseMax: '최대화 창에서도 일시 중지',
      lblPauseBattery: '배터리 사용 및 화면 잠금 시 일시 중지',
      secAudio: '오디오 (WASAPI) 및 모니터', lblAudioEnable: '시스템 오디오 캡처',
      lblAudioSens: '오디오 감도', lblSpanMonitors: '모든 모니터에 복제',
      secSystem: '시스템 및 언어', lblLanguage: '인터페이스 언어',
      lblAutostart: 'Windows 시작 시 자동 실행', lblMinimized: '트레이로 최소화 시작', btnSaveSettings: '설정 저장',
      secUpdater: '앱 업데이트', updHint: '업데이트를 확인하거나 원클릭으로 업데이트하세요.',
      lblUpdateSource: '프로젝트 폴더', lblUpdateUrl: '매니페스트 URL',
      btnCheckUpd: '🔍 업데이트 확인', btnLocalUpd: '⚡ 원클릭 업데이트 및 재시작', btnRemoteUpd: '⬇ 다운로드',
      catTitle: '웹사이트에서 배경화면 원클릭 설치', catDesc: '내장 브라우저에서 Download를 클릭하면 자동 적용됩니다.', catOpenBtn: '🌐 사이트 열기',
      clkTitle: '시계 오버레이 스튜디오', clkEnable: '모든 배경화면 위에 시계 표시',
      plTitle: '자동 슬라이드쇼', plEnable: '타이머 변경 활성화', plNameLbl: '이름', plIntervalLbl: '간격', plShuffleLbl: '셔플', plItemsLbl: '배경화면', plSaveBtn: '저장',
      searchPh: '배경화면, 셰이더 검색...', statusActive: '엔진 실행 중', statusPaused: '일시 중지됨', allMonitors: '모든 모니터',
      lblUiTheme: '강조 테마', lblTransition: '배경화면 전환 애니메이션',
      optTrCin: '✦ 시네마틱', optTrIris: '◎ 원형 확장', optTrSweep: '➔ 라이트 스윕', optTrFade: '◌ 부드러운 페이드', optTrNone: '✕ 애니메이션 없음',
      lblGlobalHotkeys: '전역 단축키: Ctrl+Alt+P 일시정지 · M 음소거 · N 다음 · R 랜덤',
      btnExportBackup: '💾 백업 내보내기', btnImportBackup: '📥 복원', btnImportFolder: '📂 폴더 가져오기',
      btnPruneMissing: '✂ 깨진 항목 제거', btnClearCache: '🧹 캐시 비우기', btnOpenDataDir: '📁 데이터 폴더',
      toastTheme: '테마가 업데이트되었습니다', toastTransition: '전환 애니메이션이 업데이트되었습니다',
      toastSaved: '설정이 저장되었습니다', toastApplied: '배경화면이 적용되었습니다'
    }
  };

  function getLangDict() {
    var code = (appState && appState.Settings && appState.Settings.Language) || 'ru';
    return I18N[code] || I18N.ru;
  }

  var UI_THEMES = {
    ice:     { c1: '#38bdf8', c2: '#e0f2fe', soft: 'rgba(56,189,248,0.2)',  soft2: 'rgba(56,189,248,0.06)' },
    silver:  { c1: '#e2e8f0', c2: '#ffffff', soft: 'rgba(226,232,240,0.2)', soft2: 'rgba(226,232,240,0.06)' },
    emerald: { c1: '#34d399', c2: '#d1fae5', soft: 'rgba(52,211,153,0.2)',  soft2: 'rgba(52,211,153,0.06)' },
    amber:   { c1: '#fbbf24', c2: '#fef3c7', soft: 'rgba(251,191,36,0.2)',  soft2: 'rgba(251,191,36,0.06)' },
    crimson: { c1: '#fb7185', c2: '#ffe4e6', soft: 'rgba(251,113,133,0.2)', soft2: 'rgba(251,113,133,0.06)' }
  };

  function hexToRgba(hex, alpha) {
    hex = (hex || '#38bdf8').replace('#', '');
    if (hex.length !== 6) return 'rgba(56,189,248,' + alpha + ')';
    var n = parseInt(hex, 16);
    return 'rgba(' + ((n >> 16) & 255) + ',' + ((n >> 8) & 255) + ',' + (n & 255) + ',' + alpha + ')';
  }

  function applyUiTheme(key) {
    var t = UI_THEMES[key] || UI_THEMES.ice;
    if (key === 'dynamic' && appState && appState.Library) {
      var activeId = (appState.Settings && appState.Settings.MonitorWallpapers && appState.Settings.MonitorWallpapers['0']) || selectedWpId;
      var activeWp = appState.Library.find(function (x) { return x.Id === activeId; });
      var c1 = (activeWp && activeWp.AccentColor) || '#38bdf8';
      t = { c1: c1, c2: '#f1f5f9', soft: hexToRgba(c1, 0.22), soft2: hexToRgba(c1, 0.06) };
    }
    var root = document.documentElement.style;
    root.setProperty('--neon-cyan', t.c1);
    root.setProperty('--neon-blue', t.c1);
    root.setProperty('--neon-violet', t.c2);
    root.setProperty('--neon-rose', t.c2);
    root.setProperty('--status-ok', t.c1);
    root.setProperty('--grad-prism', 'linear-gradient(135deg, ' + t.c2 + ' 0%, ' + t.c1 + ' 100%)');
    root.setProperty('--grad-prism-soft', 'linear-gradient(135deg, ' + t.soft + ', ' + t.soft2 + ')');
  }

  function applyLanguage(code) {
    var dict = I18N[code] || I18N.ru;
    document.querySelectorAll('[data-i18n]').forEach(function (el) {
      var k = el.getAttribute('data-i18n');
      if (dict[k]) el.textContent = dict[k];
    });
    var searchEl = document.getElementById('searchInput');
    if (searchEl && dict.searchPh) searchEl.placeholder = dict.searchPh;
    if (appState && appState.Settings) {
      document.getElementById('statusText').textContent = appState.Settings.GlobalPause ? dict.statusPaused : dict.statusActive;
    }
  }

  // === 3-PHASE GPU LAUNCH CHOREOGRAPHY ===
  var bootStartTime = (window.performance && performance.now) ? performance.now() : Date.now();
  var bootWaitingTimer = null;
  var bootSafetyTimer = null;

  function setBootProgress(ratio, statusText) {
    var fill = document.getElementById('bootBarFill');
    var log = document.getElementById('bootLog');
    if (fill) fill.style.transform = 'scaleX(' + Math.max(0.05, Math.min(1, ratio)) + ')';
    if (log && statusText) log.textContent = statusText;
  }

  // Phase 1 -> Phase 2 initial GPU sweep
  requestAnimationFrame(function () {
    setBootProgress(0.32, 'ЗАГРУЗКА БИБЛИОТЕКИ И ШЕЙДЕРОВ...');
    setTimeout(function () {
      if (!bootDismissed) setBootProgress(0.72, 'СИНХРОНИЗАЦИЯ WASAPI И МОНТАЖ СЦЕН...');
    }, 340);
  });

  // Fallback (>1.5s): switch to gentle cyclic ambient pulse until data arrives
  bootWaitingTimer = setTimeout(function () {
    if (bootDismissed) return;
    var splash = document.getElementById('bootSplash');
    if (splash) splash.classList.add('waiting');
    setBootProgress(0.84, 'ПОДГОТОВКА ЖИВЫХ ОБОЕВ...');
  }, 1500);

  function dismissBootSplash() {
    if (bootDismissed) return;
    bootDismissed = true;
    if (bootWaitingTimer) { clearTimeout(bootWaitingTimer); bootWaitingTimer = null; }
    if (bootSafetyTimer) { clearTimeout(bootSafetyTimer); bootSafetyTimer = null; }

    var now = (window.performance && performance.now) ? performance.now() : Date.now();
    var elapsed = now - bootStartTime;
    // Keep total Phase 1+2+3 choreography ~1.25–1.45s so reveal feels intentional and smooth
    var remainingPhase2 = Math.max(120, 880 - elapsed);

    setBootProgress(1.0, 'ENGINE ONLINE · 60 FPS · READY');

    setTimeout(function () {
      var splash = document.getElementById('bootSplash');
      var shell = document.getElementById('appShell');
      if (splash) {
        splash.classList.remove('waiting');
        splash.classList.add('done');
      }
      if (shell) shell.classList.remove('launching');

      // Remove splash completely from DOM after Phase 3 completes so it uses 0 memory
      setTimeout(function () {
        if (splash && splash.parentNode) splash.parentNode.removeChild(splash);
        if (shell) shell.classList.add('boot-complete');
        // Load heavy WebGL ambient backdrop ONLY AFTER reveal completes -> locked 60 FPS startup!
        ambientAllowed = true;
        if (pendingAmbientWp) updateAmbientBackdrop(pendingAmbientWp);
      }, 640);
    }, remainingPhase2);
  }
  // Safety net only if host bridge never answers (8s)
  bootSafetyTimer = setTimeout(dismissBootSplash, 8000);

  var starterSceneTemplate = `<!DOCTYPE html>
<html>
<head>
<meta charset="utf-8">
<style>
  html, body, canvas { margin:0; padding:0; width:100%; height:100%; overflow:hidden; background:#050811; display:block; }
</style>
<script>
  window.__aura = { audio:{bands:[],bass:0}, mouse:{x:0.5,y:0.5}, paused:false };
  window.__auraAudioData = function(a){ window.__aura.audio = a; };
  window.__auraMouse = function(mX,mY){ window.__aura.mouse = {x:mX,y:mY}; };
  window.__auraState = function(s){ if(s) window.__aura.paused = !!s.paused; };
</script>
</head>
<body>
<canvas id="c"></canvas>
<script>
  var c = document.getElementById('c'), ctx = c.getContext('2d');
  function resize(){ c.width = innerWidth; c.height = innerHeight; }
  addEventListener('resize', resize); resize();

  var t = 0;
  function draw() {
    requestAnimationFrame(draw);
    if (window.__aura.paused || document.hidden) return;
    t += 0.02;
    var bass = (window.__aura.audio && window.__aura.audio.bass) || 0;
    ctx.fillStyle = 'rgba(5, 8, 17, 0.22)';
    ctx.fillRect(0, 0, c.width, c.height);

    var cx = window.__aura.mouse.x * c.width;
    var cy = window.__aura.mouse.y * c.height;
    var r = 64 + Math.sin(t) * 20 + bass * 140;

    var g = ctx.createRadialGradient(cx, cy, 4, cx, cy, r);
    g.addColorStop(0, '#00f0ff');
    g.addColorStop(0.5, '#8b5cf688');
    g.addColorStop(1, 'transparent');
    ctx.fillStyle = g;
    ctx.beginPath();
    ctx.arc(cx, cy, r, 0, Math.PI * 2);
    ctx.fill();
  }
  draw();
</script>
</body>
</html>`;

  function send(action, payload) {
    if (window.chrome && window.chrome.webview) {
      window.chrome.webview.postMessage(JSON.stringify(Object.assign({ action: action }, payload || {})));
    }
  }

  function showToast(msg) {
    var el = document.getElementById('toast');
    el.textContent = msg;
    el.classList.add('show');
    if (toastTimer) clearTimeout(toastTimer);
    toastTimer = setTimeout(function () { el.classList.remove('show'); }, 2200);
  }

  // === HOLD-TO-PEEK (UI FADE-OUT) ===
  function setPeeking(active) {
    document.body.classList.toggle('peeking', !!active);
    syncAmbientState(60);
  }

  var btnPeek = document.getElementById('btnPeek');
  var peekByMouse = false;
  btnPeek.addEventListener('mousedown', function (e) {
    if (e.button !== 0) return;
    peekByMouse = true;
    setPeeking(true);
  });
  window.addEventListener('mouseup', function () {
    if (peekByMouse) {
      peekByMouse = false;
      setPeeking(false);
    }
  });
  window.addEventListener('blur', function () { peekByMouse = false; setPeeking(false); });

  window.addEventListener('keydown', function (e) {
    var tag = (document.activeElement && document.activeElement.tagName || '').toLowerCase();
    var inInput = (tag === 'input' || tag === 'textarea' || tag === 'select');

    if (e.ctrlKey && e.key.toLowerCase() === 'k') {
      e.preventDefault();
      openCommandPalette();
      return;
    }
    if (e.ctrlKey && e.key >= '1' && e.key <= '6') {
      e.preventDefault();
      var tabIdx = parseInt(e.key, 10) - 1;
      if (navButtons[tabIdx]) navButtons[tabIdx].click();
      return;
    }
    if (e.ctrlKey && e.key.toLowerCase() === 'f') {
      e.preventDefault();
      var s = document.getElementById('searchInput');
      if (s) { s.focus(); s.select(); }
      return;
    }
    if (e.ctrlKey && e.key.toLowerCase() === 'i') {
      e.preventDefault();
      send('importFiles');
      return;
    }
    if (inInput) return;

    if (e.code === 'Space' && !e.repeat) {
      e.preventDefault();
      setPeeking(true);
    } else if (e.key === 'Enter' && selectedWpId) {
      var monIdx = parseInt(document.getElementById('monitorSelect').value, 10);
      send('applyWallpaper', { wallpaperId: selectedWpId, monitorIndex: isNaN(monIdx) ? -1 : monIdx });
      showToast(getLangDict().toastApplied);
    } else if ((e.key === 'ArrowRight' || e.key === 'ArrowLeft') && appState && appState.Library && appState.Library.length > 0) {
      var idx = appState.Library.findIndex(function (x) { return x.Id === selectedWpId; });
      if (idx === -1) idx = 0;
      else idx = (idx + (e.key === 'ArrowRight' ? 1 : -1) + appState.Library.length) % appState.Library.length;
      selectedWpId = appState.Library[idx].Id;
      renderGrid();
      renderInspector();
    }
  });
  window.addEventListener('keyup', function (e) {
    if (e.code === 'Space') setPeeking(false);
  });

  function syncAmbientState(targetFps) {
    var frame = document.getElementById('ambientPreview');
    try {
      if (frame && frame.contentWindow && frame.contentWindow.__auraState) {
        frame.contentWindow.__auraState({
          paused: uiHidden || (appState && appState.Settings && appState.Settings.GlobalPause),
          muted: true,
          fpsLimit: targetFps || 30
        });
      }
    } catch (e) {}
  }

  function updateAmbientBackdrop(wp) {
    if (!wp) return;
    if (!ambientAllowed) {
      pendingAmbientWp = wp;
      return;
    }
    var frame = document.getElementById('ambientPreview');
    var vid = document.getElementById('ambientVideo');
    var img = document.getElementById('ambientImg');
    var url = previewUrls[wp.Id] || '';
    if (!url || url === currentAmbientUrl) return;
    currentAmbientUrl = url;

    // Reset all ambient layers cleanly
    try {
      if (frame && frame.contentWindow && frame.contentWindow.__auraDispose) frame.contentWindow.__auraDispose();
    } catch (e) {}
    if (vid) { vid.pause(); vid.removeAttribute('src'); vid.load(); vid.style.display = 'none'; }
    if (img) { img.removeAttribute('src'); img.style.display = 'none'; }
    if (frame) { frame.style.display = 'none'; }

    if (wp.Type === 'video' && vid) {
      vid.src = url;
      vid.style.display = 'block';
      vid.play().catch(function () {});
      if (frame && frame.src !== 'about:blank') frame.src = 'about:blank';
    } else if (wp.Type === 'image' && img) {
      img.src = url;
      img.style.display = 'block';
      if (frame && frame.src !== 'about:blank') frame.src = 'about:blank';
    } else if (frame) {
      frame.style.display = 'block';
      frame.src = url;
      frame.onload = function () {
        try {
          if (frame.contentWindow && frame.contentWindow.__auraUpdateParams && wp.Params) {
            frame.contentWindow.__auraUpdateParams(wp.Params);
          }
          syncAmbientState(60);
        } catch (e) {}
      };
    }
  }

  // Drag & Drop visual overlay
  var dragDepth = 0;
  window.addEventListener('dragenter', function (e) { e.preventDefault(); dragDepth++; document.getElementById('dropOverlay').classList.add('visible'); });
  window.addEventListener('dragleave', function (e) { e.preventDefault(); dragDepth--; if (dragDepth <= 0) { dragDepth = 0; document.getElementById('dropOverlay').classList.remove('visible'); } });
  window.addEventListener('dragover', function (e) { e.preventDefault(); });
  window.addEventListener('drop', function (e) { e.preventDefault(); dragDepth = 0; document.getElementById('dropOverlay').classList.remove('visible'); });

  // Quick Performance Mode switcher (Eco 15 -> Balanced 30 -> Ultra 60)
  document.getElementById('btnFpsCycle').addEventListener('click', function () {
    if (!appState) return;
    var cur = appState.Settings.FpsLimit;
    var next = cur === 60 ? 30 : (cur === 30 ? 15 : 60);
    var label = next === 60 ? 'ULTRA (60 FPS)' : (next === 30 ? 'BALANCED (30 FPS)' : 'ECO (15 FPS)');
    send('setFpsQuick', { fps: next });
    showToast('Режим производительности: ' + label);
  });

  // Web Catalog site cards & custom URL
  document.querySelectorAll('.site-card').forEach(function (card) {
    card.addEventListener('click', function () {
      var url = card.getAttribute('data-url');
      send('openCatalog', { url: url });
    });
  });
  document.getElementById('btnOpenCustomCatalog').addEventListener('click', function () {
    var url = document.getElementById('catalogCustomUrl').value.trim() || 'https://moewalls.com/';
    send('openCatalog', { url: url });
  });

  // Clock Studio real-time sync
  function readClockForm() {
    return {
      Enabled: document.getElementById('clkEnabled').checked,
      Style: document.getElementById('clkStyle').value,
      Font: document.getElementById('clkFont').value,
      FontSize: parseInt(document.getElementById('clkSize').value, 10) || 84,
      Position: document.getElementById('clkPosition').value,
      TextColor: document.getElementById('clkTextColor').value,
      GlowColor: document.getElementById('clkGlowColor').value,
      GlowStrength: parseInt(document.getElementById('clkGlow').value, 10) || 0,
      Opacity: parseInt(document.getElementById('clkOpacity').value, 10) || 95,
      Use24h: document.getElementById('clkUse24h').checked,
      ShowSeconds: document.getElementById('clkShowSeconds').checked,
      ShowDate: document.getElementById('clkShowDate').checked,
      GlassBackdrop: document.getElementById('clkGlassBg').checked,
      VisualizerEnabled: !!(document.getElementById('visEnabled') && document.getElementById('visEnabled').checked),
      VisualizerStyle: (document.getElementById('visStyle') && document.getElementById('visStyle').value) || 'bars',
      VisualizerColor: (document.getElementById('visColor') && document.getElementById('visColor').value) || '#38bdf8',
      VisualizerHeight: parseInt((document.getElementById('visHeight') && document.getElementById('visHeight').value) || '110', 10) || 110,
      VisualizerOpacity: parseInt((document.getElementById('visOpacity') && document.getElementById('visOpacity').value) || '80', 10) || 80,
      CursorEffect: (document.getElementById('curEffect') && document.getElementById('curEffect').value) || 'none',
      CursorColor: (document.getElementById('curColor') && document.getElementById('curColor').value) || '#38bdf8',
      SystemHudEnabled: !!(document.getElementById('sysHudEnabled') && document.getElementById('sysHudEnabled').checked),
      SystemHudPosition: (document.getElementById('sysHudPos') && document.getElementById('sysHudPos').value) || 'top-right',
      DimmerStrength: parseInt((document.getElementById('dimStrength') && document.getElementById('dimStrength').value) || '0', 10) || 0,
      AutoNightDimmer: !!(document.getElementById('dimAutoNight') && document.getElementById('dimAutoNight').checked),
      WarmNightFilter: !!(document.getElementById('dimWarmFilter') && document.getElementById('dimWarmFilter').checked),
      ShowGreeting: !!(document.getElementById('clkShowGreeting') && document.getElementById('clkShowGreeting').checked),
      CustomGreeting: (document.getElementById('clkCustomGreeting') && document.getElementById('clkCustomGreeting').value) || '',
      NowPlayingEnabled: !!(document.getElementById('npEnabled') && document.getElementById('npEnabled').checked),
      NowPlayingPosition: (document.getElementById('npPosition') && document.getElementById('npPosition').value) || 'bottom-left',
      NowPlayingStyle: (document.getElementById('npStyle') && document.getElementById('npStyle').value) || 'glass',
      NowPlayingScale: parseInt((document.getElementById('npScale') && document.getElementById('npScale').value) || '100', 10) || 100,
      NowPlayingOpacity: parseInt((document.getElementById('npOpacity') && document.getElementById('npOpacity').value) || '92', 10) || 92,
      NowPlayingShowEq: !(document.getElementById('npShowEq') && !document.getElementById('npShowEq').checked),
      NowPlayingShowSource: !(document.getElementById('npShowSource') && !document.getElementById('npShowSource').checked),
      NowPlayingTextColor: (document.getElementById('npTextColor') && document.getElementById('npTextColor').value) || '#f1f5f9',
      NowPlayingAccentColor: (document.getElementById('npAccentColor') && document.getElementById('npAccentColor').value) || '#38bdf8',
      NowPlayingX: parseFloat((document.getElementById('npX') && document.getElementById('npX').value) || '-1'),
      NowPlayingY: parseFloat((document.getElementById('npY') && document.getElementById('npY').value) || '-1'),
      WeatherEnabled: !!(document.getElementById('wthEnabled') && document.getElementById('wthEnabled').checked),
      WeatherCity: (document.getElementById('wthCity') && document.getElementById('wthCity').value) || '',
      WeatherPosition: (document.getElementById('wthPosition') && document.getElementById('wthPosition').value) || 'top-left',
      WeatherStyle: (document.getElementById('wthStyle') && document.getElementById('wthStyle').value) || 'pill',
      WeatherUnit: (document.getElementById('wthUnit') && document.getElementById('wthUnit').value) || 'C',
      WeatherScale: parseInt((document.getElementById('wthScale') && document.getElementById('wthScale').value) || '100', 10) || 100,
      WeatherOpacity: parseInt((document.getElementById('wthOpacity') && document.getElementById('wthOpacity').value) || '92', 10) || 92,
      WeatherShowDetails: !(document.getElementById('wthShowDetails') && !document.getElementById('wthShowDetails').checked),
      WeatherTextColor: (document.getElementById('wthTextColor') && document.getElementById('wthTextColor').value) || '#e0f2fe',
      WeatherAccentColor: (document.getElementById('wthAccentColor') && document.getElementById('wthAccentColor').value) || '#38bdf8',
      WeatherX: parseFloat((document.getElementById('wthX') && document.getElementById('wthX').value) || '-1'),
      WeatherY: parseFloat((document.getElementById('wthY') && document.getElementById('wthY').value) || '-1')
    };
  }

  function updateClockPreviewDom(c) {
    document.getElementById('clkSizeVal').textContent = c.FontSize + 'px';
    document.getElementById('clkGlowVal').textContent = c.GlowStrength + 'px';
    document.getElementById('clkOpacityVal').textContent = c.Opacity + '%';
    var vh = document.getElementById('visHeightVal'); if (vh) vh.textContent = (c.VisualizerHeight || 110) + 'px';
    var vo = document.getElementById('visOpacityVal'); if (vo) vo.textContent = (c.VisualizerOpacity || 80) + '%';
    var dm = document.getElementById('dimStrengthVal'); if (dm) dm.textContent = (c.DimmerStrength || 0) + '%';
    var nps = document.getElementById('npScaleVal'); if (nps) nps.textContent = (c.NowPlayingScale || 100) + '%';
    var npo = document.getElementById('npOpacityVal'); if (npo) npo.textContent = (c.NowPlayingOpacity || 92) + '%';
    var ws = document.getElementById('wthScaleVal'); if (ws) ws.textContent = (c.WeatherScale || 100) + '%';
    var wo = document.getElementById('wthOpacityVal'); if (wo) wo.textContent = (c.WeatherOpacity || 92) + '%';
    var npx = document.getElementById('npXVal'); if (npx) npx.textContent = (c.NowPlayingX >= 0 ? Math.round(c.NowPlayingX) + '%' : 'Авто');
    var npy = document.getElementById('npYVal'); if (npy) npy.textContent = (c.NowPlayingY >= 0 ? Math.round(c.NowPlayingY) + '%' : 'Авто');
    var wx = document.getElementById('wthXVal'); if (wx) wx.textContent = (c.WeatherX >= 0 ? Math.round(c.WeatherX) + '%' : 'Авто');
    var wy = document.getElementById('wthYVal'); if (wy) wy.textContent = (c.WeatherY >= 0 ? Math.round(c.WeatherY) + '%' : 'Авто');

    var box = document.getElementById('clockPreviewInner');
    var tEl = document.getElementById('clkPrevTime');
    var dEl = document.getElementById('clkPrevDate');
    box.style.opacity = c.Opacity / 100;
    box.style.fontFamily = c.Font + ', Segoe UI, sans-serif';
    box.style.color = c.TextColor;

    var useGlass = c.GlassBackdrop && (c.Style === 'glass' || c.Style === 'neon');
    if (useGlass) {
      box.style.padding = '16px 32px';
      box.style.borderRadius = '18px';
      box.style.background = c.Style === 'neon' ? 'rgba(5,8,17,0.55)' : 'rgba(255,255,255,0.06)';
      box.style.border = c.Style === 'neon' ? ('1.5px solid ' + c.GlowColor + '88') : '1px solid rgba(255,255,255,0.16)';
      box.style.boxShadow = c.Style === 'neon' ? ('0 0 ' + (c.GlowStrength + 8) + 'px ' + c.GlowColor + '44') : '0 12px 32px rgba(0,0,0,0.4)';
    } else {
      box.style.padding = '0'; box.style.background = 'transparent'; box.style.border = 'none'; box.style.boxShadow = 'none';
    }

    var scaledSz = Math.min(68, Math.max(26, Math.round(c.FontSize * 0.65)));
    tEl.style.fontSize = scaledSz + 'px';
    tEl.style.fontWeight = c.Style === 'poster' ? '800' : (c.Style === 'neon' ? '600' : '200');
    tEl.style.textShadow = c.GlowStrength > 0 ? ('0 0 ' + c.GlowStrength + 'px ' + c.GlowColor) : 'none';
    dEl.style.fontSize = Math.max(11, Math.round(scaledSz * 0.24)) + 'px';
    dEl.style.display = c.ShowDate ? 'block' : 'none';

    var now = new Date();
    var h = now.getHours();
    var suf = '';
    if (!c.Use24h) { suf = h >= 12 ? ' PM' : ' AM'; h = h % 12; if (h === 0) h = 12; }
    var p2 = function (n) { return n < 10 ? '0' + n : '' + n; };
    tEl.textContent = p2(h) + ':' + p2(now.getMinutes()) + (c.ShowSeconds ? ':' + p2(now.getSeconds()) : '') + suf;
  }

  ['clkEnabled', 'clkStyle', 'clkFont', 'clkSize', 'clkPosition', 'clkTextColor', 'clkGlowColor', 'clkGlow', 'clkOpacity', 'clkUse24h', 'clkShowSeconds', 'clkShowDate', 'clkGlassBg', 'clkShowGreeting', 'clkCustomGreeting', 'visEnabled', 'visStyle', 'visColor', 'visHeight', 'visOpacity', 'curEffect', 'curColor', 'sysHudEnabled', 'sysHudPos', 'dimStrength', 'dimAutoNight', 'dimWarmFilter', 'npEnabled', 'npPosition', 'npStyle', 'npScale', 'npOpacity', 'npShowEq', 'npShowSource', 'npTextColor', 'npAccentColor', 'npX', 'npY', 'wthEnabled', 'wthCity', 'wthPosition', 'wthStyle', 'wthUnit', 'wthScale', 'wthOpacity', 'wthShowDetails', 'wthTextColor', 'wthAccentColor', 'wthX', 'wthY'].forEach(function (id) {
    var el = document.getElementById(id);
    if (!el) return;
    var evt = (el.type === 'range' || el.type === 'color' || el.type === 'text') ? 'input' : 'change';
    el.addEventListener(evt, function () {
      if (id === 'npPosition') {
        var nxEl = document.getElementById('npX'); if (nxEl) nxEl.value = '-1';
        var nyEl = document.getElementById('npY'); if (nyEl) nyEl.value = '-1';
      } else if (id === 'wthPosition') {
        var wxEl = document.getElementById('wthX'); if (wxEl) wxEl.value = '-1';
        var wyEl = document.getElementById('wthY'); if (wyEl) wyEl.value = '-1';
      }
      var cfg = readClockForm();
      updateClockPreviewDom(cfg);
      if (appState && appState.Settings) appState.Settings.Clock = cfg;
      send('updateClock', { clock: cfg });
      try {
        var frame = document.getElementById('ambientPreview');
        if (frame && frame.contentWindow && frame.contentWindow.__auraUpdateClock) {
          frame.contentWindow.__auraUpdateClock(cfg);
        }
      } catch (e) {}
    });
  });

  setInterval(function () {
    if (document.getElementById('tab-clock').classList.contains('active')) {
      updateClockPreviewDom(readClockForm());
    }
  }, 1000);

  // 1-Click Clock Studio Presets
  var CLK_PRESETS = {
    lockscreen: { Enabled: true, Style: 'minimal', Font: 'Segoe UI', FontSize: 98, Position: 'top-center', TextColor: '#ffffff', GlowColor: '#38bdf8', GlowStrength: 8, Opacity: 95, Use24h: true, ShowSeconds: false, ShowDate: true, GlassBackdrop: false },
    glasshud:   { Enabled: true, Style: 'glass',   Font: 'Segoe UI', FontSize: 84, Position: 'center',     TextColor: '#ffffff', GlowColor: '#38bdf8', GlowStrength: 16, Opacity: 95, Use24h: true, ShowSeconds: true,  ShowDate: true, GlassBackdrop: true },
    cybermono:  { Enabled: true, Style: 'neon',    Font: 'Cascadia Mono', FontSize: 70, Position: 'bottom-left', TextColor: '#e0f2fe', GlowColor: '#38bdf8', GlowStrength: 24, Opacity: 95, Use24h: true, ShowSeconds: true, ShowDate: true, GlassBackdrop: true },
    poster:     { Enabled: true, Style: 'poster',  Font: 'Impact',   FontSize: 126, Position: 'center',    TextColor: '#ffffff', GlowColor: '#000000', GlowStrength: 0, Opacity: 72, Use24h: true, ShowSeconds: false, ShowDate: true, GlassBackdrop: false },
    corner:     { Enabled: true, Style: 'minimal', Font: 'Segoe UI', FontSize: 54, Position: 'top-right',  TextColor: '#f8fafc', GlowColor: '#38bdf8', GlowStrength: 6, Opacity: 88, Use24h: true, ShowSeconds: false, ShowDate: false, GlassBackdrop: false }
  };
  document.querySelectorAll('#clkPresets .grade-pill').forEach(function (btn) {
    btn.addEventListener('click', function () {
      var preset = CLK_PRESETS[btn.getAttribute('data-preset')];
      if (!preset) return;
      if (appState && appState.Settings) appState.Settings.Clock = Object.assign({}, preset);
      renderClockStudio();
      send('updateClock', { clock: preset });
      showToast('Пресет часов: ' + btn.textContent);
    });
  });

  // Navigation tabs + Liquid Gliding Pill Indicator
  var navButtons = Array.prototype.slice.call(document.querySelectorAll('.nav-item'));
  var navGlider = document.getElementById('navGlider');
  function moveNavGlider(index) {
    if (!navGlider) return;
    navGlider.style.transform = 'translateY(' + (index * 47) + 'px)';
  }
  navButtons.forEach(function (btn, idx) {
    btn.addEventListener('click', function () {
      navButtons.forEach(function (b) { b.classList.remove('active'); });
      document.querySelectorAll('.tab-panel').forEach(function (p) { p.classList.remove('active'); });
      btn.classList.add('active');
      moveNavGlider(idx);
      document.getElementById('tab-' + btn.dataset.tab).classList.add('active');
    });
  });

  // Bioluminescent Click Ripples on all buttons
  document.addEventListener('pointerdown', function (e) {
    var btn = e.target.closest && e.target.closest('.btn');
    if (!btn) return;
    var r = btn.getBoundingClientRect();
    var size = Math.max(r.width, r.height);
    var rip = document.createElement('span');
    rip.className = 'ripple';
    rip.style.width = rip.style.height = size + 'px';
    rip.style.left = (e.clientX - r.left - size / 2) + 'px';
    rip.style.top = (e.clientY - r.top - size / 2) + 'px';
    btn.appendChild(rip);
    setTimeout(function () { if (rip.parentNode) rip.parentNode.removeChild(rip); }, 560);
  });

  // Topbar actions
  document.getElementById('btnImportFile').addEventListener('click', function () { send('importFiles'); });
  document.getElementById('btnPause').addEventListener('click', function () { send('togglePause'); });
  document.getElementById('btnMute').addEventListener('click', function () { send('toggleMute'); });
  document.getElementById('btnNext').addEventListener('click', function () { send('nextWallpaper'); showToast('Переключено на следующие обои'); });
  document.getElementById('btnRandom').addEventListener('click', function () { send('randomWallpaper'); showToast('🎲 Случайные обои'); });
  document.getElementById('btnReattach').addEventListener('click', function () { send('reattach'); showToast('Слой рабочего стола обновлён'); });
  document.getElementById('btnQuickUpdate').addEventListener('click', function () {
    showToast('Проверка обновлений AuraWall...');
    send('smartUpdate');
  });
  document.getElementById('btnCheckUpdate').addEventListener('click', function () {
    document.getElementById('updateStatusText').textContent = 'Проверка обновлений...';
    send('checkUpdate');
  });
  document.getElementById('btnLocalUpdate').addEventListener('click', function () {
    document.getElementById('updateStatusText').textContent = 'Проверка и установка обновления...';
    send('smartUpdate');
  });
  document.getElementById('btnRemoteUpdate').addEventListener('click', function () {
    if (pendingRemoteUrl) send('applyUrlUpdate', { url: pendingRemoteUrl });
  });

  // URL Modal
  document.getElementById('btnImportUrl').addEventListener('click', function () {
    document.getElementById('urlModal').style.display = 'flex';
  });
  document.getElementById('btnCancelUrl').addEventListener('click', function () {
    document.getElementById('urlModal').style.display = 'none';
  });
  document.getElementById('btnConfirmUrl').addEventListener('click', function () {
    var title = document.getElementById('urlTitle').value.trim();
    var url = document.getElementById('urlAddress').value.trim();
    if (url) {
      send('importUrl', { title: title, url: url });
      document.getElementById('urlModal').style.display = 'none';
      document.getElementById('urlTitle').value = '';
      document.getElementById('urlAddress').value = '';
      showToast('URL-обои добавлены');
    }
  });

  document.getElementById('searchInput').addEventListener('input', renderGrid);
  document.getElementById('sortSelect').addEventListener('change', renderGrid);

  // Library Grid Density Switcher (S / M / L)
  function applyGridDensity(sz) {
    var g = document.getElementById('wallpaperGrid');
    if (!g) return;
    g.classList.remove('grid-sm', 'grid-lg');
    if (sz === 'sm') g.classList.add('grid-sm');
    else if (sz === 'lg') g.classList.add('grid-lg');
    document.querySelectorAll('.density-btn').forEach(function (b) {
      b.classList.toggle('active', b.getAttribute('data-size') === sz);
    });
    try { localStorage.setItem('aurawall_grid_density', sz); } catch (e) {}
  }
  document.querySelectorAll('.density-btn').forEach(function (b) {
    b.addEventListener('click', function () { applyGridDensity(b.getAttribute('data-size')); });
  });
  try {
    var savedDens = localStorage.getItem('aurawall_grid_density');
    if (savedDens) applyGridDensity(savedDens);
  } catch (e) {}

  // Inspector Apply / Delete
  document.getElementById('btnApplySelected').addEventListener('click', function () {
    if (!selectedWpId) return;
    var monIdx = parseInt(document.getElementById('monitorSelect').value, 10);
    send('applyWallpaper', { wallpaperId: selectedWpId, monitorIndex: isNaN(monIdx) ? -1 : monIdx });
    showToast('Обои применены на рабочий стол');
  });
  document.getElementById('btnDeleteSelected').addEventListener('click', function () {
    if (!selectedWpId) return;
    send('deleteWallpaper', { id: selectedWpId });
    selectedWpId = null;
    renderInspector();
    showToast('Удалено из библиотеки');
  });
  document.getElementById('btnResetParams').addEventListener('click', function () {
    if (!selectedWpId) return;
    send('resetParams', { id: selectedWpId });
    showToast('Параметры сброшены');
  });
  document.getElementById('btnRevealFile').addEventListener('click', function () {
    if (!selectedWpId) return;
    send('revealFile', { id: selectedWpId });
  });
  document.getElementById('btnSnapshot').addEventListener('click', function () {
    send('captureSnapshot');
  });
  document.getElementById('btnRenameWp').addEventListener('click', function () {
    if (!selectedWpId || !appState) return;
    var wp = (appState.Library || []).find(function (x) { return x.Id === selectedWpId; });
    if (!wp) return;
    var next = prompt('Новое название обоев:', wp.Title || '');
    if (next && next.trim()) {
      send('renameWallpaper', { id: selectedWpId, title: next.trim() });
      showToast('Переименовано: ' + next.trim());
    }
  });
  document.getElementById('btnExportBackup').addEventListener('click', function () { send('exportBackup'); });
  document.getElementById('btnImportBackup').addEventListener('click', function () { send('importBackup'); });
  document.getElementById('btnClearCache').addEventListener('click', function () { send('clearCache'); });
  document.getElementById('btnImportFolder').addEventListener('click', function () { send('importFolder'); });
  document.getElementById('btnPruneMissing').addEventListener('click', function () { send('pruneMissing'); });
  document.getElementById('btnOpenDataDir').addEventListener('click', function () { send('openDataDir'); });

  // Procedural WebAudio Ambient Focus Soundscapes (zero external files)
  var ambCtx = null, ambGain = null, ambNodes = [];
  function stopAmbientSound() {
    ambNodes.forEach(function (n) { try { n.stop && n.stop(); n.disconnect && n.disconnect(); } catch (e) {} });
    ambNodes = [];
  }
  function startAmbientSound(mode) {
    stopAmbientSound();
    if (!mode || mode === 'off') return;
    try {
      if (!ambCtx) ambCtx = new (window.AudioContext || window.webkitAudioContext)();
      if (ambCtx.state === 'suspended') ambCtx.resume();
      ambGain = ambCtx.createGain();
      var vol = (parseInt(document.getElementById('ambientSoundVol').value, 10) || 35) / 100;
      ambGain.gain.value = vol * 0.28;
      ambGain.connect(ambCtx.destination);
      ambNodes.push(ambGain);

      if (mode === 'rain' || mode === 'brown') {
        var bufLen = ambCtx.sampleRate * 2;
        var buf = ambCtx.createBuffer(1, bufLen, ambCtx.sampleRate);
        var data = buf.getChannelData(0);
        var last = 0;
        for (var i = 0; i < bufLen; i++) {
          var white = Math.random() * 2 - 1;
          last = (last + (mode === 'brown' ? 0.02 : 0.08) * white) / (mode === 'brown' ? 1.02 : 1.08);
          data[i] = last * (mode === 'brown' ? 3.2 : 1.8);
        }
        var src = ambCtx.createBufferSource();
        src.buffer = buf; src.loop = true;
        var flt = ambCtx.createBiquadFilter();
        flt.type = mode === 'rain' ? 'bandpass' : 'lowpass';
        flt.frequency.value = mode === 'rain' ? 950 : 320;
        src.connect(flt); flt.connect(ambGain);
        src.start();
        ambNodes.push(src, flt);
      } else if (mode === 'space') {
        [55, 82.41, 110.2].forEach(function (freq) {
          var osc = ambCtx.createOscillator();
          osc.type = 'sine'; osc.frequency.value = freq;
          var g = ambCtx.createGain(); g.gain.value = 0.25;
          osc.connect(g); g.connect(ambGain);
          osc.start();
          ambNodes.push(osc, g);
        });
      }
    } catch (e) {}
  }
  document.getElementById('ambientSoundSelect').addEventListener('change', function (e) {
    startAmbientSound(e.target.value);
    showToast(e.target.value === 'off' ? 'Амбиент выключен' : 'Амбиент включён');
  });
  document.getElementById('ambientSoundVol').addEventListener('input', function (e) {
    document.getElementById('ambientVolVal').textContent = e.target.value + '%';
    if (ambGain) ambGain.gain.value = (parseInt(e.target.value, 10) / 100) * 0.28;
  });

  // Editor
  document.getElementById('sceneCode').value = starterSceneTemplate;
  document.getElementById('scenePreviewFrame').srcdoc = starterSceneTemplate;

  document.getElementById('btnPreviewScene').addEventListener('click', function () {
    document.getElementById('scenePreviewFrame').srcdoc = document.getElementById('sceneCode').value;
    showToast('Предпросмотр обновлён');
  });
  document.getElementById('btnToggleCode').addEventListener('click', function () {
    var ed = document.getElementById('sceneCode');
    ed.style.display = ed.style.display === 'none' ? 'block' : 'none';
  });
  var editorDebounce = null;
  document.getElementById('sceneCode').addEventListener('input', function () {
    if (editorDebounce) clearTimeout(editorDebounce);
    editorDebounce = setTimeout(function () {
      document.getElementById('scenePreviewFrame').srcdoc = document.getElementById('sceneCode').value;
    }, 550);
  });

  // Glass Right-Click Context Menu for Wallpaper Cards
  var ctxTargetWp = null;
  var ctxMenu = document.getElementById('ctxMenu');
  function hideCtxMenu() { if (ctxMenu) ctxMenu.style.display = 'none'; }
  window.addEventListener('click', hideCtxMenu);
  window.addEventListener('blur', hideCtxMenu);
  window.addEventListener('keydown', function (e) { if (e.key === 'Escape') hideCtxMenu(); });

  ctxMenu.querySelectorAll('.ctx-item').forEach(function (btn) {
    btn.addEventListener('click', function (ev) {
      ev.stopPropagation();
      if (!ctxTargetWp) return;
      var w = ctxTargetWp;
      var act = btn.getAttribute('data-act');
      hideCtxMenu();
      if (act === 'apply') {
        var monIdx = parseInt(document.getElementById('monitorSelect').value, 10);
        send('applyWallpaper', { wallpaperId: w.Id, monitorIndex: isNaN(monIdx) ? -1 : monIdx });
        showToast('Применено: ' + w.Title);
      } else if (act === 'fav') {
        send('toggleFavorite', { id: w.Id });
      } else if (act === 'rename') {
        var next = prompt('Новое название обоев:', w.Title || '');
        if (next && next.trim()) send('renameWallpaper', { id: w.Id, title: next.trim() });
      } else if (act === 'reset') {
        send('resetParams', { id: w.Id });
        showToast('Параметры сброшены');
      } else if (act === 'reveal') {
        send('revealFile', { id: w.Id });
      } else if (act === 'delete') {
        send('deleteWallpaper', { id: w.Id });
        if (selectedWpId === w.Id) { selectedWpId = null; renderInspector(); }
      }
    });
  });
  document.getElementById('btnSaveScene').addEventListener('click', function () {
    send('saveScene', {
      id: editingSceneId,
      title: document.getElementById('sceneTitle').value.trim() || 'Моя сцена',
      html: document.getElementById('sceneCode').value
    });
    showToast('Сцена сохранена и применена');
  });
  document.getElementById('sceneTemplateSelect').addEventListener('change', function (e) {
    var val = e.target.value;
    if (!val) {
      editingSceneId = '';
      document.getElementById('sceneTitle').value = 'Моя интерактивная сцена';
      document.getElementById('sceneCode').value = starterSceneTemplate;
      document.getElementById('scenePreviewFrame').srcdoc = starterSceneTemplate;
    } else {
      send('loadSceneCode', { id: val });
    }
  });

  // Playlists
  document.getElementById('btnSavePlaylist').addEventListener('click', function () {
    if (!appState) return;
    var pl = appState.Playlists[0] || { Id: 'pl_default', WallpaperIds: [] };
    pl.Name = document.getElementById('plName').value.trim() || 'Плейлист';
    pl.IntervalSeconds = parseInt(document.getElementById('plInterval').value, 10) || 180;
    pl.Shuffle = document.getElementById('plShuffle').checked;
    var checked = [];
    document.querySelectorAll('.pl-wp-check:checked').forEach(function (cb) { checked.push(cb.value); });
    pl.WallpaperIds = checked;

    var s = Object.assign({}, appState.Settings);
    s.PlaylistEnabled = document.getElementById('plEnabled').checked;
    s.ActivePlaylistId = pl.Id;

    send('savePlaylist', { playlist: pl });
    send('updateSettings', { settings: s });
    showToast('Плейлист сохранён');
  });

  document.getElementById('btnSaveDayNight').addEventListener('click', function () {
    if (!appState) return;
    var s = Object.assign({}, appState.Settings);
    s.DayNight = {
      Enabled: document.getElementById('dnEnabled').checked,
      DayStartHour: Math.max(0, Math.min(23, parseInt(document.getElementById('dnDayHour').value, 10) || 7)),
      NightStartHour: Math.max(0, Math.min(23, parseInt(document.getElementById('dnNightHour').value, 10) || 20)),
      DayWallpaperId: document.getElementById('dnDayWp').value || '',
      NightWallpaperId: document.getElementById('dnNightWp').value || ''
    };
    send('updateSettings', { settings: s });
    showToast('Расписание День/Ночь сохранено');
  });

  // Settings
  document.getElementById('setAudioSens').addEventListener('input', function (e) {
    document.getElementById('setAudioSensVal').textContent = parseFloat(e.target.value).toFixed(1);
  });
  document.getElementById('btnSaveSettings').addEventListener('click', function () {
    if (!appState) return;
    var s = Object.assign({}, appState.Settings);
    s.FullscreenAction = document.getElementById('setFullscreen').value;
    s.FpsLimit = parseInt(document.getElementById('setFps').value, 10);
    s.PauseOnMaximized = document.getElementById('setPauseMax').checked;
    s.PauseOnBattery = document.getElementById('setPauseBattery').checked;
    s.AudioReactiveEnabled = document.getElementById('setAudioEnabled').checked;
    s.AudioSensitivity = parseFloat(document.getElementById('setAudioSens').value);
    s.SpanMonitors = document.getElementById('setSpanMonitors').checked;
    s.StartWithWindows = document.getElementById('setAutostart').checked;
    s.StartMinimized = document.getElementById('setMinimized').checked;
    s.GlobalHotkeysEnabled = document.getElementById('setGlobalHotkeys').checked;
    s.UpdateSourceDir = document.getElementById('setUpdateSource').value.trim();
    s.UpdateManifestUrl = document.getElementById('setUpdateUrl').value.trim();
    s.AutoUpdateEnabled = !!(document.getElementById('setAutoUpdate') && document.getElementById('setAutoUpdate').checked);
    s.Language = document.getElementById('setLanguage').value || 'ru';
    s.UiTheme = document.getElementById('setUiTheme').value || 'ice';
    s.TransitionStyle = document.getElementById('setTransitionStyle').value || 'cinematic';
    var icEl = document.getElementById('setIdleCinema');
    s.IdleCinemaMinutes = icEl ? (parseInt(icEl.value, 10) || 0) : 0;
    applyLanguage(s.Language);
    applyUiTheme(s.UiTheme);
    send('updateSettings', { settings: s });
    showToast(getLangDict().toastSaved);
  });

  document.getElementById('setUiTheme').addEventListener('change', function (e) {
    var theme = e.target.value;
    applyUiTheme(theme);
    if (appState && appState.Settings) {
      appState.Settings.UiTheme = theme;
      send('updateSettings', { settings: Object.assign({}, appState.Settings, { UiTheme: theme }) });
      showToast(getLangDict().toastTheme || 'Тема обновлена');
    }
  });

  document.getElementById('setTransitionStyle').addEventListener('change', function (e) {
    var tr = e.target.value || 'cinematic';
    if (appState && appState.Settings) {
      appState.Settings.TransitionStyle = tr;
      send('updateSettings', { settings: Object.assign({}, appState.Settings, { TransitionStyle: tr }) });
      showToast(getLangDict().toastTransition || 'Анимация перехода обновлена');
    }
  });

  document.getElementById('setLanguage').addEventListener('change', function (e) {
    var lang = e.target.value;
    if (appState && appState.Settings) {
      appState.Settings.Language = lang;
      var s = Object.assign({}, appState.Settings, { Language: lang });
      applyLanguage(lang);
      send('updateSettings', { settings: s });
      showToast((I18N[lang] || I18N.ru).toastSaved);
    } else {
      applyLanguage(lang);
    }
  });

  // Message handler from C#
  if (window.chrome && window.chrome.webview) {
    window.chrome.webview.addEventListener('message', function (event) {
      var data = event.data;
      if (!data) return;
      if (data.type === 'state') {
        appState = data.state;
        monitors = data.monitors || [];
        fileSizes = data.fileSizes || {};
        previewUrls = data.previewUrls || {};
        if (data.version) {
          document.getElementById('appVersionBadge').textContent = 'v' + data.version;
        }
        if (!selectedWpId && appState.Library && appState.Library.length > 0) {
          var firstActive = (appState.Settings && appState.Settings.MonitorWallpapers && appState.Settings.MonitorWallpapers['0']) || appState.Library[0].Id;
          selectedWpId = firstActive;
        }
        renderAll();
        dismissBootSplash();
      } else if (data.type === 'updateStatus' && data.result) {
        var r = data.result;
        document.getElementById('updateStatusText').textContent = r.Message || ('Версия ' + r.CurrentVersion);
        pendingRemoteUrl = r.DownloadUrl || '';
        document.getElementById('btnRemoteUpdate').style.display = (r.HasUpdate && pendingRemoteUrl) ? 'inline-block' : 'none';
        if (r.HasUpdate) showToast(r.Message || 'Доступно обновление!');
      } else if (data.type === 'updateProgress') {
        document.getElementById('updateStatusText').textContent = data.message || 'Обновление...';
        showToast(data.message || 'Обновление...');
      } else if (data.type === 'updateError') {
        document.getElementById('updateStatusText').textContent = 'Ошибка: ' + (data.message || '');
        showToast('Ошибка обновления: ' + (data.message || ''));
      } else if (data.type === 'sceneCode') {
        editingSceneId = data.id || '';
        document.getElementById('sceneTitle').value = data.title || 'Сцена';
        document.getElementById('sceneCode').value = data.html || starterSceneTemplate;
        document.getElementById('scenePreviewFrame').srcdoc = document.getElementById('sceneCode').value;
      } else if (data.type === 'toast' && data.message) {
        showToast(data.message);
      } else if (data.type === 'telemetry') {
        var ramEl = document.getElementById('hudRam');
        if (ramEl && data.ramMb !== undefined) ramEl.textContent = data.ramMb + ' MB';
        var peakBar = document.getElementById('audioPeakBar');
        if (peakBar && data.audioPeak !== undefined) peakBar.style.width = Math.round(Math.min(1, data.audioPeak) * 100) + '%';
        var stTrack = document.getElementById('studioNpTrack');
        var stSrc = document.getElementById('studioNpSrc');
        if (stTrack && data.track !== undefined) {
          stTrack.textContent = data.track ? data.track : 'Нет активного трека (запустите Spotify / YouTube Music)';
        }
        if (stSrc && data.trackSource !== undefined) {
          stSrc.textContent = data.trackSource ? (data.trackSource + ' · СЕЙЧАС ИГРАЕТ') : 'МЕДИА-ПЛЕЕР';
        }
      } else if (data.type === 'uiVisibility') {
        uiHidden = !!data.hidden;
        syncAmbientState(60);
        var frame = document.getElementById('ambientPreview');
        if (uiHidden) {
          setTimeout(function () {
            if (uiHidden && frame && frame.src !== 'about:blank') {
              try { if (frame.contentWindow && frame.contentWindow.__auraDispose) frame.contentWindow.__auraDispose(); } catch (e) {}
              frame.src = 'about:blank';
              currentAmbientUrl = '';
            }
          }, 3000);
        } else if (selectedWpId && appState && appState.Library) {
          var activeWp = appState.Library.find(function (x) { return x.Id === selectedWpId; });
          if (activeWp) updateAmbientBackdrop(activeWp);
        }
      }
    });
  }

  function renderAll() {
    if (!appState) return;
    var s = appState.Settings;

    // HUD Telemetry
    var fpsMode = s.FpsLimit === 15 ? 'ECO · 15 FPS' : (s.FpsLimit === 30 ? 'BAL · 30 FPS' : (s.FpsLimit === 0 ? 'MAX · ∞ FPS' : 'ULTRA · ' + s.FpsLimit + ' FPS'));
    document.getElementById('hudFps').textContent = fpsMode;
    if (monitors.length > 0) {
      document.getElementById('hudRes').textContent = monitors[0].width + '×' + monitors[0].height;
    }
    document.getElementById('hudAudio').textContent = s.AudioReactiveEnabled ? 'WASAPI ON' : 'WASAPI OFF';

    // Topbar status (crisp vector SVG icons)
    var SVG_PLAY = '<svg viewBox="0 0 24 24" fill="currentColor" stroke="none"><polygon points="6 4 20 12 6 20 6 4"/></svg>';
    var SVG_PAUSE = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="6" y="4" width="4" height="16" rx="1"/><rect x="14" y="4" width="4" height="16" rx="1"/></svg>';
    var SVG_VOL = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><polygon points="11 5 6 9 2 9 2 15 6 15 11 19 11 5"/><path d="M15.54 8.46a5 5 0 0 1 0 7.07"/><path d="M19.07 4.93a10 10 0 0 1 0 14.14"/></svg>';
    var SVG_MUTE = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><polygon points="11 5 6 9 2 9 2 15 6 15 11 19 11 5"/><line x1="23" y1="9" x2="17" y2="15"/><line x1="17" y1="9" x2="23" y2="15"/></svg>';

    var btnPause = document.getElementById('btnPause');
    btnPause.classList.toggle('active', !!s.GlobalPause);
    btnPause.innerHTML = s.GlobalPause ? SVG_PLAY : SVG_PAUSE;

    var btnMute = document.getElementById('btnMute');
    btnMute.classList.toggle('active', !!s.GlobalMute);
    btnMute.innerHTML = s.GlobalMute ? SVG_MUTE : SVG_VOL;

    var statusPill = document.getElementById('statusPill');
    statusPill.classList.toggle('paused', !!s.GlobalPause);
    document.getElementById('statusText').textContent = s.GlobalPause ? 'На паузе' : 'Движок активен';

    // Monitors dropdown
    var monSel = document.getElementById('monitorSelect');
    var prevMon = monSel.value || '-1';
    monSel.innerHTML = '<option value="-1">Все мониторы</option>';
    monitors.forEach(function (m) {
      var opt = document.createElement('option');
      opt.value = String(m.index);
      opt.textContent = m.name;
      monSel.appendChild(opt);
    });
    monSel.value = prevMon;

    var cntEl = document.getElementById('navLibCount');
    if (cntEl) cntEl.textContent = String((appState.Library || []).length);

    renderCategories();
    renderGrid();
    renderInspector();
    renderEditorTemplates();
    renderPlaylists();
    renderSettings();
    renderClockStudio();
  }

  function renderClockStudio() {
    var c = (appState && appState.Settings && appState.Settings.Clock) || {};
    document.getElementById('clkEnabled').checked = !!c.Enabled;
    document.getElementById('clkStyle').value = c.Style || 'glass';
    document.getElementById('clkFont').value = c.Font || 'Segoe UI';
    document.getElementById('clkSize').value = c.FontSize || 84;
    document.getElementById('clkPosition').value = c.Position || 'center';
    document.getElementById('clkTextColor').value = c.TextColor || '#ffffff';
    document.getElementById('clkGlowColor').value = c.GlowColor || '#00f0ff';
    document.getElementById('clkGlow').value = c.GlowStrength !== undefined ? c.GlowStrength : 18;
    document.getElementById('clkOpacity').value = c.Opacity !== undefined ? c.Opacity : 95;
    document.getElementById('clkUse24h').checked = c.Use24h !== false;
    document.getElementById('clkShowSeconds').checked = c.ShowSeconds !== false;
    document.getElementById('clkShowDate').checked = c.ShowDate !== false;
    document.getElementById('clkGlassBg').checked = c.GlassBackdrop !== false;
    if (document.getElementById('visEnabled')) document.getElementById('visEnabled').checked = !!c.VisualizerEnabled;
    if (document.getElementById('visStyle')) document.getElementById('visStyle').value = c.VisualizerStyle || 'bars';
    if (document.getElementById('visColor')) document.getElementById('visColor').value = c.VisualizerColor || '#38bdf8';
    if (document.getElementById('visHeight')) document.getElementById('visHeight').value = c.VisualizerHeight || 110;
    if (document.getElementById('visOpacity')) document.getElementById('visOpacity').value = c.VisualizerOpacity !== undefined ? c.VisualizerOpacity : 80;
    if (document.getElementById('curEffect')) document.getElementById('curEffect').value = c.CursorEffect || 'none';
    if (document.getElementById('curColor')) document.getElementById('curColor').value = c.CursorColor || '#38bdf8';
    if (document.getElementById('sysHudEnabled')) document.getElementById('sysHudEnabled').checked = !!c.SystemHudEnabled;
    if (document.getElementById('sysHudPos')) document.getElementById('sysHudPos').value = c.SystemHudPosition || 'top-right';
    if (document.getElementById('dimStrength')) document.getElementById('dimStrength').value = c.DimmerStrength || 0;
    if (document.getElementById('dimAutoNight')) document.getElementById('dimAutoNight').checked = !!c.AutoNightDimmer;
    if (document.getElementById('dimWarmFilter')) document.getElementById('dimWarmFilter').checked = !!c.WarmNightFilter;
    if (document.getElementById('clkShowGreeting')) document.getElementById('clkShowGreeting').checked = !!c.ShowGreeting;
    if (document.getElementById('clkCustomGreeting')) document.getElementById('clkCustomGreeting').value = c.CustomGreeting || '';
    if (document.getElementById('npEnabled')) document.getElementById('npEnabled').checked = !!c.NowPlayingEnabled;
    if (document.getElementById('npPosition')) document.getElementById('npPosition').value = c.NowPlayingPosition || 'bottom-left';
    if (document.getElementById('npStyle')) document.getElementById('npStyle').value = c.NowPlayingStyle || 'glass';
    if (document.getElementById('npScale')) document.getElementById('npScale').value = c.NowPlayingScale || 100;
    if (document.getElementById('npOpacity')) document.getElementById('npOpacity').value = c.NowPlayingOpacity !== undefined ? c.NowPlayingOpacity : 92;
    if (document.getElementById('npShowEq')) document.getElementById('npShowEq').checked = c.NowPlayingShowEq !== false;
    if (document.getElementById('npShowSource')) document.getElementById('npShowSource').checked = c.NowPlayingShowSource !== false;
    if (document.getElementById('npTextColor')) document.getElementById('npTextColor').value = c.NowPlayingTextColor || '#f1f5f9';
    if (document.getElementById('npAccentColor')) document.getElementById('npAccentColor').value = c.NowPlayingAccentColor || '#38bdf8';
    if (document.getElementById('npX')) document.getElementById('npX').value = c.NowPlayingX !== undefined ? c.NowPlayingX : -1;
    if (document.getElementById('npY')) document.getElementById('npY').value = c.NowPlayingY !== undefined ? c.NowPlayingY : -1;
    if (document.getElementById('wthEnabled')) document.getElementById('wthEnabled').checked = !!c.WeatherEnabled;
    if (document.getElementById('wthCity')) document.getElementById('wthCity').value = c.WeatherCity || '';
    if (document.getElementById('wthPosition')) document.getElementById('wthPosition').value = c.WeatherPosition || 'top-left';
    if (document.getElementById('wthStyle')) document.getElementById('wthStyle').value = c.WeatherStyle || 'pill';
    if (document.getElementById('wthUnit')) document.getElementById('wthUnit').value = c.WeatherUnit || 'C';
    if (document.getElementById('wthScale')) document.getElementById('wthScale').value = c.WeatherScale || 100;
    if (document.getElementById('wthOpacity')) document.getElementById('wthOpacity').value = c.WeatherOpacity !== undefined ? c.WeatherOpacity : 92;
    if (document.getElementById('wthShowDetails')) document.getElementById('wthShowDetails').checked = c.WeatherShowDetails !== false;
    if (document.getElementById('wthTextColor')) document.getElementById('wthTextColor').value = c.WeatherTextColor || '#e0f2fe';
    if (document.getElementById('wthAccentColor')) document.getElementById('wthAccentColor').value = c.WeatherAccentColor || '#38bdf8';
    if (document.getElementById('wthX')) document.getElementById('wthX').value = c.WeatherX !== undefined ? c.WeatherX : -1;
    if (document.getElementById('wthY')) document.getElementById('wthY').value = c.WeatherY !== undefined ? c.WeatherY : -1;
    updateClockPreviewDom(readClockForm());
  }

  function renderCategories() {
    var cats = ['Все', '★ Избранное'];
    (appState.Library || []).forEach(function (w) {
      if (w.Category && cats.indexOf(w.Category) === -1) cats.push(w.Category);
    });
    var container = document.getElementById('categoryPills');
    container.innerHTML = '';
    cats.forEach(function (c) {
      var btn = document.createElement('button');
      btn.className = 'filter-pill' + (activeCategory === c ? ' active' : '');
      btn.textContent = c;
      btn.addEventListener('click', function () {
        activeCategory = c;
        var cntEl = document.getElementById('navLibCount');
    if (cntEl) cntEl.textContent = String((appState.Library || []).length);

    renderCategories();
        renderGrid();
      });
      container.appendChild(btn);
    });
  }

  function renderGrid() {
    var q = (document.getElementById('searchInput').value || '').toLowerCase();
    var grid = document.getElementById('wallpaperGrid');
    grid.innerHTML = '';

    var monMap = (appState.Settings && appState.Settings.MonitorWallpapers) || {};
    var activeIds = Object.values(monMap);
    var targetFps = (appState.Settings && appState.Settings.FpsLimit > 0) ? appState.Settings.FpsLimit + ' FPS' : 'MAX FPS';

    var sortMode = (document.getElementById('sortSelect') && document.getElementById('sortSelect').value) || 'default';
    var items = (appState.Library || []).slice();
    if (sortMode === 'fav') {
      items.sort(function (a, b) { return (b.IsFavorite ? 1 : 0) - (a.IsFavorite ? 1 : 0); });
    } else if (sortMode === 'name') {
      items.sort(function (a, b) { return String(a.Title || '').localeCompare(String(b.Title || '')); });
    } else if (sortMode === 'type') {
      items.sort(function (a, b) { return String(a.Type || '').localeCompare(String(b.Type || '')); });
    }

    items.forEach(function (w, idx) {
      if (activeCategory === '★ Избранное' && !w.IsFavorite) return;
      if (activeCategory !== 'Все' && activeCategory !== '★ Избранное' && w.Category !== activeCategory) return;
      if (q && (w.Title || '').toLowerCase().indexOf(q) === -1) return;

      var isActive = activeIds.indexOf(w.Id) !== -1;
      var activeMons = [];
      Object.keys(monMap).forEach(function (k) {
        if (monMap[k] === w.Id) activeMons.push('M' + (parseInt(k, 10) + 1));
      });
      var activeLabel = activeMons.length > 0 && monitors.length > 1 ? activeMons.join(' · ') : 'ACTIVE';
      var card = document.createElement('div');
      card.className = 'wp-card' + (selectedWpId === w.Id ? ' selected' : '');
      card.style.animationDelay = Math.min(idx * 35, 240) + 'ms';

      var icon = w.Type === 'video' ? '🎬' : w.Type === 'audio' ? '🎵' : w.Type === 'shader' ? '🌌' : w.Type === 'image' ? '🖼' : '✦';
      var sz = fileSizes[w.Id] || '—';
      var isMissing = (!w.IsBuiltIn && w.Type !== 'url' && sz === '—');
      var mediaUrl = previewUrls[w.Id] || '';

      var visualHtml = '<span style="opacity:0.75;">' + icon + '</span>';
      if (w.Type === 'video' && mediaUrl) {
        visualHtml = '<video class="wp-media-thumb" src="' + mediaUrl + '#t=0.5" muted playsinline preload="metadata" loop></video>';
      } else if (w.Type === 'image' && mediaUrl) {
        visualHtml = '<img class="wp-media-thumb" src="' + mediaUrl + '" loading="lazy" />';
      } else if (w.Id === 'preset_neon_audio') {
        visualHtml = '<div class="mini-vis"><div class="mini-bars"><span></span><span></span><span></span><span></span><span></span></div></div>';
      } else if (w.Id === 'preset_blackhole') {
        visualHtml = '<div class="mini-vis"><div class="mini-ring"></div></div>';
      } else if (w.Id === 'preset_synthwave') {
        visualHtml = '<div class="mini-vis"><div class="mini-sun"></div></div>';
      } else if (w.Id === 'preset_plasma' || w.Id === 'preset_ink' || w.Id === 'preset_mercury' || w.Id === 'preset_deep_nebula' || w.Id === 'preset_quantum_waves' || w.Id === 'preset_crystal' || w.Id === 'preset_biolum') {
        visualHtml = '<div class="mini-vis"><div class="mini-plasma"></div></div>';
      } else if (w.Id === 'preset_aurora' || w.Id === 'preset_ocean' || w.Id === 'preset_topography' || w.Id === 'preset_cyber_rain' || w.Id === 'preset_cyber_city' || w.Id === 'preset_snowfall') {
        visualHtml = '<div class="mini-vis"><div class="mini-aurora"></div></div>';
      } else if (w.Id === 'preset_warp' || w.Id === 'preset_isometric' || w.Id === 'preset_eclipse' || w.Id === 'preset_cyber_horizon' || w.Id === 'preset_dna_helix' || w.Id === 'preset_neural' || w.Id === 'preset_orbital' || w.Id === 'preset_wormhole' || w.Id === 'preset_aura_x') {
        visualHtml = '<div class="mini-vis"><div class="mini-ring"></div></div>';
      } else if (w.Id === 'preset_glass_hud') {
        var now = new Date();
        var hh = (now.getHours() < 10 ? '0' : '') + now.getHours();
        var mm = (now.getMinutes() < 10 ? '0' : '') + now.getMinutes();
        visualHtml = '<div class="mini-vis"><div class="mini-clock">' + hh + ':' + mm + '</div></div>';
      }

      card.innerHTML =
        '<div class="wp-thumb" style="background: radial-gradient(circle at 30% 25%, rgba(56,189,248,0.16), rgba(5,8,17,0.94) 78%);">' +
          visualHtml +
          '<div class="wp-badge">' + escapeHtml(w.Category || w.Type) + '</div>' +
          (isMissing ? '<div class="wp-missing-tag">MISSING</div>' : (isActive ? '<div class="wp-active-tag">' + activeLabel + '</div>' : '')) +
          '<div class="wp-hud-bar"><span>' + targetFps + '</span><span style="margin-right:32px;">' + escapeHtml(sz) + '</span></div>' +
          '<button class="wp-fav-btn' + (w.IsFavorite ? ' is-fav' : '') + '" title="Избранное">' + (w.IsFavorite ? '★' : '☆') + '</button>' +
        '</div>' +
        '<div class="wp-info">' +
          '<div class="wp-title">' + escapeHtml(w.Title) + '</div>' +
          '<div class="wp-meta"><span>' + escapeHtml(w.Author || '') + '</span>' +
          (w.IsAudioReactive ? '<span class="wp-audio-pill">AUDIO</span>' : '') + '</div>' +
        '</div>';

      var favBtn = card.querySelector('.wp-fav-btn');
      if (favBtn) {
        favBtn.addEventListener('click', function (ev) {
          ev.stopPropagation();
          send('toggleFavorite', { id: w.Id });
        });
      }
      var thumbVid = card.querySelector('video.wp-media-thumb');
      if (thumbVid) {
        card.addEventListener('mouseenter', function () { thumbVid.play().catch(function () {}); });
        card.addEventListener('mouseleave', function () { thumbVid.pause(); });
      }

      card.addEventListener('mousemove', function (ev) {
        var r = card.getBoundingClientRect();
        var lx = ev.clientX - r.left;
        var ly = ev.clientY - r.top;
        card.style.setProperty('--mx', lx + 'px');
        card.style.setProperty('--my', ly + 'px');
        var nx = (lx / r.width) - 0.5;
        var ny = (ly / r.height) - 0.5;
        card.style.transform = 'translateY(-4px) rotateX(' + (-ny * 9).toFixed(2) + 'deg) rotateY(' + (nx * 9).toFixed(2) + 'deg) scale(1.018)';
      });
      card.addEventListener('mouseleave', function () {
        card.style.transform = '';
      });
      card.addEventListener('click', function () {
        selectedWpId = w.Id;
        renderGrid();
        renderInspector();
      });
      card.addEventListener('contextmenu', function (ev) {
        ev.preventDefault();
        ctxTargetWp = w;
        selectedWpId = w.Id;
        renderGrid();
        renderInspector();
        var isLocal = !w.IsBuiltIn && w.Type !== 'url';
        document.getElementById('ctxReveal').style.display = isLocal ? 'block' : 'none';
        document.getElementById('ctxDelete').style.display = w.IsBuiltIn ? 'none' : 'block';
        document.getElementById('ctxDelSep').style.display = w.IsBuiltIn ? 'none' : 'block';
        ctxMenu.style.display = 'flex';
        var mx = Math.min(ev.clientX, window.innerWidth - 220);
        var my = Math.min(ev.clientY, window.innerHeight - 230);
        ctxMenu.style.left = mx + 'px';
        ctxMenu.style.top = my + 'px';
      });
      card.addEventListener('dblclick', function () {
        selectedWpId = w.Id;
        var monIdx = parseInt(document.getElementById('monitorSelect').value, 10);
        send('applyWallpaper', { wallpaperId: w.Id, monitorIndex: isNaN(monIdx) ? -1 : monIdx });
        showToast('Применено: ' + w.Title);
      });

      grid.appendChild(card);
    });
  }

  function renderInspector() {
    var empty = document.getElementById('inspectorEmpty');
    var body = document.getElementById('inspectorBody');
    var wp = (appState.Library || []).find(function (x) { return x.Id === selectedWpId; });
    if (!wp) {
      empty.style.display = 'block';
      body.style.display = 'none';
      return;
    }

    updateAmbientBackdrop(wp);

    empty.style.display = 'none';
    body.style.display = 'block';

    document.getElementById('inspType').textContent = (wp.Category || wp.Type || '').toUpperCase();
    document.getElementById('inspSize').textContent = fileSizes[wp.Id] || '—';
    document.getElementById('inspTitle').textContent = wp.Title;
    document.getElementById('inspDesc').textContent = wp.Description || '';
    document.getElementById('btnDeleteSelected').style.display = wp.IsBuiltIn ? 'none' : 'block';
    document.getElementById('btnRevealFile').style.display = (!wp.IsBuiltIn && wp.Type !== 'url') ? 'inline-block' : 'none';

    var resText = monitors.length > 0 ? (monitors[0].width + '×' + monitors[0].height) : 'AUTO';
    var fpsText = (appState.Settings && appState.Settings.FpsLimit > 0) ? appState.Settings.FpsLimit + ' FPS' : 'UNLIMITED';
    document.getElementById('inspSpecs').innerHTML =
      '<span class="spec-tag">' + resText + '</span>' +
      '<span class="spec-tag">' + fpsText + '</span>' +
      '<span class="spec-tag">' + (wp.Type || '').toUpperCase() + '</span>' +
      (wp.IsAudioReactive ? '<span class="spec-tag" style="color:var(--neon-cyan);">WASAPI SYNC</span>' : '');

    var gradesEl = document.getElementById('inspGrades');
    if (gradesEl) {
      if (wp.Type === 'video' || wp.Type === 'image') {
        gradesEl.style.display = 'flex';
        gradesEl.innerHTML = '';
        var grades = [
          { name: 'Обычный', p: { brightness: 100, contrast: 100, saturation: 100, hue: 0, vignette: 0 } },
          { name: 'Кино', p: { brightness: 95, contrast: 118, saturation: 88, hue: 195, vignette: 35 } },
          { name: 'Нуар Ч/Б', p: { brightness: 96, contrast: 132, saturation: 0, hue: 0, vignette: 45 } },
          { name: 'HDR', p: { brightness: 105, contrast: 120, saturation: 135, hue: 0, vignette: 15 } },
          { name: 'Закат', p: { brightness: 102, contrast: 110, saturation: 125, hue: 345, vignette: 25 } }
        ];
        grades.forEach(function (g) {
          var b = document.createElement('button');
          b.className = 'grade-pill';
          b.textContent = g.name;
          b.addEventListener('click', function () {
            wp.Params = Object.assign({}, wp.Params, g.p);
            send('updateParams', { wallpaperId: wp.Id, params: g.p });
            renderInspector();
            showToast('Цветокоррекция: ' + g.name);
          });
          gradesEl.appendChild(b);
        });
        if (wp.Type === 'video') {
          [0.5, 1.0, 1.5, 2.0].forEach(function (sp) {
            var sb = document.createElement('button');
            sb.className = 'grade-pill';
            sb.textContent = sp + 'x';
            sb.addEventListener('click', function () {
              wp.Params = Object.assign({}, wp.Params, { speed: sp });
              send('updateParams', { wallpaperId: wp.Id, params: { speed: sp } });
              renderInspector();
              showToast('Скорость видео: ' + sp + 'x');
            });
            gradesEl.appendChild(sb);
          });
        }
      } else {
        gradesEl.style.display = 'none';
      }
    }

    var paramsEl = document.getElementById('inspParams');
    paramsEl.innerHTML = '';

    var schema = wp.ParamSchema || [];
    if (schema.length === 0) {
      paramsEl.innerHTML = '<div style="font-size:12px;color:var(--text-muted);">У этих обоев нет настраиваемых параметров.</div>';
      return;
    }

    schema.forEach(function (def) {
      var val = (wp.Params && wp.Params[def.Key] !== undefined) ? wp.Params[def.Key] : def.DefaultValue;
      var wrap = document.createElement('div');
      wrap.className = 'param-item';

      function pushPatch(patch) {
        send('updateParams', { wallpaperId: wp.Id, params: patch });
        try {
          var frame = document.getElementById('ambientPreview');
          if (frame && frame.contentWindow && frame.contentWindow.__auraUpdateParams) {
            frame.contentWindow.__auraUpdateParams(patch);
          }
        } catch (e) {}
      }

      if (def.Type === 'range') {
        wrap.innerHTML = '<div class="param-label"><span>' + def.Label + '</span><span class="param-val" id="pv_' + def.Key + '">' + val + '</span></div>';
        var inp = document.createElement('input');
        inp.type = 'range'; inp.min = def.Min; inp.max = def.Max; inp.step = def.Step; inp.value = val;
        inp.addEventListener('input', function () {
          var num = parseFloat(inp.value);
          document.getElementById('pv_' + def.Key).textContent = num;
          wp.Params[def.Key] = num;
          var patch = {}; patch[def.Key] = num;
          pushPatch(patch);
        });
        wrap.appendChild(inp);
      } else if (def.Type === 'color') {
        wrap.innerHTML = '<div class="param-label"><span>' + def.Label + '</span><span class="param-val">' + (val || '') + '</span></div>';
        var col = document.createElement('input');
        col.type = 'color'; col.value = val || '#00f0ff';
        col.addEventListener('input', function () {
          wp.Params[def.Key] = col.value;
          var patch = {}; patch[def.Key] = col.value;
          pushPatch(patch);
        });
        wrap.appendChild(col);
      } else if (def.Type === 'toggle') {
        var lbl = document.createElement('label');
        lbl.className = 'toggle-label';
        var cb = document.createElement('input');
        cb.type = 'checkbox'; cb.checked = !!val;
        cb.addEventListener('change', function () {
          wp.Params[def.Key] = cb.checked;
          var patch = {}; patch[def.Key] = cb.checked;
          pushPatch(patch);
        });
        lbl.appendChild(cb);
        var sp = document.createElement('span'); sp.textContent = def.Label;
        lbl.appendChild(sp);
        wrap.appendChild(lbl);
      } else if (def.Type === 'select') {
        wrap.innerHTML = '<div class="param-label"><span>' + def.Label + '</span></div>';
        var sel = document.createElement('select');
        sel.className = 'select-pill';
        (def.Options || []).forEach(function (o) {
          var opt = document.createElement('option');
          opt.value = o; opt.textContent = o;
          sel.appendChild(opt);
        });
        sel.value = val;
        sel.addEventListener('change', function () {
          wp.Params[def.Key] = sel.value;
          var patch = {}; patch[def.Key] = sel.value;
          pushPatch(patch);
        });
        wrap.appendChild(sel);
      }

      paramsEl.appendChild(wrap);
    });
  }

  function renderEditorTemplates() {
    var sel = document.getElementById('sceneTemplateSelect');
    var cur = sel.value;
    sel.innerHTML = '<option value="">Новый шаблон (Canvas + Аудио)</option>';
    (appState.Library || []).forEach(function (w) {
      if (w.Type === 'shader' || w.Type === 'audio' || w.Type === 'web' || w.Type === 'scene') {
        var opt = document.createElement('option');
        opt.value = w.Id;
        opt.textContent = 'Редактировать: ' + w.Title;
        sel.appendChild(opt);
      }
    });
    sel.value = cur;
  }

  function renderPlaylists() {
    var pl = (appState.Playlists && appState.Playlists[0]) || { Name: 'Слайд-шоу', IntervalSeconds: 180, Shuffle: false, WallpaperIds: [] };
    document.getElementById('plEnabled').checked = !!appState.Settings.PlaylistEnabled;
    document.getElementById('plName').value = pl.Name || '';
    document.getElementById('plInterval').value = String(pl.IntervalSeconds || 180);
    document.getElementById('plShuffle').checked = !!pl.Shuffle;

    var list = document.getElementById('plWallpapersList');
    list.innerHTML = '';
    (appState.Library || []).forEach(function (w) {
      var lbl = document.createElement('label');
      lbl.className = 'pl-item';
      var cb = document.createElement('input');
      cb.type = 'checkbox'; cb.className = 'pl-wp-check'; cb.value = w.Id;
      cb.checked = (pl.WallpaperIds || []).indexOf(w.Id) !== -1;
      lbl.appendChild(cb);
      var sp = document.createElement('span'); sp.textContent = w.Title;
      lbl.appendChild(sp);
      list.appendChild(lbl);
    });

    // Day / Night selectors
    var dn = (appState.Settings && appState.Settings.DayNight) || {};
    document.getElementById('dnEnabled').checked = !!dn.Enabled;
    document.getElementById('dnDayHour').value = dn.DayStartHour !== undefined ? dn.DayStartHour : 7;
    document.getElementById('dnNightHour').value = dn.NightStartHour !== undefined ? dn.NightStartHour : 20;
    var daySel = document.getElementById('dnDayWp');
    var nightSel = document.getElementById('dnNightWp');
    daySel.innerHTML = ''; nightSel.innerHTML = '';
    (appState.Library || []).forEach(function (w) {
      var o1 = document.createElement('option'); o1.value = w.Id; o1.textContent = w.Title; daySel.appendChild(o1);
      var o2 = document.createElement('option'); o2.value = w.Id; o2.textContent = w.Title; nightSel.appendChild(o2);
    });
    if (dn.DayWallpaperId) daySel.value = dn.DayWallpaperId;
    if (dn.NightWallpaperId) nightSel.value = dn.NightWallpaperId;

    // Per-App Rules
    var ruleSel = document.getElementById('ruleWpSelect');
    if (ruleSel) {
      ruleSel.innerHTML = '';
      (appState.Library || []).forEach(function (w) {
        var o = document.createElement('option'); o.value = w.Id; o.textContent = w.Title; ruleSel.appendChild(o);
      });
    }
    var rulesList = document.getElementById('appRulesList');
    if (rulesList) {
      rulesList.innerHTML = '';
      var rules = (appState.Settings && appState.Settings.AppRules) || [];
      rules.forEach(function (r, idx) {
        var wp = (appState.Library || []).find(function (x) { return x.Id === r.WallpaperId; });
        var row = document.createElement('div');
        row.className = 'pl-item';
        row.style.justifyContent = 'space-between';
        row.innerHTML = '<span><b>' + escapeHtml(r.ProcessName) + '</b> → ' + escapeHtml(wp ? wp.Title : r.WallpaperId) + '</span>' +
          '<button class="btn btn-ghost" style="padding:3px 9px;font-size:11px;">✕</button>';
        row.querySelector('button').addEventListener('click', function () {
          var next = rules.slice();
          next.splice(idx, 1);
          var s = Object.assign({}, appState.Settings, { AppRules: next });
          appState.Settings = s;
          send('updateSettings', { settings: s });
          renderPlaylists();
          showToast('Правило удалено');
        });
        rulesList.appendChild(row);
      });
    }
  }

  function renderSettings() {
    var s = appState.Settings;
    document.getElementById('setFullscreen').value = s.FullscreenAction || 'pause';
    document.getElementById('setFps').value = String(s.FpsLimit !== undefined ? s.FpsLimit : 60);
    document.getElementById('setPauseMax').checked = !!s.PauseOnMaximized;
    document.getElementById('setPauseBattery').checked = !!s.PauseOnBattery;
    document.getElementById('setAudioEnabled').checked = !!s.AudioReactiveEnabled;
    document.getElementById('setAudioSens').value = s.AudioSensitivity || 1.0;
    document.getElementById('setAudioSensVal').textContent = (s.AudioSensitivity || 1.0).toFixed(1);
    document.getElementById('setSpanMonitors').checked = !!s.SpanMonitors;
    document.getElementById('setAutostart').checked = !!s.StartWithWindows;
    document.getElementById('setMinimized').checked = !!s.StartMinimized;
    document.getElementById('setGlobalHotkeys').checked = s.GlobalHotkeysEnabled !== false;
    document.getElementById('setUpdateSource').value = s.UpdateSourceDir || 'C:\\gemini wok\\AuraWall';
    document.getElementById('setUpdateUrl').value = s.UpdateManifestUrl || 'https://api.github.com/repos/arturzezraru-oss/AuraWall/releases/latest';
    var auEl = document.getElementById('setAutoUpdate');
    if (auEl) auEl.checked = s.AutoUpdateEnabled !== false;
    document.getElementById('setLanguage').value = s.Language || 'ru';
    document.getElementById('setUiTheme').value = s.UiTheme || 'ice';
    var trEl = document.getElementById('setTransitionStyle');
    if (trEl) trEl.value = s.TransitionStyle || 'cinematic';
    var icEl = document.getElementById('setIdleCinema');
    if (icEl) icEl.value = String(s.IdleCinemaMinutes || 0);
    applyLanguage(s.Language || 'ru');
    applyUiTheme(s.UiTheme || 'ice');
  }

  function escapeHtml(str) {
    return String(str || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
  }

  // === COMMAND PALETTE (Ctrl+K) ===
  var cmdBackdrop = document.getElementById('cmdBackdrop');
  var cmdInput = document.getElementById('cmdInput');
  var cmdList = document.getElementById('cmdList');
  var cmdItems = [];
  var cmdActiveIdx = 0;

  function buildCommandItems(query) {
    var q = (query || '').trim().toLowerCase();
    var monIdx = parseInt((document.getElementById('monitorSelect') && document.getElementById('monitorSelect').value) || '-1', 10);
    if (isNaN(monIdx)) monIdx = -1;

    var actions = [
      { label: 'Пауза / Продолжить обои', tag: 'ДЕЙСТВИЕ', run: function () { send('togglePause'); } },
      { label: 'Включить / Выключить звук', tag: 'ДЕЙСТВИЕ', run: function () { send('toggleMute'); } },
      { label: 'Следующие обои', tag: 'ДЕЙСТВИЕ', run: function () { send('nextWallpaper'); } },
      { label: 'Случайные обои', tag: 'ДЕЙСТВИЕ', run: function () { send('randomWallpaper'); } },
      { label: 'Перепривязать к рабочему столу', tag: 'СИСТЕМА', run: function () { send('reattach'); showToast('Слой рабочего стола обновлён'); } },
      { label: 'Сделать PNG-снимок обоев', tag: 'СНИМОК', run: function () { send('captureSnapshot'); } },
      { label: 'Режим Эко (15 FPS)', tag: 'FPS', run: function () { if (appState && appState.Settings) { var s = Object.assign({}, appState.Settings, { FpsLimit: 15 }); send('updateSettings', { settings: s }); showToast('Режим: ECO 15 FPS'); } } },
      { label: 'Режим Баланс (30 FPS)', tag: 'FPS', run: function () { if (appState && appState.Settings) { var s = Object.assign({}, appState.Settings, { FpsLimit: 30 }); send('updateSettings', { settings: s }); showToast('Режим: BALANCED 30 FPS'); } } },
      { label: 'Режим Ультра (60 FPS)', tag: 'FPS', run: function () { if (appState && appState.Settings) { var s = Object.assign({}, appState.Settings, { FpsLimit: 60 }); send('updateSettings', { settings: s }); showToast('Режим: ULTRA 60 FPS'); } } },
      { label: 'Вкл / Выкл часы поверх обоев (HUD)', tag: 'HUD', run: function () { var el = document.getElementById('clkEnabled'); if (el) { el.checked = !el.checked; el.dispatchEvent(new Event('change')); showToast(el.checked ? 'Часы включены' : 'Часы выключены'); } } },
      { label: 'Вкл / Выкл аудио-визуализатор (WASAPI)', tag: 'HUD', run: function () { var el = document.getElementById('visEnabled'); if (el) { el.checked = !el.checked; el.dispatchEvent(new Event('change')); showToast(el.checked ? 'Визуализатор включён' : 'Визуализатор выключен'); } } },
      { label: 'Вкл / Выкл Системный HUD (CPU / RAM)', tag: 'HUD', run: function () { var el = document.getElementById('sysHudEnabled'); if (el) { el.checked = !el.checked; el.dispatchEvent(new Event('change')); showToast(el.checked ? 'Системный HUD включён' : 'Системный HUD выключен'); } } },
      { label: 'Вкл / Выкл Ночное затемнение (Eye Care)', tag: 'HUD', run: function () { var el = document.getElementById('dimAutoNight'); if (el) { el.checked = !el.checked; el.dispatchEvent(new Event('change')); showToast(el.checked ? 'Ночное затемнение включено' : 'Ночное затемнение выключено'); } } },
      { label: 'Музыка: Предыдущий трек', tag: 'МЕДИА', run: function () { send('mediaPrev'); showToast('Предыдущий трек'); } },
      { label: 'Музыка: Пауза / Воспроизведение', tag: 'МЕДИА', run: function () { send('mediaPlayPause'); showToast('Пауза / Воспроизведение'); } },
      { label: 'Музыка: Следующий трек', tag: 'МЕДИА', run: function () { send('mediaNext'); showToast('Следующий трек'); } },
      { label: 'Обновить погоду сейчас', tag: 'ПОГОДА', run: function () { send('refreshWeather'); } },
      { label: 'Запустить скринсейвер сейчас (Idle Cinema)', tag: 'ЭКРАН', run: function () { send('launchCinema'); } },
      { label: 'Создать ярлыки (Рабочий стол + Пуск)', tag: 'СИСТЕМА', run: function () { send('createShortcuts'); } },
      { label: 'Проверить и установить обновления с GitHub', tag: 'ОБНОВЛЕНИЕ', run: function () { send('smartUpdate'); } },
      { label: 'Сжать оперативную память сейчас', tag: 'ОЗУ', run: function () { send('trimMemory'); } },
      { label: 'Профиль: Gaming Mode (30 FPS + Автопауза)', tag: 'ПРОФИЛЬ', run: function () { applyQuickProfile('gaming'); } },
      { label: 'Профиль: Focus Studio (Часы + 30 FPS)', tag: 'ПРОФИЛЬ', run: function () { applyQuickProfile('focus'); } },
      { label: 'Профиль: Cinema Ultra (60 FPS + Кино-вход)', tag: 'ПРОФИЛЬ', run: function () { applyQuickProfile('cinema'); } },
      { label: 'Профиль: Audio Reactive (60 FPS + Визуализатор)', tag: 'ПРОФИЛЬ', run: function () { applyQuickProfile('party'); } },
      { label: 'Импортировать файл обоев...', tag: 'ИМПОРТ', run: function () { send('importFiles'); } }
    ];

    var wps = ((appState && appState.Library) || []).map(function (w) {
      return {
        label: w.Title || w.Id,
        tag: (w.Category || w.Type || 'ОБОИ').toUpperCase(),
        run: function () {
          selectedWpId = w.Id;
          send('applyWallpaper', { wallpaperId: w.Id, monitorIndex: monIdx });
          renderGrid();
          renderInspector();
          showToast('Применено: ' + (w.Title || ''));
        }
      };
    });

    var all = wps.concat(actions);
    if (!q) return all.slice(0, 14);
    return all.filter(function (x) {
      return x.label.toLowerCase().indexOf(q) !== -1 || x.tag.toLowerCase().indexOf(q) !== -1;
    }).slice(0, 16);
  }

  function renderCommandList() {
    if (!cmdList) return;
    cmdItems = buildCommandItems(cmdInput ? cmdInput.value : '');
    if (cmdActiveIdx >= cmdItems.length) cmdActiveIdx = 0;
    cmdList.innerHTML = '';
    cmdItems.forEach(function (item, idx) {
      var div = document.createElement('div');
      div.className = 'cmd-item' + (idx === cmdActiveIdx ? ' active' : '');
      div.innerHTML = '<span>' + escapeHtml(item.label) + '</span><span class="cmd-item-tag">' + escapeHtml(item.tag) + '</span>';
      div.addEventListener('mouseenter', function () {
        cmdActiveIdx = idx;
        cmdList.querySelectorAll('.cmd-item').forEach(function (el, i) { el.classList.toggle('active', i === idx); });
      });
      div.addEventListener('click', function () {
        closeCommandPalette();
        item.run();
      });
      cmdList.appendChild(div);
    });
  }

  function openCommandPalette() {
    if (!cmdBackdrop) return;
    cmdBackdrop.style.display = 'flex';
    cmdActiveIdx = 0;
    if (cmdInput) { cmdInput.value = ''; cmdInput.focus(); }
    renderCommandList();
  }
  function closeCommandPalette() {
    if (cmdBackdrop) cmdBackdrop.style.display = 'none';
  }
  if (cmdBackdrop) {
    cmdBackdrop.addEventListener('click', function (e) { if (e.target === cmdBackdrop) closeCommandPalette(); });
  }
  if (cmdInput) {
    cmdInput.addEventListener('input', function () { cmdActiveIdx = 0; renderCommandList(); });
    cmdInput.addEventListener('keydown', function (e) {
      if (e.key === 'Escape') { e.preventDefault(); closeCommandPalette(); }
      else if (e.key === 'ArrowDown') { e.preventDefault(); if (cmdItems.length) { cmdActiveIdx = (cmdActiveIdx + 1) % cmdItems.length; renderCommandList(); } }
      else if (e.key === 'ArrowUp') { e.preventDefault(); if (cmdItems.length) { cmdActiveIdx = (cmdActiveIdx - 1 + cmdItems.length) % cmdItems.length; renderCommandList(); } }
      else if (e.key === 'Enter' && cmdItems[cmdActiveIdx]) { e.preventDefault(); var fn = cmdItems[cmdActiveIdx].run; closeCommandPalette(); fn(); }
    });
  }

  function applyQuickProfile(name) {
    if (!appState || !appState.Settings) return;
    var s = Object.assign({}, appState.Settings);
    var c = Object.assign({}, s.Clock || {});
    if (name === 'gaming') {
      s.FullscreenAction = 'pause';
      s.PauseOnMaximized = false;
      s.PauseOnBattery = true;
      s.FpsLimit = 30;
      s.TransitionStyle = 'fade';
      c.VisualizerEnabled = false;
      c.CursorEffect = 'none';
    } else if (name === 'focus') {
      s.FullscreenAction = 'pause';
      s.FpsLimit = 30;
      s.TransitionStyle = 'fade';
      c.Enabled = true;
      c.Style = 'glass';
      c.VisualizerEnabled = false;
      c.CursorEffect = 'none';
    } else if (name === 'cinema') {
      s.FullscreenAction = 'pause';
      s.FpsLimit = 60;
      s.TransitionStyle = 'cinematic';
      c.Enabled = false;
      c.VisualizerEnabled = false;
      c.CursorEffect = 'none';
    } else if (name === 'party') {
      s.FullscreenAction = 'mute';
      s.FpsLimit = 60;
      s.AudioReactiveEnabled = true;
      s.TransitionStyle = 'iris';
      c.VisualizerEnabled = true;
      c.VisualizerStyle = 'bars';
      c.CursorEffect = 'sparks';
    }
    s.Clock = c;
    appState.Settings = s;
    send('updateSettings', { settings: s });
    send('updateClock', { clock: c });
    renderSettings();
    renderClockStudio();
    showToast('Профиль активирован: ' + name.toUpperCase());
  }

  document.querySelectorAll('.profile-card').forEach(function (btn) {
    btn.addEventListener('click', function () { applyQuickProfile(btn.getAttribute('data-profile')); });
  });

  var btnCmdPalette = document.getElementById('btnCmdPalette');
  if (btnCmdPalette) btnCmdPalette.addEventListener('click', openCommandPalette);
  var btnTrimMemory = document.getElementById('btnTrimMemory');
  if (btnTrimMemory) btnTrimMemory.addEventListener('click', function () { send('trimMemory'); });
  var btnAddAppRule = document.getElementById('btnAddAppRule');
  if (btnAddAppRule) {
    btnAddAppRule.addEventListener('click', function () {
      if (!appState || !appState.Settings) return;
      var proc = (document.getElementById('ruleProcInput').value || '').trim().replace(/\.exe$/i, '');
      var wpId = document.getElementById('ruleWpSelect').value;
      if (!proc || !wpId) { showToast('Укажите имя процесса и обои'); return; }
      var rules = (appState.Settings.AppRules || []).slice();
      rules.push({ ProcessName: proc, WallpaperId: wpId });
      var s = Object.assign({}, appState.Settings, { AppRules: rules });
      appState.Settings = s;
      document.getElementById('ruleProcInput').value = '';
      send('updateSettings', { settings: s });
      renderPlaylists();
      showToast('Правило добавлено для ' + proc);
    });
  }

  var btnExportPkg = document.getElementById('btnExportPkg');
  if (btnExportPkg) {
    btnExportPkg.addEventListener('click', function () {
      if (selectedWpId) send('exportPackage', { id: selectedWpId });
    });
  }

  var btnMediaPrev = document.getElementById('btnMediaPrev');
  if (btnMediaPrev) btnMediaPrev.addEventListener('click', function () { send('mediaPrev'); });
  var btnMediaPlay = document.getElementById('btnMediaPlay');
  if (btnMediaPlay) btnMediaPlay.addEventListener('click', function () { send('mediaPlayPause'); });
  var btnMediaNext = document.getElementById('btnMediaNext');
  if (btnMediaNext) btnMediaNext.addEventListener('click', function () { send('mediaNext'); });
  var btnRefreshWeather = document.getElementById('btnRefreshWeather');
  if (btnRefreshWeather) btnRefreshWeather.addEventListener('click', function () { send('refreshWeather'); });

  var btnCreateShortcuts = document.getElementById('btnCreateShortcuts');
  if (btnCreateShortcuts) btnCreateShortcuts.addEventListener('click', function () { send('createShortcuts'); });

  // Changelog Modal
  var verBadge = document.getElementById('appVersionBadge');
  var clModal = document.getElementById('changelogModal');
  var clClose = document.getElementById('btnCloseChangelog');
  if (verBadge && clModal) {
    verBadge.addEventListener('click', function () { clModal.style.display = 'flex'; });
    clModal.addEventListener('click', function (e) { if (e.target === clModal) clModal.style.display = 'none'; });
  }
  if (clClose && clModal) {
    clClose.addEventListener('click', function () { clModal.style.display = 'none'; });
  }

  send('getState');
})();
